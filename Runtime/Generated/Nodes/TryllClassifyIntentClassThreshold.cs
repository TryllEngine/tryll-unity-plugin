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
    internal static class _FpCheck_TryllClassifyIntentClassThreshold {
        private static readonly System.Type _ = typeof(V_5dafbcb50908.Fingerprint);
    }
}

namespace Tryll.Client
{
    /// <summary>
    /// One class in ClassifyIntent's per-class threshold table.
    /// </summary>
    /// <summary>Sub-table: One class in ClassifyIntent's per-class threshold table.</summary>
    [Serializable]
    public sealed class TryllClassifyIntentClassThreshold
    {
        public static readonly TryllClassifyIntentClassThreshold Default = new TryllClassifyIntentClassThreshold();

        [Tooltip("Class name, as written in the metadata field named by Class Field.")]
        public string Name;

        [Tooltip("Max cosine distance for this class (0 = identical, 2 = opposite).")]
        [Range(0.0f, 2.0f)]
        public float Threshold = 0.25f;

        [Tooltip("How far the runner-up must trail. 0 = a near-tie still counts as Found.")]
        [Range(0.0f, 2.0f)]
        public float Margin = 0.0f;

        [Tooltip("LinearHead only: how far the runner-up's probability must trail for this class. Negative = the node's Probability Margin. 0 = a near-tie still counts as Found.")]
        [Range(-1.0f, 1.0f)]
        public float ProbabilityMargin = -1.0f;


        internal int Pack(FlatBufferBuilder fbb)
        {
            // Pack nested objects and strings first (bottom-up). CreateString
            // after Start* throws "object serialization must not be nested".
            StringOffset nameOff = default;
            if (Name != null)
                nameOff = fbb.CreateString(Name);
            Tryll.NodeParams.ClassifyIntentClassThreshold.StartClassifyIntentClassThreshold(fbb);
            if (Name != null)
                Tryll.NodeParams.ClassifyIntentClassThreshold.AddName(fbb, nameOff);
            Tryll.NodeParams.ClassifyIntentClassThreshold.AddThreshold(fbb, Threshold);
            Tryll.NodeParams.ClassifyIntentClassThreshold.AddMargin(fbb, Margin);
            Tryll.NodeParams.ClassifyIntentClassThreshold.AddProbabilityMargin(fbb, ProbabilityMargin);
            return Tryll.NodeParams.ClassifyIntentClassThreshold.EndClassifyIntentClassThreshold(fbb).Value;
        }

        public TryllClassifyIntentClassThreshold Clone()
        {
            var c = (TryllClassifyIntentClassThreshold)MemberwiseClone();
            return c;
        }
    }
}
