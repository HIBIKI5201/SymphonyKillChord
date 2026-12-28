using System;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Voice
{
    /// <summary>
    ///     Voiceの再生状況から、表示する口パクのクリップ・再生位置・重みを決める純粋クラス。
    /// </summary>
    public sealed class VoiceLipSyncTracker
    {
        /// <summary>
        ///     対応表と口を閉じる時間を指定して生成する。
        /// </summary>
        /// <param name="config"> VoiceのCueと口パクのクリップの対応表。 </param>
        /// <param name="closeSeconds"> Voiceが止まってから口を閉じきるまでの時間（秒）。 </param>
        public VoiceLipSyncTracker(VoiceLipSyncConfig config, float closeSeconds)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _closeSeconds = closeSeconds;
        }

        /// <summary> 表示するクリップの番号。一度も表示していない場合は VoiceLipSyncConfig.NOT_FOUND_INDEX。 </summary>
        public int ClipIndex { get; private set; } = VoiceLipSyncConfig.NOT_FOUND_INDEX;

        /// <summary> クリップの再生位置（秒）。 </summary>
        public double ClipTime { get; private set; }

        /// <summary> 口パクの重み（0〜1）。 </summary>
        public float Weight { get; private set; }

        /// <summary>
        ///     Voiceが鳴っている間の状態を更新する。
        /// </summary>
        /// <param name="snapshot"> Voiceの再生状況。 </param>
        /// <param name="deltaTime"> 前回の更新からの経過時間（秒）。 </param>
        public void UpdatePlaying(in VoicePlaybackSnapshot snapshot, float deltaTime)
        {
            if (!_hasPlayback || snapshot.PlaybackId != _playbackId)
            {
                _hasPlayback = true;
                _playbackId = snapshot.PlaybackId;
                _isClipResolved = false;
                _isCueRegistered = _config.HasCue(snapshot.CueName);
            }

            if (_isCueRegistered && !_isClipResolved)
            {
                // ランダム再生のCueは、鳴り始めて波形が分かるまでクリップを決められない。
                int index = _config.FindEntryIndex(snapshot.CueName, snapshot.WaveSampleCount);
                if (index != VoiceLipSyncConfig.NOT_FOUND_INDEX)
                {
                    ClipIndex = index;
                    _isClipResolved = true;
                }
            }

            if (!_isClipResolved)
            {
                CloseMouth(deltaTime);
                return;
            }

            ClipTime = snapshot.PlayedSeconds;
            Weight = 1f;
        }

        /// <summary>
        ///     Voiceが鳴っていない間の状態を更新する。
        /// </summary>
        /// <param name="deltaTime"> 前回の更新からの経過時間（秒）。 </param>
        public void UpdateStopped(float deltaTime)
        {
            _hasPlayback = false;
            _isClipResolved = false;
            CloseMouth(deltaTime);
        }

        private readonly VoiceLipSyncConfig _config;
        private readonly float _closeSeconds;
        private uint _playbackId;
        private bool _hasPlayback;
        private bool _isCueRegistered;
        private bool _isClipResolved;

        /// <summary>
        ///     直前の口の形から、口を閉じる向きへ重みを下げる。
        /// </summary>
        private void CloseMouth(float deltaTime)
        {
            Weight = _closeSeconds > 0f
                ? Mathf.MoveTowards(Weight, 0f, deltaTime / _closeSeconds)
                : 0f;
        }
    }
}
