// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Tryll.Client.Internal;

namespace Tryll.Client.Editor
{
    /// <summary>
    /// Which player builds the Tryll build hooks stage a server into, and the checks that
    /// stop a build that cannot work: the bake runs the host's server and a Windows host
    /// cannot sign Mach-O or keep the exec bit, so the editor OS must equal the player OS.
    /// A Mac player must be Apple Silicon only (the server is arm64) and a real
    /// <c>.app</c>, not an Xcode project.
    /// </summary>
    internal static class TryllPlayerBuildPlatform
    {
        internal static bool IsWindowsTarget(BuildTarget target)
            => target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows;

        internal static bool IsMacTarget(BuildTarget target) => target == BuildTarget.StandaloneOSX;

        /// <summary>True for the player targets the bundled server supports.</summary>
        internal static bool IsTryllPlayerTarget(BuildTarget target)
            => IsWindowsTarget(target) || IsMacTarget(target);

        /// <summary>True when <paramref name="target"/> is a player for the other OS than the editor's.</summary>
        internal static bool IsCrossOs(BuildTarget target, bool hostWindows, bool hostMac)
            => (IsWindowsTarget(target) && !hostWindows) || (IsMacTarget(target) && !hostMac);

        /// <summary>
        /// True when the player is for the other OS and the project does not auto-launch a
        /// server (<c>AutoLaunchServer</c> off): the Tryll build hooks then do nothing, so a
        /// player that runs its own or a remote server can still be built, and this editor's
        /// server is never staged into the other OS's player. Logs one warning when
        /// <paramref name="logWarning"/> is set.
        /// </summary>
        internal static bool SkipsCrossOsBuildWithoutServer(BuildTarget target, bool logWarning)
        {
            if (!IsCrossOs(target, TryllPlatform.IsWindows, TryllPlatform.IsMacOS))
                return false;
            var settings = TryllRuntimeSettings.Load();
            if (settings == null || settings.AutoLaunchServer)
                return false;
            if (logWarning)
            {
                Debug.LogWarning($"[Tryll] Building a {target} player from this editor: AutoLaunchServer " +
                                 "is off, so no Tryll server, models or baked indexes are staged.");
            }
            return true;
        }

        /// <summary>
        /// Throws <see cref="BuildFailedException"/> when a Tryll player target cannot be
        /// built from this editor. Does nothing for other targets.
        /// </summary>
        internal static void FailIfUnsupported(BuildTarget target, string outputPath)
        {
            string error = UnsupportedReason(target, outputPath, TryllPlatform.IsWindows,
                TryllPlatform.IsMacOS, TryllPlatform.IsAppleSiliconMac, MacPlayerArchitecture());
            if (error != null)
                throw new BuildFailedException(error);
        }

        /// <summary>The failure message, or null. Pure, for tests.</summary>
        internal static string UnsupportedReason(
            BuildTarget target, string outputPath, bool hostWindows, bool hostMac,
            bool hostAppleSilicon, string macArchitecture)
        {
            if (IsWindowsTarget(target) && !hostWindows)
            {
                return "[Tryll] A Windows player must be built in a Windows editor: the build " +
                       "runs the Windows Tryll server to bake knowledge base indexes. Build it " +
                       "on Windows, or switch the build target to macOS.";
            }
            if (!IsMacTarget(target))
                return null;
            if (!hostMac)
            {
                return "[Tryll] A macOS player must be built in a macOS editor: the build runs " +
                       "the Mac Tryll server to bake knowledge base indexes, and only a Mac can " +
                       "keep its exec bit and code-sign it. Build it on a Mac with Apple Silicon.";
            }
            if (!hostAppleSilicon)
            {
                return "[Tryll] A macOS player with Tryll must be built on a Mac with Apple " +
                       "Silicon: the Tryll server is arm64 only.";
            }
            if (!string.IsNullOrEmpty(macArchitecture)
                && !string.Equals(macArchitecture, "ARM64", StringComparison.OrdinalIgnoreCase))
            {
                return "[Tryll] The Tryll server runs on Apple Silicon only, but the macOS " +
                       $"player architecture is '{macArchitecture}'. Set Build Settings > " +
                       "macOS > Architecture to Apple silicon (ARM64).";
            }
            if (string.IsNullOrEmpty(outputPath)
                || !outputPath.TrimEnd('/', '\\').EndsWith(".app", StringComparison.OrdinalIgnoreCase))
            {
                return "[Tryll] Tryll stages and signs its server inside the built .app, so " +
                       "\"Create Xcode Project\" is not supported. Turn it off and build again.";
            }
            return null;
        }

        /// <summary>Oldest macOS the bundled Tryll server runs on.</summary>
        internal const string ServerMinimumMacOs = "14.0";

        /// <summary>
        /// A warning when the player's minimum macOS (Player Settings &gt; Other Settings &gt;
        /// Target minimum macOS Version) is below the server's, else null. The game itself
        /// starts on the older system, but its Tryll server does not. Pure, for tests.
        /// </summary>
        internal static string MacMinimumOsWarning(string playerMinimumMacOs)
        {
            if (!TryParseOsVersion(playerMinimumMacOs, out Version player)
                || !TryParseOsVersion(ServerMinimumMacOs, out Version server)
                || player >= server)
            {
                return null;
            }
            return $"[Tryll] The player's minimum macOS version is {playerMinimumMacOs}, but the Tryll " +
                   $"server needs macOS {ServerMinimumMacOs} or later: on an older Mac the game starts " +
                   "and the server does not. Set Player Settings > Other Settings > Target minimum " +
                   $"macOS Version to {ServerMinimumMacOs}.";
        }

        private static bool TryParseOsVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(text))
                return false;
            text = text.Trim();
            // System.Version needs at least major.minor.
            return Version.TryParse(text.IndexOf('.') < 0 ? text + ".0" : text, out version);
        }

        /// <summary>
        /// The macOS player architecture setting (<c>ARM64</c>, <c>x64</c>, <c>x64ARM64</c>),
        /// or null when this editor has no macOS build support to ask. Read by
        /// reflection: the setting lives in the optional macOS build-support assembly.
        /// </summary>
        internal static string MacPlayerArchitecture()
        {
            try
            {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var type = assembly.GetType("UnityEditor.OSXStandalone.UserBuildSettings", false);
                    var property = type?.GetProperty("architecture", BindingFlags.Public | BindingFlags.Static);
                    object value = property?.GetValue(null);
                    if (value != null)
                        return value.ToString();
                }
            }
            catch (Exception)
            {
                // Fall through to the older string setting.
            }
            try
            {
                var method = typeof(EditorUserBuildSettings).GetMethod(
                    "GetPlatformSettings", BindingFlags.Public | BindingFlags.Static, null,
                    new[] { typeof(string), typeof(string), typeof(string) }, null);
                string value = method?.Invoke(null, new object[] { "Standalone", "OSXUniversal", "Architecture" }) as string;
                if (!string.IsNullOrEmpty(value))
                    return value;
            }
            catch (Exception)
            {
                // Unknown: the build goes ahead and the server check happens at run time.
            }
            return null;
        }

        /// <summary>
        /// Player StreamingAssets/Tryll for <paramref name="playerPath"/> (the player exe on
        /// Windows, the <c>.app</c> on macOS).
        /// </summary>
        internal static string StreamingTryllDir(string playerPath, BuildTarget target)
        {
            if (IsMacTarget(target))
            {
                return Path.GetFullPath(Path.Combine(
                    playerPath, "Contents", "Resources", "Data", "StreamingAssets", "Tryll"));
            }
            string buildDir = Path.GetDirectoryName(playerPath);
            string gameName = Path.GetFileNameWithoutExtension(playerPath);
            return Path.GetFullPath(Path.Combine(buildDir, gameName + "_Data", "StreamingAssets", "Tryll"));
        }

        /// <summary>Server folder inside a macOS <c>.app</c>: <c>Contents/Resources/Tryll/Server</c>.</summary>
        internal static string MacBundleServerDir(string appPath)
        {
            string[] parts = TryllServerProcess.MacBundleServerDir;
            return Path.GetFullPath(Path.Combine(appPath, "Contents", parts[0], parts[1], parts[2]));
        }
    }
}
