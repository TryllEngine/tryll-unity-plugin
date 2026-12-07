// Copyright (c) 2026 Tryll. All Rights Reserved.
// SPDX-License-Identifier: LicenseRef-Tryll
// This file is part of Tryll Engine and is licensed under the Tryll Engine License; see LICENSE.md shipped with this plugin. By using this file, you accept that License.

namespace Tryll.Client.Internal
{
    /// <summary>
    /// Spots a microphone that opens but delivers only digital silence.
    ///
    /// macOS does not fail <c>Microphone.Start</c> when the app has no microphone
    /// access: the device opens and every sample is exactly zero. A working
    /// microphone never does that for long, because its noise floor is not zero.
    /// So a run of zero samples from the start of a capture means access is blocked
    /// or the input is muted, and the utterance would otherwise just never end.
    /// </summary>
    internal struct TryllSilentCaptureDetector
    {
        /// <summary>Seconds of zero samples, from the start of a capture, that count as silent.</summary>
        public const float SilentSeconds = 2f;

        private long _samples;
        private bool _heardSignal;
        private bool _reported;

        /// <summary>True once any non-zero sample arrived in this capture.</summary>
        public bool HeardSignal => _heardSignal;

        /// <summary>Starts a new capture.</summary>
        public void Reset()
        {
            _samples = 0;
            _heardSignal = false;
            _reported = false;
        }

        /// <summary>
        /// Feeds one block of samples. Returns true exactly once per capture: when
        /// <see cref="SilentSeconds"/> of audio has arrived and all of it was zero.
        /// </summary>
        public bool Add(float[] samples, int count, int sampleRate)
        {
            if (_heardSignal || _reported || samples == null || sampleRate <= 0)
                return false;

            for (int i = 0; i < count && i < samples.Length; i++)
            {
                if (samples[i] != 0f)
                {
                    _heardSignal = true;
                    return false;
                }
            }

            _samples += count;
            if (_samples < (long)(sampleRate * SilentSeconds))
                return false;

            _reported = true;
            return true;
        }
    }
}
