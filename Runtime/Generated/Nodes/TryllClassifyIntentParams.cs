// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

// AUTO-GENERATED — do not edit by hand.
// Source of truth: tryll/schema/nodes.fbs  +  tools/codegen/templates/unity_node.cs.j2
// See: docs/dev/codegen.md
using System;
using System.Collections.Generic;
using Google.FlatBuffers;
using UnityEngine;

namespace Tryll.Generated.Internal {
    internal static class _FpCheck_TryllClassifyIntentParams {
        private static readonly System.Type _ = typeof(V_5dafbcb50908.Fingerprint);
    }
}

namespace Tryll.Client
{
    /// <summary>
    /// Intent classification node (embedding-based). Searches a labelled embedded storage and attaches an IntentionComponent on Found and on Unsure.
    /// </summary>
    [Serializable]
    [AddTypeMenu("ClassifyIntent")]
    public sealed class TryllClassifyIntentParams : TryllNodeParamsBase    {
        public override TryllNodeType NodeType => TryllNodeType.ClassifyIntent;

        /// <summary>Reference page of this node type, opened by the editor's help button.</summary>
        public override string DocsUrl => "https://docs.tryllengine.com/v0.11/reference/nodes/classify-intent.html";

        [TryllGroup("Input", First = true)]
        [Tooltip("Text to classify: the player's message or an earlier node's output. Empty = the player's message.")]
        [TryllStructural]
        [TryllSlotInput]
        // Optional string — null means "use server default".
        public string Input;

        [TryllGroup("Storage", First = true)]
        [Tooltip("Embedded file of example phrases, each labelled with its intent.")]
        [TryllStructural]
        [TryllFilePicker]
        // Optional string — null means "use server default".
        public string EmbeddedStringStorage;

        [TryllGroup("Storage")]
        [Tooltip("Metadata field in that file that holds each example's intent label.")]
        // Optional string — null means "use server default".
        public string MetadataField;

        [TryllGroup("Storage")]
        [Tooltip("JSON filter on example metadata; only matching examples are compared. Empty = no filter.")]
        // Optional string — null means "use server default".
        public string Filter;

        [TryllGroup("Storage")]
        [Tooltip("Checked on the winning label's nearest example, after the threshold and before the margin. A failing label is Not Found with reason 'gated', and the runner-up does not take its place. Empty = no gate.")]
        // Optional string — null means "use server default".
        public string GateFilter;

        [TryllGroup("Behavior", First = true)]
        [Tooltip("Nearest Example scores the closest phrasing. Label Centroid scores the centre of the label's phrasings. Linear Head ranks labels by a classifier trained on all phrasings at bake time; Probability Margin decides Unsure.")]
        public TryllIntentMatchMode MatchMode = TryllIntentMatchMode.NearestExample;

        [TryllGroup("Behavior")]
        [Tooltip("Max cosine distance of the closest example (0 = identical, 2 = opposite). Farther = Not Found.")]
        [Range(0.0f, 2.0f)]
        public float Threshold = 0.25f;

        [TryllGroup("Behavior")]
        [Tooltip("How far the next-best label must trail the winner. 0 (the default) never takes the Unsure exit, so existing graphs route exactly as before.")]
        [Range(0.0f, 2.0f)]
        public float Margin = 0.0f;

        [TryllGroup("Behavior")]
        [Tooltip("When on, each label's class (Class Field) may supply its own threshold and margin. A class with no entry uses the node's Threshold and Margin. Turn this on when some intents are costlier to get wrong than others.")]
        public bool PerClassThresholds = false;

        [TryllGroup("Behavior")]
        [Tooltip("Metadata field that names each example's class. Required while Per-class Thresholds is on. Every example of one label must agree.")]
        // Optional string — null means "use server default".
        public string ClassField;

        [TryllGroup("Behavior")]
        [Tooltip("Threshold, margin and probability margin for the classes that should not use the node's.")]
        public TryllClassifyIntentClassThreshold[] ClassThresholds;

        [TryllGroup("Behavior")]
        [Tooltip("Linear Head only: how far the winner's probability must lead the runner-up's (0-1). Less = Unsure. Margin is not used in that mode. A class threshold entry can set its own.")]
        [Range(0.0f, 1.0f)]
        public float ProbabilityMargin = 0.25f;

        [TryllGroup("Output", First = true)]
        [Tooltip("When to send the game an intent_classified event: Disabled, OnFound (Found exit only), or Always.")]
        public TryllNotifyClient NotifyClient = TryllNotifyClient.Disabled;

        [TryllGroup("Advanced", First = true)]
        [Tooltip("How many closest examples to report in diagnostics. Routing always uses the closest one.")]
        [Range(1.0f, 64.0f)]
        public int DiagnosticTopk = 5;

        [TryllGroup("Exits", First = true)]
        [Tooltip("Node to run when the closest example is within Threshold. Empty = end the turn.")]
        [TryllStructural]
        [TryllExit("found")]
        // Graph exit "found" — target node name; empty = END.
        public string FoundExit;

        [TryllGroup("Exits")]
        [Tooltip("Node to run when no example is close enough. Empty = end the turn.")]
        [TryllStructural]
        [TryllExit("not_found")]
        // Graph exit "not_found" — target node name; empty = END.
        public string NotFoundExit;

        [TryllGroup("Exits")]
        [Tooltip("Node to run when the best label is close enough but the runner-up is too close to call. Empty = end the turn. The event still carries the best label, with not_found_reason 'below_margin'.")]
        [TryllStructural]
        [TryllExit("unsure")]
        // Graph exit "unsure" — target node name; empty = END.
        public string UnsureExit;


        public override (byte paramsType, int paramsOffset) Pack(FlatBufferBuilder fbb)
        {
            // Pack sub-tables and strings first (bottom-up).
            var embedded_string_storageOff = fbb.CreateString(EmbeddedStringStorage ?? "");
            var inputOff = fbb.CreateString(Input ?? "");
            var metadata_fieldOff = fbb.CreateString(MetadataField ?? "");
            var filterOff = fbb.CreateString(Filter ?? "");
            var found_exitOff = fbb.CreateString(FoundExit ?? "");
            var not_found_exitOff = fbb.CreateString(NotFoundExit ?? "");
            var class_fieldOff = fbb.CreateString(ClassField ?? "");
            var unsure_exitOff = fbb.CreateString(UnsureExit ?? "");
            var gate_filterOff = fbb.CreateString(GateFilter ?? "");
            VectorOffset class_thresholdsVecOff = default;
            if (ClassThresholds != null && ClassThresholds.Length > 0)
            {
                var class_thresholdsOffs = new Offset<Tryll.NodeParams.ClassifyIntentClassThreshold>[ClassThresholds.Length];
                for (int i = 0; i < ClassThresholds.Length; i++)
                    class_thresholdsOffs[i] = new Offset<Tryll.NodeParams.ClassifyIntentClassThreshold>(ClassThresholds[i].Pack(fbb));
                class_thresholdsVecOff = Tryll.NodeParams.ClassifyIntentParams.CreateClassThresholdsVector(fbb, class_thresholdsOffs);
            }

            Tryll.NodeParams.ClassifyIntentParams.StartClassifyIntentParams(fbb);
            Tryll.NodeParams.ClassifyIntentParams.AddEmbeddedStringStorage(fbb, embedded_string_storageOff);
            Tryll.NodeParams.ClassifyIntentParams.AddInput(fbb, inputOff);
            Tryll.NodeParams.ClassifyIntentParams.AddMetadataField(fbb, metadata_fieldOff);
            Tryll.NodeParams.ClassifyIntentParams.AddThreshold(fbb, Threshold);
            Tryll.NodeParams.ClassifyIntentParams.AddFilter(fbb, filterOff);
            Tryll.NodeParams.ClassifyIntentParams.AddNotifyClient(fbb, (Tryll.NotifyClient)(byte)NotifyClient);
            Tryll.NodeParams.ClassifyIntentParams.AddDiagnosticTopk(fbb, DiagnosticTopk);
            Tryll.NodeParams.ClassifyIntentParams.AddFoundExit(fbb, found_exitOff);
            Tryll.NodeParams.ClassifyIntentParams.AddNotFoundExit(fbb, not_found_exitOff);
            Tryll.NodeParams.ClassifyIntentParams.AddMatchMode(fbb, (Tryll.IntentMatchMode)(byte)MatchMode);
            Tryll.NodeParams.ClassifyIntentParams.AddMargin(fbb, Margin);
            Tryll.NodeParams.ClassifyIntentParams.AddPerClassThresholds(fbb, PerClassThresholds);
            Tryll.NodeParams.ClassifyIntentParams.AddClassField(fbb, class_fieldOff);
            if (ClassThresholds != null && ClassThresholds.Length > 0)
                Tryll.NodeParams.ClassifyIntentParams.AddClassThresholds(fbb, class_thresholdsVecOff);
            Tryll.NodeParams.ClassifyIntentParams.AddUnsureExit(fbb, unsure_exitOff);
            Tryll.NodeParams.ClassifyIntentParams.AddGateFilter(fbb, gate_filterOff);
            Tryll.NodeParams.ClassifyIntentParams.AddProbabilityMargin(fbb, ProbabilityMargin);
            var offset = Tryll.NodeParams.ClassifyIntentParams.EndClassifyIntentParams(fbb).Value;
            return ((byte)Tryll.NodeParams.NodeParams.ClassifyIntentParams, offset);
        }

        public override TryllNodeParamsBase Clone()
        {
            var c = (TryllClassifyIntentParams)MemberwiseClone();
            if (ClassThresholds != null)
            {
                c.ClassThresholds = new TryllClassifyIntentClassThreshold[ClassThresholds.Length];
                for (int i = 0; i < ClassThresholds.Length; i++)
                    c.ClassThresholds[i] = ClassThresholds[i]?.Clone();
            }
            return c;
        }
    }
}
