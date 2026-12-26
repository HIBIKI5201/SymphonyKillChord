using System;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Voice
{
    /// <summary>
    ///     Voiceの波形1つと、口パクのアニメーションクリップの対応。
    /// </summary>
    [Serializable]
    public sealed class VoiceLipSyncEntry
    {
        /// <summary>
        ///     対応を指定して生成する。
        /// </summary>
        /// <param name="cueName"> VoiceのCue名。 </param>
        /// <param name="waveSampleCount"> 波形の総サンプル数。 </param>
        /// <param name="clip"> 口パクのアニメーションクリップ。 </param>
        public VoiceLipSyncEntry(string cueName, int waveSampleCount, AnimationClip clip)
        {
            _cueName = cueName;
            _waveSampleCount = waveSampleCount;
            _clip = clip;
        }

        /// <summary> VoiceのCue名。 </summary>
        public string CueName => _cueName;

        /// <summary> 波形の総サンプル数。1つのCueが複数の波形からランダムに選ぶため、どの波形かを見分けるのに使う。 </summary>
        public int WaveSampleCount => _waveSampleCount;

        /// <summary> 口パクのアニメーションクリップ。 </summary>
        public AnimationClip Clip => _clip;

        [SerializeField, Tooltip("VoiceのCue名。")]
        private string _cueName;

        [SerializeField, Tooltip("波形の総サンプル数。1つのCueに複数の波形があるとき、どの波形が鳴っているかを見分けるのに使う。")]
        private int _waveSampleCount;

        [SerializeField, Tooltip("口パクのアニメーションクリップ。")]
        private AnimationClip _clip;
    }
}
