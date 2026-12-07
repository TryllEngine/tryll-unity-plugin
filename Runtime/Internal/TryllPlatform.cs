// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Tryll.Client.Internal
{
    /// <summary>
    /// Host platform facts for the server launcher: platform id, executable names, the
    /// per-user app-data root and the few POSIX calls macOS needs (<c>chmod</c>,
    /// <c>realpath</c>). Supported hosts are Windows x64 and macOS on Apple Silicon.
    ///
    /// In the editor the host is the editor's OS (<c>UNITY_EDITOR_*</c>), never the
    /// active build target; in a player it is the player's OS.
    /// </summary>
    internal static class TryllPlatform
    {
        internal const string Win64 = "win64";
        internal const string MacOSArm64 = "macos-arm64";

        internal const string WindowsServerExeName = "tryll_server.exe";
        internal const string WindowsClientProdExeName = "tryll_server_client_prod.exe";
        internal const string PosixServerExeName = "tryll_server";
        internal const string PosixClientProdExeName = "tryll_server_client_prod";

#if UNITY_EDITOR
#if UNITY_EDITOR_WIN
        static readonly bool s_isWindows = true;
        static readonly bool s_isMacOS = false;
#elif UNITY_EDITOR_OSX
        static readonly bool s_isWindows = false;
        static readonly bool s_isMacOS = true;
#else
        static readonly bool s_isWindows = false;
        static readonly bool s_isMacOS = false;
#endif
#elif UNITY_STANDALONE_WIN
        static readonly bool s_isWindows = true;
        static readonly bool s_isMacOS = false;
#elif UNITY_STANDALONE_OSX
        static readonly bool s_isWindows = false;
        static readonly bool s_isMacOS = true;
#else
        static readonly bool s_isWindows = false;
        static readonly bool s_isMacOS = false;
#endif

        /// <summary>True on a Windows editor or player.</summary>
        internal static bool IsWindows => s_isWindows;

        /// <summary>True on a macOS editor or player (any CPU).</summary>
        internal static bool IsMacOS => s_isMacOS;

        static bool? s_isArm64Mac;

        /// <summary>
        /// True on an Apple Silicon Mac, also when Unity itself runs under Rosetta
        /// (<c>hw.optional.arm64</c> reports the machine, not the process).
        /// </summary>
        internal static bool IsAppleSiliconMac
        {
            get
            {
                if (!IsMacOS)
                    return false;
                if (!s_isArm64Mac.HasValue)
                    s_isArm64Mac = DetectAppleSilicon();
                return s_isArm64Mac.Value;
            }
        }

        /// <summary>
        /// Windows (the x64 server; Windows on Arm runs it emulated, as before) or an
        /// Apple Silicon Mac. Everything else cannot run any published server build.
        /// </summary>
        internal static bool IsSupportedHost => IsWindows || IsAppleSiliconMac;

        /// <summary>Why <see cref="IsSupportedHost"/> is false.</summary>
        internal static string UnsupportedHostMessage => IsMacOS
            ? "The Tryll server needs a Mac with Apple Silicon (M1 or later); Intel Macs are not supported."
            : "The Tryll server runs on Windows x64 and on macOS with Apple Silicon only.";

        /// <summary><c>win64</c> or <c>macos-arm64</c>: the pin and release-zip platform id.</summary>
        internal static string PlatformId => IsMacOS ? MacOSArm64 : Win64;

        /// <summary>Server executable file name on this host.</summary>
        internal static string ServerExeName => IsMacOS ? PosixServerExeName : WindowsServerExeName;

        /// <summary>Client Prod executable file name (release payload) on this host.</summary>
        internal static string ClientProdExeName => IsMacOS ? PosixClientProdExeName : WindowsClientProdExeName;

        /// <summary>
        /// Per-user Tryll folder, the same root the server uses:
        /// <c>%LOCALAPPDATA%\Tryll</c> on Windows, <c>~/Library/Application Support/Tryll</c>
        /// on macOS. Mono may map LocalApplicationData to <c>~/.local/share</c>, so macOS
        /// is spelled out here.
        /// </summary>
        internal static string AppDataRoot
        {
            get
            {
                if (IsMacOS)
                {
                    string home = Environment.GetEnvironmentVariable("HOME");
                    if (string.IsNullOrEmpty(home))
                        home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
                    return Path.Combine(home, "Library", "Application Support", "Tryll");
                }
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tryll");
            }
        }

        /// <summary>
        /// <c>chmod 0755</c> on macOS (zip extraction and file copies can lose the exec bit).
        /// No-op on Windows and for a missing file. Returns false only when chmod failed.
        /// </summary>
        internal static bool MakeExecutable(string path)
        {
            if (!IsMacOS || string.IsNullOrEmpty(path) || !File.Exists(path))
                return true;
            try
            {
                return Posix.chmod(Utf8Z(path), 0x1ED /* 0755 */) == 0;
            }
            catch (Exception ex)
            {
                TryllLog.Warning($"Could not mark '{path}' executable: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Absolute path with symlinks resolved, like the server's
        /// <c>std::filesystem::weakly_canonical</c>: on macOS through libc <c>realpath</c>
        /// on the longest existing prefix, on Windows through
        /// <see cref="TryllPathUtil.Canonicalize"/>. Falls back to the full path.
        /// </summary>
        internal static string RealPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            if (!IsMacOS)
                return TryllPathUtil.Canonicalize(path);
            string full;
            try { full = Path.GetFullPath(path); }
            catch (Exception) { return path; }
            return PosixWeakRealPath(full) ?? full;
        }

        /// <summary>
        /// macOS: <paramref name="fullPath"/> with symlinks resolved on its longest existing
        /// prefix, or null when nothing resolves (or not on macOS).
        /// </summary>
        internal static string PosixWeakRealPath(string fullPath)
        {
            if (!IsMacOS || string.IsNullOrEmpty(fullPath))
                return null;
            try
            {
                string head = fullPath.TrimEnd('/');
                if (head.Length == 0)
                    return "/";
                string tail = "";
                while (!string.IsNullOrEmpty(head))
                {
                    string resolved = PosixRealPathOrNull(head);
                    if (resolved != null)
                        return tail.Length == 0 ? resolved : resolved.TrimEnd('/') + "/" + tail;
                    int slash = head.LastIndexOf('/');
                    if (slash < 0)
                        break;
                    string leaf = head.Substring(slash + 1);
                    tail = tail.Length == 0 ? leaf : leaf + "/" + tail;
                    head = head.Substring(0, slash);
                }
            }
            catch (Exception)
            {
                // libc missing or the call failed: the caller keeps the plain path.
            }
            return null;
        }

        /// <summary>
        /// True when a macOS player path lies inside its own <c>.app</c> bundle, which is
        /// signed and must stay read-only. False in the editor and on Windows.
        /// </summary>
        internal static bool IsInsidePlayerAppBundle(string path)
        {
#if UNITY_EDITOR
            return false;
#else
            if (!IsMacOS || string.IsNullOrEmpty(path))
                return false;
            // A Mac player's dataPath is <App>.app/Contents.
            string bundle = Path.GetDirectoryName(
                UnityEngine.Application.dataPath.TrimEnd('/', '\\'));
            if (string.IsNullOrEmpty(bundle)
                || !bundle.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                return false;
            string full = RealPath(path).TrimEnd('/');
            string root = RealPath(bundle).TrimEnd('/');
            return string.Equals(full, root, StringComparison.OrdinalIgnoreCase)
                || full.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);
#endif
        }

        static string PosixRealPathOrNull(string path)
        {
            // Caller-owned PATH_MAX buffer: valid for every realpath variant libc exports.
            const int PathMax = 1024;
            IntPtr buffer = Marshal.AllocHGlobal(PathMax + 1);
            try
            {
                IntPtr result = Posix.realpath(Utf8Z(path), buffer);
                if (result == IntPtr.Zero)
                    return null;
                return ReadUtf8Z(buffer, PathMax);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        static bool DetectAppleSilicon()
        {
            try
            {
                int value = 0;
                UIntPtr size = new UIntPtr((uint)sizeof(int));
                if (Posix.sysctlbyname(Utf8Z("hw.optional.arm64"), ref value, ref size, IntPtr.Zero, UIntPtr.Zero) == 0)
                    return value == 1;
            }
            catch (Exception)
            {
                // Fall back to the process architecture below.
            }
            try
            {
                return RuntimeInformation.OSArchitecture == Architecture.Arm64
                    || RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
            }
            catch (Exception)
            {
                return false;
            }
        }

        static byte[] Utf8Z(string s)
        {
            int n = Encoding.UTF8.GetByteCount(s);
            var bytes = new byte[n + 1];
            Encoding.UTF8.GetBytes(s, 0, s.Length, bytes, 0);
            return bytes;
        }

        static string ReadUtf8Z(IntPtr ptr, int maxBytes)
        {
            int len = 0;
            while (len < maxBytes && Marshal.ReadByte(ptr, len) != 0)
                len++;
            var bytes = new byte[len];
            Marshal.Copy(ptr, bytes, 0, len);
            return Encoding.UTF8.GetString(bytes);
        }

        /// <summary>libSystem entry points. Only called on macOS.</summary>
        static class Posix
        {
            const string LibSystem = "/usr/lib/libSystem.B.dylib";

            [DllImport(LibSystem, EntryPoint = "chmod", SetLastError = true)]
            internal static extern int chmod(byte[] path, ushort mode);

            [DllImport(LibSystem, EntryPoint = "realpath", SetLastError = true)]
            internal static extern IntPtr realpath(byte[] path, IntPtr resolved);

            [DllImport(LibSystem, EntryPoint = "sysctlbyname", SetLastError = true)]
            internal static extern int sysctlbyname(
                byte[] name, ref int oldp, ref UIntPtr oldlenp, IntPtr newp, UIntPtr newlen);
        }
    }
}
