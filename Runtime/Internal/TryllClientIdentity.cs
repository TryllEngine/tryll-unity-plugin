// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

using UnityEngine;

namespace Tryll.Client.Internal
{
    /// <summary>
    /// SDK identity sent on CreateSession. The runtime is always Unity.
    /// The platform is the OS this player or editor is running on, not the
    /// selected build target: Play In Editor on Windows is windows even when
    /// Android is selected.
    /// </summary>
    internal static class TryllClientIdentity
    {
        internal const string Runtime = "unity";

        internal static string Platform() => PlatformFor(Application.platform);

        internal static string PlatformFor(RuntimePlatform platform)
        {
            switch (platform)
            {
                case RuntimePlatform.WindowsEditor:
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsServer:
                    return "windows";
                case RuntimePlatform.OSXEditor:
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXServer:
                    return "macos";
                case RuntimePlatform.LinuxEditor:
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.LinuxServer:
                    return "linux";
                case RuntimePlatform.Android:
                    return "android";
                case RuntimePlatform.IPhonePlayer:
                    return "ios";
                case RuntimePlatform.tvOS:
                    return "tvos";
                case RuntimePlatform.WebGLPlayer:
                    return "webgl";
                default:
                    return "other";
            }
        }
    }
}
