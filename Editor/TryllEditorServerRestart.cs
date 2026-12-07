// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

using System;
using UnityEditor;
using UnityEngine;
using Tryll.Client;
using Tryll.Client.Internal;

namespace Tryll.Client.Editor
{
    /// <summary>
    /// Restarts the editor's server after a launch setting changed (Lingotion, storage
    /// folder), so every Tryll window ends up on the new server.
    ///
    /// <see cref="TryllServerProcess.TryLaunch"/> alone is not enough: while the shared
    /// connection still holds the old server, the old server never idles out, the new
    /// one has to fall back to a free port, and the open windows keep talking to the
    /// old one. So this drops the shared connection, stops the server this editor
    /// started, starts the new one on the usual port and raises <see cref="Restarted"/>;
    /// every <see cref="TryllEditorSession"/> that was running reconnects on it.
    /// </summary>
    internal static class TryllEditorServerRestart
    {
        /// <summary>
        /// Raised on the main thread, one editor tick after a restart, once the new
        /// server is launched.
        /// </summary>
        internal static event Action Restarted;

        /// <summary>
        /// Restart the editor's server so <paramref name="settings"/> take effect. Does
        /// nothing when no server is running: the next launch uses the new settings.
        /// <paramref name="what"/> names the setting for the log ("Lingotion folder").
        /// </summary>
        internal static void Restart(TryllRuntimeSettings settings, string what)
        {
            if (settings == null || !TryllServerProcess.IsRunning)
                return;

            Debug.Log($"[Tryll] {what} changed: restarting the server.");
            var client = TryllClient.Instance;
            if (TryllLicence.ShouldDisconnect(client))
                client.Disconnect();
            TryllServerProcess.Kill();

            if (!TryllServerProcess.TryLaunch(settings, out string error))
            {
                Debug.LogError($"[Tryll] {what} changed, but the server did not restart: {error}");
                return;
            }
            EditorApplication.delayCall += () => Restarted?.Invoke();
        }
    }
}
