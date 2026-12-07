// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Tryll.Client.Internal;
using Debug = UnityEngine.Debug;

namespace Tryll.Client.Editor
{
    /// <summary>
    /// Makes the server staged into a macOS player runnable and keeps the <c>.app</c> seal
    /// valid: exec bit, no quarantine, every Mach-O signed on its own inside-out
    /// (libraries, then executables), then the <c>.app</c> last. Never <c>--deep</c>.
    ///
    /// The identity comes from <c>TRYLL_MACOS_SIGN_IDENTITY</c>, else from the per-user
    /// project setting in Project Settings &gt; Tryll Client. Empty signs ad hoc ("-"),
    /// which runs on the build Mac. A Developer ID here signs only the Tryll server with the
    /// hardened runtime; Unity's player code is not re-signed, so distribution still needs
    /// Unity's full signing, then <c>Editor/Tools/sign-tryll-server.sh</c>, then notarization.
    /// </summary>
    internal static class TryllMacPlayerSigning
    {
        internal const string IdentityEnvVar = "TRYLL_MACOS_SIGN_IDENTITY";
        internal const string AdHocIdentity = "-";

        const string Codesign = "/usr/bin/codesign";
        const string Xattr = "/usr/bin/xattr";
        const string PrefsKey = "MacSignIdentity";

        static string PrefsPrefix => TryllEditorPrefs.ProjectPrefix("Build");

        /// <summary>Saved identity for this project and user ("" = ad hoc).</summary>
        internal static string SavedIdentity
        {
            get => EditorPrefs.GetString(PrefsPrefix + PrefsKey, "");
            set => EditorPrefs.SetString(PrefsPrefix + PrefsKey, (value ?? "").Trim());
        }

        /// <summary>Environment variable, then the saved setting, then ad hoc.</summary>
        internal static string ResolveIdentity()
        {
            string env = Environment.GetEnvironmentVariable(IdentityEnvVar);
            if (!string.IsNullOrWhiteSpace(env))
                return env.Trim();
            string saved = SavedIdentity;
            return string.IsNullOrWhiteSpace(saved) ? AdHocIdentity : saved;
        }

        /// <summary>Project Settings field (shown in a macOS editor only).</summary>
        internal static void DrawIdentityField()
        {
            string current = SavedIdentity;
            string next = EditorGUILayout.DelayedTextField(
                new GUIContent("macOS Signing Identity",
                    "codesign identity for the Tryll server in macOS players, e.g. " +
                    "\"Developer ID Application: Name (TEAMID)\". Empty signs ad hoc. " +
                    IdentityEnvVar + " wins when set. Stored per user, not in the project."),
                current);
            if (!string.Equals(current, next, StringComparison.Ordinal))
                SavedIdentity = next;
        }

        /// <summary>
        /// Exec bit, quarantine removal and signing for a server staged at
        /// <paramref name="serverDir"/> inside <paramref name="appPath"/>. Throws
        /// <see cref="BuildFailedException"/> when signing fails.
        /// </summary>
        internal static void PrepareStagedServer(string appPath, string serverDir)
        {
            string identity = ResolveIdentity();
            bool adHoc = identity == AdHocIdentity;

            var libraries = new List<string>();
            var executables = new List<string>();
            foreach (string file in Directory.GetFiles(serverDir, "*", SearchOption.AllDirectories))
            {
                if (!IsMachO(file))
                    continue;
                string ext = Path.GetExtension(file);
                if (string.Equals(ext, ".dylib", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ext, ".so", StringComparison.OrdinalIgnoreCase))
                    libraries.Add(file);
                else
                    executables.Add(file);
            }
            // Inside-out: deeper paths first, then by name for a stable log.
            Comparison<string> insideOut = (a, b) =>
            {
                int depth = Depth(b).CompareTo(Depth(a));
                return depth != 0 ? depth : string.CompareOrdinal(a, b);
            };
            libraries.Sort(insideOut);
            executables.Sort(insideOut);

            foreach (string exe in executables)
            {
                if (!TryllPlatform.MakeExecutable(exe))
                    throw new BuildFailedException($"[Tryll] Could not mark '{exe}' executable.");
            }

            // Files copied from a downloaded zip can carry quarantine (copyfile keeps xattrs).
            int xattrExit = Run(Xattr, "-dr com.apple.quarantine " + Quote(appPath), out string xattrOut);
            if (xattrExit != 0 && xattrOut.IndexOf("No such xattr", StringComparison.OrdinalIgnoreCase) < 0)
                Debug.LogWarning($"[Tryll] xattr could not clear quarantine on '{appPath}' (exit {xattrExit}): {xattrOut}");

            string idArg = "--force --sign " + Quote(identity);
            string stamp = adHoc ? "" : " --timestamp";
            foreach (string lib in libraries)
                Sign(idArg + stamp + " " + Quote(lib), lib);
            foreach (string exe in executables)
                Sign(idArg + (adHoc ? "" : " --options runtime --timestamp") + " " + Quote(exe), exe);

            // The .app last. Keep whatever entitlements and flags Unity gave the player;
            // no --deep, which would re-sign the server without its own options.
            Sign(idArg + stamp + " --preserve-metadata=entitlements,flags " + Quote(appPath), appPath);

            string summary = $"[Tryll] Signed {libraries.Count} librar{(libraries.Count == 1 ? "y" : "ies")}, " +
                             $"{executables.Count} executable(s) and '{Path.GetFileName(appPath)}' ";
            if (adHoc)
            {
                Debug.Log(summary + "ad hoc (runs on this Mac; re-sign with a Developer ID to distribute).");
            }
            else
            {
                // Only the Tryll server gets the hardened runtime here. Unity's own player code
                // (main executable, Frameworks, PlugIns) keeps Unity's signature, so the .app
                // is not ready for notarization yet.
                Debug.LogWarning(summary + $"with '{identity}'. The .app is not ready to distribute: " +
                                 "Unity's player code is not re-signed and has no hardened runtime. " +
                                 "Sign the .app the way Unity documents for notarization, then run " +
                                 "Editor/Tools/sign-tryll-server.sh last, then notarize.");
            }
        }

        static void Sign(string args, string target)
        {
            int exit = Run(Codesign, args, out string output);
            if (exit != 0)
            {
                throw new BuildFailedException(
                    $"[Tryll] codesign failed for '{target}' (exit {exit}):\n{output}\n" +
                    $"Check the identity in {IdentityEnvVar} or Project Settings > Tryll Client.");
            }
        }

        static int Depth(string path)
        {
            int n = 0;
            foreach (char c in path)
                if (c == '/' || c == '\\') n++;
            return n;
        }

        /// <summary>True when the file starts with a Mach-O or universal (fat) magic number.</summary>
        internal static bool IsMachO(string path)
        {
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var b = new byte[4];
                    if (stream.Read(b, 0, 4) != 4)
                        return false;
                    uint be = (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]);
                    uint le = (uint)(b[3] << 24 | b[2] << 16 | b[1] << 8 | b[0]);
                    return be == 0xFEEDFACEu || be == 0xFEEDFACFu || le == 0xFEEDFACEu || le == 0xFEEDFACFu
                        || be == 0xCAFEBABEu || be == 0xCAFEBABFu;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Runs on a macOS editor only. Mono splits Arguments with POSIX shell rules
        // (g_shell_parse_argv), so escape \ first, then " $ ` (same as TryllServerProcess.QuoteCliArg).
        static string Quote(string value) => "\"" + (value ?? "").Replace("\\", "\\\\")
            .Replace("\"", "\\\"").Replace("$", "\\$").Replace("`", "\\`") + "\"";

        static int Run(string tool, string args, out string output)
        {
            var text = new StringBuilder();
            var psi = new ProcessStartInfo
            {
                FileName = tool,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            try
            {
                using (var process = new Process { StartInfo = psi })
                {
                    process.OutputDataReceived += (_, e) => { if (e.Data != null) lock (text) text.AppendLine(e.Data); };
                    process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (text) text.AppendLine(e.Data); };
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    process.WaitForExit();
                    int exit = process.ExitCode;
                    lock (text) output = text.ToString().Trim();
                    return exit;
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return -1;
            }
        }
    }
}
