// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

using System;
using Tryll.Client.Internal;
using UnityEditor;
using UnityEngine;

namespace Tryll.Client.Editor
{
    /// <summary>
    /// The Welcome window's optional one-question survey: "Where did you hear about Tryll
    /// Engine?", one choice from a fixed list. It is asked once per user per computer: the
    /// answer state is user-global EditorPrefs, the same store as the licence acceptance and
    /// the install id (<see cref="TryllLicence"/>), so it follows the person across projects
    /// and plugin updates. An answer is sent once as <c>tryll.welcome.survey</c>
    /// (<see cref="TryllInstallTelemetry"/>); Skip sends nothing. The survey never gates the
    /// licence or the server setup.
    /// </summary>
    internal static class TryllWelcomeSurvey
    {
        internal const string StateKey = "Tryll.WelcomeSurvey";
        internal const string Answered = "answered";
        internal const string Skipped = "skipped";

        /// <summary>
        /// The choices in display order. The id is the stable value sent to PostHog; the label
        /// is the contract copy <c>welcome_survey_source_&lt;id&gt;</c>. The only list of them.
        /// </summary>
        internal static readonly (string Id, string Label)[] Sources =
        {
            ("email", TryllEditorUiContract.WelcomeSurveySourceEmail),
            ("search_engine", TryllEditorUiContract.WelcomeSurveySourceSearchEngine),
            ("ai_assistant", TryllEditorUiContract.WelcomeSurveySourceAiAssistant),
            ("reddit", TryllEditorUiContract.WelcomeSurveySourceReddit),
            ("linkedin", TryllEditorUiContract.WelcomeSurveySourceLinkedin),
            ("youtube", TryllEditorUiContract.WelcomeSurveySourceYoutube),
            ("discord", TryllEditorUiContract.WelcomeSurveySourceDiscord),
            ("colleague", TryllEditorUiContract.WelcomeSurveySourceColleague),
            ("event", TryllEditorUiContract.WelcomeSurveySourceEvent),
            ("tryll_colony", TryllEditorUiContract.WelcomeSurveySourceTryllColony),
            ("other", TryllEditorUiContract.WelcomeSurveySourceOther),
        };

        /// <summary>Test seam: replaces <see cref="Application.isBatchMode"/>. Null uses the editor's.</summary>
        internal static bool? DebugBatchModeForTests;

        /// <summary>The stored state: <see cref="Answered"/>, <see cref="Skipped"/> or "".</summary>
        internal static string State => EditorPrefs.GetString(StateKey, "");

        /// <summary>True once this person answered or skipped on this computer.</summary>
        internal static bool Done => !string.IsNullOrEmpty(State);

        /// <summary>The card shows after the licence is accepted, until answered or skipped.</summary>
        internal static bool ShouldShow(bool licenceAccepted) => licenceAccepted && !Done;

        /// <summary>
        /// Store "answered" and send <paramref name="sourceId"/> once, unless the editor runs
        /// headless or as Tryll's own CI and developers (<see cref="ShouldSend"/>).
        /// </summary>
        internal static void Answer(string sourceId)
        {
            if (Array.FindIndex(Sources, s => s.Id == sourceId) < 0)
                return;
            EditorPrefs.SetString(StateKey, Answered);
            bool batchMode = DebugBatchModeForTests ?? Application.isBatchMode;
            if (ShouldSend(batchMode, Environment.GetEnvironmentVariable(TryllServerProcess.ServerModeEnvVar)))
                TryllInstallTelemetry.TrySendSurvey(sourceId);
        }

        /// <summary>Store "skipped". Nothing is sent.</summary>
        internal static void Skip() => EditorPrefs.SetString(StateKey, Skipped);

        /// <summary>
        /// False in batch mode and when <c>TRYLL_SERVER_MODE</c> is <c>tryll-dev</c>, which
        /// marks Tryll's own CI and developers.
        /// </summary>
        internal static bool ShouldSend(bool batchMode, string serverModeEnv)
            => !batchMode && TryllServerProcess.NormalizeLaunchMode(serverModeEnv) != TryllServerProcess.TryllDevMode;
    }
}
