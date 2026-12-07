// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

using UnityEditor;
using UnityEngine;
using Tryll.Client;

namespace Tryll.Client.Editor
{
    /// <summary>
    /// Inspector of a <see cref="TryllRuntimeSettings"/> asset. The project's own asset
    /// (<see cref="TryllRuntimeSettings.EditorAssetPath"/>) is edited in Project Settings >
    /// Tryll Client, which groups the fields, explains them, validates folders and holds
    /// the editor-only Lingotion licence key; here it only links there. Any other
    /// settings asset (one a TryllClient component references) keeps the plain field list.
    /// </summary>
    [CustomEditor(typeof(TryllRuntimeSettings))]
    internal sealed class TryllRuntimeSettingsEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            bool projectAsset = string.Equals(
                AssetDatabase.GetAssetPath(target), TryllRuntimeSettings.EditorAssetPath,
                System.StringComparison.OrdinalIgnoreCase);

            if (projectAsset)
            {
                EditorGUILayout.HelpBox(
                    "These are the project's Tryll Client settings. Edit them in Project Settings > " +
                    "Tryll Client, which also explains each setting and holds the Lingotion licence key.",
                    MessageType.Info);
                if (GUILayout.Button("Open in Project Settings"))
                    SettingsService.OpenProjectSettings(TryllRuntimeSettingsProvider.SettingsPath);
                return;
            }

            EditorGUILayout.HelpBox(
                "This is not the project's settings asset (" + TryllRuntimeSettings.EditorAssetPath +
                "), so it is edited here field by field. Project Settings > Tryll Client edits the " +
                "project's asset.",
                MessageType.None);
            if (GUILayout.Button("Open Project Settings"))
                SettingsService.OpenProjectSettings(TryllRuntimeSettingsProvider.SettingsPath);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
