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
using Tryll.Client;
using Tryll.Client.Internal;
using Debug = UnityEngine.Debug;

namespace Tryll.Client.Editor
{
    /// <summary>
    /// Ships only the Lingotion voices registered as Production.
    ///
    /// Lingotion's library owns the folder layout, and voices of one language share
    /// files, so Tryll cannot pick a voice's files itself. Instead the build copies
    /// the project's Lingotion folder into the staged storage and runs
    /// <c>tryll_server --lingotion-prune</c> on the copy: it deletes every other voice
    /// and keeps the files the Production voices need. The pre-build check runs the
    /// same command with <c>--check</c> on the project folder, which deletes nothing
    /// and fails when a Production voice is not installed.
    /// </summary>
    internal static class TryllLingotionBuildStaging
    {
        /// <summary>
        /// Removes the Lingotion voices from <paramref name="production"/> (they are not
        /// staged from the models folder) and returns them, sorted.
        /// </summary>
        internal static List<string> TakeVoices(HashSet<string> production)
        {
            var voices = new List<string>();
            foreach (string name in production)
            {
                if (TryllWorkflowModelRefs.IsLingotionVoiceName(name))
                    voices.Add(name);
            }
            foreach (string name in voices)
                production.Remove(name);
            voices.Sort(StringComparer.Ordinal);
            return voices;
        }

        /// <summary>
        /// The storage-relative Lingotion folder, never copied by the plain storage copy
        /// (null when the setting is empty or invalid).
        /// </summary>
        internal static string StorageFolderToExclude(TryllRuntimeSettings settings)
        {
            string folder = TryllRuntimeSettings.NormalizeLingotionFolder(
                settings != null ? settings.LingotionFolder : TryllRuntimeSettings.DefaultLingotionFolder);
            return string.IsNullOrEmpty(folder) ? null : folder;
        }

        /// <summary>
        /// Fails the build when Production voices cannot be shipped: Lingotion is off, the
        /// folder is missing, or a voice is not installed. Changes nothing.
        /// </summary>
        internal static void Check(TryllRuntimeSettings settings, string storageRoot, List<string> voices)
        {
            if (voices.Count == 0) return;
            string folder = ResolveSourceFolder(settings, storageRoot, voices);
            RunPrune(settings, folder, voices, checkOnly: true);
        }

        /// <summary>
        /// Copies the Lingotion folder into <paramref name="destStorage"/> and prunes the
        /// copy down to <paramref name="voices"/>. Returns the number of files that remain.
        /// Copies nothing when no voice is Production.
        /// </summary>
        internal static int Stage(
            TryllRuntimeSettings settings, string storageRoot, string destStorage, List<string> voices)
        {
            if (voices.Count == 0) return 0;
            string source = ResolveSourceFolder(settings, storageRoot, voices);
            string relative = StorageFolderToExclude(settings);
            string dest = Path.Combine(destStorage, relative.Replace('/', Path.DirectorySeparatorChar));
            if (Directory.Exists(dest))
                Directory.Delete(dest, recursive: true);
            TryllServerBuildPostprocessor.CopyTree(source, dest);
            RunPrune(settings, dest, voices, checkOnly: false);
            int files = Directory.GetFiles(dest, "*", SearchOption.AllDirectories).Length;
            Debug.Log($"[Tryll] Staged {voices.Count} Production Lingotion voice(s) ({files} files) " +
                      $"to '{dest}': {string.Join(", ", voices)}.");
            return files;
        }

        private static string ResolveSourceFolder(
            TryllRuntimeSettings settings, string storageRoot, List<string> voices)
        {
            if (settings == null || !settings.EnableLingotion)
            {
                throw new BuildFailedException(
                    "[Tryll] These Lingotion voices are registered as Production, but Lingotion is " +
                    "turned off in Project Settings > Tryll Client:\n  - " + string.Join("\n  - ", voices) +
                    "\nTurn Lingotion on, or set the voices to Experimental in the Model Manager.");
            }
            string relative = StorageFolderToExclude(settings);
            if (relative == null)
            {
                throw new BuildFailedException(
                    "[Tryll] The Lingotion folder setting is not a folder inside the storage root. " +
                    "Fix it in Project Settings > Tryll Client > Lingotion.");
            }
            string folder = Path.Combine(storageRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(folder))
            {
                throw new BuildFailedException(
                    $"[Tryll] The Lingotion folder '{folder}' does not exist, but these voices are " +
                    "registered as Production:\n  - " + string.Join("\n  - ", voices) +
                    "\nImport them again in the Model Manager, or set them to Not registered.");
            }
            return folder;
        }

        private static void RunPrune(
            TryllRuntimeSettings settings, string folder, List<string> voices, bool checkOnly)
        {
            string exe = TryllServerProcess.ResolveExePath(settings);
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
            {
                throw new BuildFailedException(
                    $"[Tryll] Cannot stage Lingotion voices: no server at '{exe}'.");
            }

            string keepFile = Path.Combine(Path.GetTempPath(), $"tryll-lingotion-keep-{Guid.NewGuid():N}.txt");
            File.WriteAllText(keepFile, string.Join("\n", voices) + "\n", new UTF8Encoding(false));
            var output = new StringBuilder();
            int exitCode;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName               = exe,
                    Arguments              = $"--lingotion-prune \"{folder}\" --lingotion-keep-file \"{keepFile}\"" +
                                             (checkOnly ? " --check" : ""),
                    WorkingDirectory       = Path.GetDirectoryName(exe),
                    UseShellExecute        = false,
                    CreateNoWindow         = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError  = true,
                };
                EditorUtility.DisplayProgressBar("Tryll",
                    checkOnly ? "Checking Lingotion voices…" : "Staging Lingotion voices…", 0.5f);
                using (var process = new Process { StartInfo = psi })
                {
                    process.OutputDataReceived += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
                    process.ErrorDataReceived  += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    process.WaitForExit();
                    exitCode = process.ExitCode;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                try { File.Delete(keepFile); } catch (IOException) { }
            }

            if (exitCode == 2)
            {
                throw new BuildFailedException(
                    "[Tryll] A Lingotion voice registered as Production is not in the Lingotion folder " +
                    $"'{folder}'. Import it again in the Model Manager, or set it to Not registered.\n{output}");
            }
            if (exitCode != 0)
            {
                throw new BuildFailedException(
                    $"[Tryll] {(checkOnly ? "Checking" : "Staging")} Lingotion voices failed " +
                    $"(exit code {exitCode}).\n{output}");
            }
        }
    }
}
