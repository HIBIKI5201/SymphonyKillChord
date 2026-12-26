using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace KillChord.Runtime.View.InGame.Animation
{
    /// <summary>
    ///     PlayableGraphを構築してアニメーションクリップをブレンド再生する純粋クラス。
    ///     enumを基にDictionaryでStateとPlayableを管理するため、状態追加時もコード変更不要。
    /// </summary>
    public sealed class PlayableAnimationController : IDisposable
    {
        /// <summary> PlayableAnimationControllerを初期化してPlayableGraphを構築する。 </summary>
        /// <param name="animator"> アニメーションを再生するAnimator。 </param>
        /// <param name="clips"> アニメーションクリップの配列。 </param>
        /// <param name="faceClips"> 体の動きに重ねる、表情だけを動かすクリップの配列。末尾で表情が無い状態に戻ること。使わない場合はnull。 </param>
        public PlayableAnimationController(
            Animator animator, AnimationClip[] clips, AnimationClip[] faceClips = null)
        {
            if (animator == null) throw new ArgumentNullException(nameof(animator));
            if (clips == null) throw new ArgumentNullException(nameof(clips));

            _clips = clips;
            _playables = new List<AnimationClipPlayable>(clips.Length);

            // PlayableGraphを構築する
            _graph = PlayableGraph.Create(GRAPH_NAME);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            var output = AnimationPlayableOutput.Create(_graph, OUTPUT_NAME, animator);
            _mixer = AnimationMixerPlayable.Create(_graph, clips.Length);

            // インデックス順にclipをMixerへ登録する
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null)
                {
                    _playables.Add(default);      // 未定義種別：再生対象なし・ウェイト0
                    _mixer.SetInputWeight(i, 0f);
                    continue;
                }
                var playable = AnimationClipPlayable.Create(_graph, clips[i]);
                playable.SetApplyFootIK(false);
                playable.SetApplyPlayableIK(false);
                _graph.Connect(playable, 0, _mixer, i);
                _mixer.SetInputWeight(i, 0f);
                _playables.Add(playable);
            }

            // 初期状態をIndex0（Idle）に設定する
            _mixer.SetInputWeight(0, 1f);

            if (faceClips != null && faceClips.Length > 0)
            {
                _faceClips = faceClips;
                _faceMixer = CreateFaceMixer(faceClips);
                _faceMask = CreateFaceMask();
                _layerMixer = AnimationLayerMixerPlayable.Create(_graph, LAYER_COUNT);
                _graph.Connect(_mixer, 0, _layerMixer, BODY_LAYER);
                _graph.Connect(_faceMixer, 0, _layerMixer, FACE_LAYER);
                _layerMixer.SetInputWeight(BODY_LAYER, 1f);
                _layerMixer.SetInputWeight(FACE_LAYER, 0f);
                _layerMixer.SetLayerMaskFromAvatarMask(FACE_LAYER, _faceMask);
                output.SetSourcePlayable(_layerMixer);
            }
            else
            {
                output.SetSourcePlayable(_mixer);
            }

            _graph.Play();
        }

        /// <summary>
        ///     体の動きに重ねる表情クリップを設定する。
        /// </summary>
        /// <param name="index"> 表情クリップのインデックス。範囲外の場合は、直前のクリップのまま重みだけを変える。 </param>
        /// <param name="time"> クリップ内の再生位置（秒）。 </param>
        /// <param name="weight"> 表情の重み（0〜1）。0にすると表情が無い状態に戻す。 </param>
        public void SetFaceClip(int index, double time, float weight)
        {
            if (!_faceMixer.IsValid())
            {
                return;
            }

            if (index >= 0 && index < _faceMixer.GetInputCount())
            {
                if (index != _faceClipIndex && _faceClips[index] != null)
                {
                    if (_faceClipIndex >= 0)
                    {
                        _faceMixer.SetInputWeight(_faceClipIndex, 0f);
                    }

                    _faceMixer.SetInputWeight(index, 1f);
                    _faceClipIndex = index;
                }

                Playable playable = _faceMixer.GetInput(index);
                if (playable.IsValid())
                {
                    playable.SetTime(time);
                }
            }

            if (weight <= 0f && _faceClipIndex >= 0)
            {
                // 重みが0のレイヤーは評価されず、直前の表情が残ってしまう。
                // 表情クリップは末尾で必ず表情が無い状態に戻るため、末尾を表示して元の顔に戻す。
                _faceMixer.GetInput(_faceClipIndex).SetTime(_faceClips[_faceClipIndex].length);
                weight = 1f;
            }

            _layerMixer.SetInputWeight(FACE_LAYER, Mathf.Clamp01(weight));
        }

        /// <summary> 指定したStateのブレンドウェイトを設定する。 </summary>
        /// <param name="state"> アニメーション状態。 </param>
        /// <param name="weight"> ウェイト（0〜1）。 </param>
        public void SetWeight(int index, float weight)
        {
            if (index < 0 || index >= _playables.Count)
            {
                return;
            }

            _mixer.SetInputWeight(index, Mathf.Clamp01(weight));
        }

        /// <summary>
        ///     全Playableの再生速度を設定する。
        ///     bpm / 60f を渡すことでBPMに同期した速度で再生される。
        /// </summary>
        /// <param name="speed"> 再生速度（bpm / 60f）。 </param>
        public void SetAnimationSpeed(float speed)
        {
            foreach (var playable in _playables)
            {
                if (playable.IsValid())
                {
                    playable.SetSpeed(speed);
                }
            }
        }

        /// <summary>
        ///     指定インデックスのクリップだけ再生速度を設定する。
        /// </summary>
        /// <param name="index"> クリップのインデックス。 </param>
        /// <param name="speed"> 再生速度（bpm / 60f）。 </param>
        public void SetClipSpeed(int index, float speed)
        {
            if (index < 0 || index >= _playables.Count || !_playables[index].IsValid()) { return; }
            _playables[index].SetSpeed(speed);
        }

        // クリップを先頭に戻して再生位置をリセットする（先頭から確実に再生させたい時に呼ぶ）
        /// <summary>
        ///     指定インデックスのクリップの再生位置を先頭に戻す。
        /// </summary>
        public void ReplayClipAtIndex(int index)
        {
            if (index < 0 || index >= _playables.Count) return;
            _playables[index].SetTime(0.0);
            // MixerでのウェイトはView側でフェードする想定なのでここでは再生位置のみリセットする
        }

        /// <summary>
        ///     指定インデックスのクリップの再生位置を設定する。
        ///     曲の途中で生成したキャラクターのロコモーションを拍に合わせるときに使う。
        /// </summary>
        /// <param name="index"> クリップのインデックス。 </param>
        /// <param name="time"> クリップ内の再生位置（秒）。 </param>
        public void SetClipTime(int index, double time)
        {
            if (index < 0 || index >= _playables.Count || !_playables[index].IsValid()) return;
            _playables[index].SetTime(time);
        }

        // 生のクリップ長（秒）を返す
        /// <summary>
        ///     指定インデックスのクリップの長さを返す。範囲外や未設定の場合は 0 を返す。
        /// </summary>
        public float GetClipLength(int index)
        {
            if (index < 0 || index >= _clips.Length) return 0f;
            return _clips[index] != null ? _clips[index].length : 0f;
        }

        /// <summary>
        /// プレイ可能な状態であれば、指定したStateのクリップをワンショット再生する。
        /// </summary>
        public void PlayOneShot(int index)
        {
            if (index < 0 || index >= _playables.Count)
            {
                return;
            }

            _playables[index].SetTime(0.0);
            //_mixer.SetInputWeight(index, 1f);
        }

        /// <summary> PlayableGraphを破棄する。 </summary>
        public void Dispose()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }

            if (_faceMask != null)
            {
                UnityEngine.Object.Destroy(_faceMask);
            }

            _playables.Clear();
        }
        private const string GRAPH_NAME = "CharacterAnimationGraph";
        private const string OUTPUT_NAME = "AnimationOutput";
        private const int BODY_LAYER = 0;
        private const int FACE_LAYER = 1;
        private const int LAYER_COUNT = 2;

        private readonly PlayableGraph _graph;
        private readonly AnimationMixerPlayable _mixer;
        // Playableをリストで管理することで、状態追加時もコード変更不要にする。
        private readonly List<AnimationClipPlayable> _playables;
        private readonly AnimationClip[] _clips;
        private readonly AnimationClip[] _faceClips;
        private readonly AnimationMixerPlayable _faceMixer;
        private readonly AnimationLayerMixerPlayable _layerMixer;
        private readonly AvatarMask _faceMask;
        private int _faceClipIndex = -1;

        /// <summary>
        ///     表情クリップを並べたMixerを作る。再生位置は外から毎フレーム指定するため、自動では進めない。
        /// </summary>
        private AnimationMixerPlayable CreateFaceMixer(AnimationClip[] faceClips)
        {
            // 再生の途中でクリップをつなぎ替えるとAnimatorの再バインドが起きるため、最初に全て登録しておく。
            AnimationMixerPlayable mixer = AnimationMixerPlayable.Create(_graph, faceClips.Length);
            for (int i = 0; i < faceClips.Length; i++)
            {
                if (faceClips[i] == null)
                {
                    continue;
                }

                AnimationClipPlayable playable = AnimationClipPlayable.Create(_graph, faceClips[i]);
                playable.SetApplyFootIK(false);
                playable.SetApplyPlayableIK(false);
                playable.SetSpeed(0d);
                _graph.Connect(playable, 0, mixer, i);
                mixer.SetInputWeight(i, 0f);
            }

            return mixer;
        }

        /// <summary>
        ///     Humanoidの全部位を外したマスクを作る。表情クリップが体の姿勢を上書きしないようにする。
        /// </summary>
        private static AvatarMask CreateFaceMask()
        {
            AvatarMask mask = new();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            }

            return mask;
        }
    }
}
