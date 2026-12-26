using KillChord.Runtime.Adaptor.InGame.Animation;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.View.Persistent.Voice;
using System;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Animation
{
    /// <summary>
    ///     キャラクターアニメーションの再生と計算をView層で完結させる。
    /// </summary>
    [AddComponentMenu("KillChord/View/Animation/CharacterAnimationView")]
    public sealed class CharacterAnimationView : MonoBehaviour
    {
        /// <summary>
        ///     依存コンポーネントを注入してPlayableAnimationControllerを構築する。
        /// </summary>
        /// <param name="context"> アニメーションのView側依存。 </param>
        /// <param name="clips"> 再生対象のアニメーションクリップ一覧。 </param>
        /// <param name="musicSyncState"> BPM参照元。 </param>
        /// <param name="justSlowMotionViewModel"> ジャスト成立時のスローモーションの再生倍率の参照元。未指定ならスローをかけない。 </param>
        /// <param name="isAttackSlowMotionExcluded"> 攻撃の構えと攻撃のクリップにスローをかけないならtrue。攻撃判定が曲の拍で決まる敵に使う。 </param>
        public void Initialize(
            CharacterAnimationViewContext context,
            AnimationClip[] clips,
            MusicSyncState musicSyncState,
            JustSlowMotionViewModel justSlowMotionViewModel = null,
            bool isAttackSlowMotionExcluded = false)
        {
            _context = context;
            _musicSyncState = musicSyncState;
            _justSlowMotionViewModel = justSlowMotionViewModel;
            _isAttackSlowMotionExcluded = isAttackSlowMotionExcluded;
            _locomotionCalculator = new CharacterAnimationLocomotionCalculator();
            _oneShotTimingCalculator = new CharacterAnimationOneShotTimingCalculator();
            _weights = clips != null
                ? new float[clips.Length]
                : System.Array.Empty<float>();

            if (_animator == null)
            {
                _animator = GetComponent<Animator>();
            }

            _playableController = new PlayableAnimationController(_animator, clips, CreateLipSyncClips());
            if (_context?.Signal is CharacterAnimationSignal signal)
            {
                signal.OnRequested += HandleRequestedHandler;
                signal.OnCancelRequested += HandleCancelRequestedHandler;
            }
            _isInitialized = true;
        }

        /// <summary>
        ///     毎フレーム、計算結果をPlayableへ反映する。
        /// </summary>
        private void Update()
        {
            if (!_isInitialized)
            {
                return;
            }

            if (_context == null)
            {
                return;
            }

            _locomotionCalculator.SetBpm(_musicSyncState != null ? (float)_musicSyncState.Bpm : 60f);
            _locomotionCalculator.SetVelocity(_context.ViewModel.Velocity);
            _locomotionCalculator.UpdateWalkWeight(Time.deltaTime, _locomotionBlendSeconds);
            TrySyncLocomotionPhase();
            Array.Clear(_weights, 0, _weights.Length);
            _locomotionCalculator.ApplyBaseWeights(_weights);

            float target = _context.ViewModel.IsReserving ? 1f : 0f;
            _reserveBlend = Mathf.MoveTowards(
                _reserveBlend, target, Time.deltaTime / Mathf.Max(0.0001f, _reserveBlendSeconds));

            if (_reserveBlend > 0f)
            {
                for (int i = 0; i < _weights.Length; i++)
                {
                    _weights[i] *= (1f - _reserveBlend);   // ロコモーションを退ける
                }
                int reservedIndex = (int)CharacterAnimationClipType.Reserved;
                _weights[reservedIndex] = Mathf.Max(_weights[reservedIndex], _reserveBlend);
            }

            ApplyOverlayWeight();

            // ジャストのスローモーションは再生速度だけにかけ、ワンショットの終了判定などの時間は変えない。
            float slowMotionScale = _justSlowMotionViewModel != null
                ? _justSlowMotionViewModel.GetCurrentPlaybackScale()
                : 1f;
            _playableController.SetAnimationSpeed(_locomotionCalculator.AnimationSpeed * slowMotionScale);
            if (_isAttackSlowMotionExcluded)
            {
                // 攻撃判定は曲の拍で決まりスローの影響を受けないため、構えと攻撃の動きも曲の速さのまま再生する。
                _playableController.SetClipSpeed(
                    (int)CharacterAnimationClipType.Reserved, _locomotionCalculator.AnimationSpeed);
                _playableController.SetClipSpeed(
                    (int)CharacterAnimationClipType.Attack, _locomotionCalculator.AnimationSpeed);
            }
            for (int i = 0; i < _weights.Length; i++)
            {
                _playableController.SetWeight(i, _weights[i]);
            }

            UpdateLipSync();
        }

        /// <summary>
        ///     PlayableGraphを破棄する。
        /// </summary>
        private void OnDestroy()
        {
            if (_context?.Signal is CharacterAnimationSignal signal)
            {
                signal.OnRequested -= HandleRequestedHandler;
                signal.OnCancelRequested -= HandleCancelRequestedHandler;
            }

            _playableController?.Dispose();
        }

        /// <summary>
        ///     ワンショット再生を開始し、オーバーレイ状態を初期化する。
        /// </summary>
        /// <param name="request"> 再生要求です。 </param>
        private void HandleRequestedHandler(CharacterAnimationRequest request)
        {
            if (_playableController == null)
            {
                return;
            }

            int index = request.Index;
            bool shouldSkipEnterBlend = request.IsEnterBlendSkippedOnSameClip
                && HasActiveOverlay()
                && _overlayIndex == index;
            _playableController.PlayOneShot(index);
            _overlayIndex = index;
            _overlayBaseDuration = request.BaseDurationSeconds;
            _overlayEnterBlendDuration = shouldSkipEnterBlend
                ? 0f
                : request.EnterBlendDurationSeconds;
            _overlayExitBlendDuration = request.ExitBlendDurationSeconds;
            _overlayElapsedBaseTime = 0f;
            _shouldNotifyDodgeEnded = request.IsDodgeEndNotified;
            _canCancelOverlayByMovement = request.IsCancelableByMovement;
            _hasNotifiedOneShotEnded = false;
            ResetOverlayCancellation();
        }

        /// <summary>
        ///     再生中のワンショットを途中終了させ、ロコモーションへ戻す。
        /// </summary>
        private void HandleCancelRequestedHandler()
        {
            if (!HasActiveOverlay())
            {
                return;
            }

            // 経過時間をexitブレンド開始位置まで進め、既存の終了補間でロコモーションへ戻す。
            float exitBlendDuration = Mathf.Clamp(_overlayExitBlendDuration, 0f, _overlayBaseDuration);

            if (exitBlendDuration <= 0f)
            {
                CompleteOverlay();
                return;
            }

            float exitBlendStart = Mathf.Clamp(_overlayBaseDuration - exitBlendDuration, 0f, _overlayBaseDuration);
            _overlayElapsedBaseTime = Mathf.Max(_overlayElapsedBaseTime, exitBlendStart);
        }

        /// <summary>
        ///     ワンショットのオーバーレイウェイトを反映する。
        /// </summary>
        private void ApplyOverlayWeight()
        {
            if (!HasActiveOverlay())
            {
                return;
            }

            // 重ねて再生中のアニメーションの重みを求める。取り消し中は抜けるときの重みを使う。
            TryStartOverlayCancellation();
            float weight = _isOverlayCancelling
                ? CalculateOverlayCancellationWeight()
                : CalculateOverlayWeight();

            _weights[_overlayIndex] = Mathf.Max(_weights[_overlayIndex], weight);

            // 他のアニメーションの重みは、残りの割合に合わせて小さくする。
            float otherScale = 1f - weight;
            for (int i = 0; i < _weights.Length; i++)
            {
                if (i == _overlayIndex)
                {
                    continue;
                }

                _weights[i] *= otherScale;
            }

            // 経過時間を進め、終わったら重ねての再生を終える。
            float progressDelta = _oneShotTimingCalculator.GetBaseProgressDelta(
                Time.deltaTime,
                _locomotionCalculator.AnimationSpeed);

            if (_isOverlayCancelling)
            {
                _overlayCancelElapsedBaseTime += progressDelta;
                if (_overlayCancelElapsedBaseTime >= _overlayExitBlendDuration)
                {
                    CompleteOverlay();
                }

                return;
            }

            _overlayElapsedBaseTime += progressDelta;
            if (_overlayElapsedBaseTime >= _overlayBaseDuration)
            {
                CompleteOverlay();
            }
        }

        [SerializeField, Tooltip("Playableを駆動するAnimatorです。")]
        private Animator _animator;
        [SerializeField, Tooltip("予約ブレンド時間です。")]
        private float _reserveBlendSeconds = 0.1f;
        [SerializeField, Tooltip("IdleとWalkを切り替えるブレンド時間（秒）です。")]
        private float _locomotionBlendSeconds = 0.15f;
        [SerializeField, Tooltip("口パクを合わせるVoiceの再生元です。口パクをしないキャラクターでは未設定にします。")]
        private VoiceSource _lipSyncVoiceSource;
        [SerializeField, Tooltip("VoiceのCueと口パクのクリップの対応表です。口パクをしないキャラクターでは未設定にします。")]
        private VoiceLipSyncConfig _lipSyncConfig;
        [SerializeField, Min(0f), Tooltip("Voiceが途中で止まったときに、口を閉じきるまでの時間（秒）です。")]
        private float _lipSyncCloseSeconds = 0.1f;

        private PlayableAnimationController _playableController;
        private VoiceLipSyncTracker _lipSyncTracker;
        private CharacterAnimationLocomotionCalculator _locomotionCalculator;
        private CharacterAnimationOneShotTimingCalculator _oneShotTimingCalculator;
        private ICharacterAnimationViewContext _context;
        private MusicSyncState _musicSyncState;
        private JustSlowMotionViewModel _justSlowMotionViewModel;
        private float[] _weights;
        private bool _isInitialized;
        private bool _isAttackSlowMotionExcluded;
        private float _overlayBaseDuration;
        private float _overlayEnterBlendDuration;
        private float _overlayExitBlendDuration;
        private float _overlayElapsedBaseTime;
        private float _overlayCancelStartWeight;
        private float _overlayCancelElapsedBaseTime;
        private float _reserveBlend;
        private int _overlayIndex = -1;
        private bool _shouldNotifyDodgeEnded;
        private bool _canCancelOverlayByMovement;
        private bool _isOverlayCancelling;
        private bool _hasStoppedSinceOverlayStarted;
        private bool _hasNotifiedOneShotEnded;
        private bool _hasSyncedLocomotionPhase;

        /// <summary>
        ///     口パクの設定があれば追跡を始め、重ねて再生するクリップの一覧を返す。
        /// </summary>
        /// <returns> 口パクのクリップ一覧。口パクをしない場合はnull。 </returns>
        private AnimationClip[] CreateLipSyncClips()
        {
            if (_lipSyncVoiceSource == null || _lipSyncConfig == null || _lipSyncConfig.Entries.Count == 0)
            {
                return null;
            }

            AnimationClip[] clips = new AnimationClip[_lipSyncConfig.Entries.Count];
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i] = _lipSyncConfig.Entries[i].Clip;
            }

            _lipSyncTracker = new VoiceLipSyncTracker(_lipSyncConfig, _lipSyncCloseSeconds);
            return clips;
        }

        /// <summary>
        ///     Voiceの再生位置に合わせて口を動かす。
        /// </summary>
        private void UpdateLipSync()
        {
            if (_lipSyncTracker == null)
            {
                return;
            }

            // ポーズで時間が止まっていても、止まったVoiceの口は閉じる。
            if (_lipSyncVoiceSource.TryGetPlaybackSnapshot(out VoicePlaybackSnapshot snapshot))
            {
                _lipSyncTracker.UpdatePlaying(snapshot, Time.unscaledDeltaTime);
            }
            else
            {
                _lipSyncTracker.UpdateStopped(Time.unscaledDeltaTime);
            }

            _playableController.SetFaceClip(
                _lipSyncTracker.ClipIndex, _lipSyncTracker.ClipTime, _lipSyncTracker.Weight);
        }

        /// <summary>
        ///     ワンショットオーバーレイが有効か判定する。
        /// </summary>
        /// <returns> 有効な場合はtrue。 </returns>
        private bool HasActiveOverlay()
        {
            return _overlayBaseDuration > 0f
                && _weights != null
                && _overlayIndex >= 0
                && _overlayIndex < _weights.Length
                && (_isOverlayCancelling || _overlayElapsedBaseTime < _overlayBaseDuration);
        }

        /// <summary>
        ///     曲の再生が始まっていれば、IdleとWalkのクリップを曲の現在の拍位置へ一度だけ頭出しする。
        ///     曲の途中で生成した敵でも、歩きの位相が拍に合うようにする。
        /// </summary>
        private void TrySyncLocomotionPhase()
        {
            if (_hasSyncedLocomotionPhase
                || _musicSyncState == null
                || _musicSyncState.BeatLength <= 0d
                || _musicSyncState.PlayTime <= 0d)
            {
                return;
            }

            // 小節頭より前でも位相を求められるよう、AccurateBeatではなく再生時間から拍数を求める。
            double beat = (_musicSyncState.PlayTime - _musicSyncState.BeatOffsetSeconds) / _musicSyncState.BeatLength;
            SyncClipPhase((int)CharacterAnimationClipType.Idle, beat);
            SyncClipPhase((int)CharacterAnimationClipType.Walk, beat);
            _hasSyncedLocomotionPhase = true;
        }

        /// <summary>
        ///     指定クリップの再生位置を拍位置に合わせる。
        /// </summary>
        /// <param name="index"> クリップのインデックス。 </param>
        /// <param name="beat"> 最初の小節頭からの拍数。 </param>
        private void SyncClipPhase(int index, double beat)
        {
            float clipLength = _playableController.GetClipLength(index);
            _playableController.SetClipTime(index, _locomotionCalculator.CalculateClipTime(beat, clipLength));
        }

        /// <summary>
        ///     停止状態から移動を開始した場合にオーバーレイのキャンセルを開始する。
        /// </summary>
        private void TryStartOverlayCancellation()
        {
            if (!_canCancelOverlayByMovement || _isOverlayCancelling)
            {
                return;
            }

            float exitBlendDuration = Mathf.Clamp(_overlayExitBlendDuration, 0f, _overlayBaseDuration);
            float exitBlendStart = Mathf.Max(0f, _overlayBaseDuration - exitBlendDuration);
            if (_overlayElapsedBaseTime >= exitBlendStart)
            {
                return;
            }

            // 停止を観測するまではキャンセルしない。硬直中に移動入力が無効化される前提で、
            // 「硬直解除後に移動を開始した」場合のみキャンセル対象とする。
            if (_context.ViewModel.Velocity.sqrMagnitude < Square(CharacterAnimationLocomotionCalculator.WALK_THRESHOLD))
            {
                _hasStoppedSinceOverlayStarted = true;
                return;
            }

            if (!_hasStoppedSinceOverlayStarted)
            {
                return;
            }

            // 開始ブレンド中はキャンセルしない。ウェイトが上がりきる前に0へ補間すると、
            // キャンセル開始ウェイトが0のままとなりワンショットが一切再生されないため。
            float enterBlendDuration = Mathf.Clamp(_overlayEnterBlendDuration, 0f, _overlayBaseDuration);
            if (_overlayElapsedBaseTime < enterBlendDuration)
            {
                return;
            }

            _overlayCancelStartWeight = CalculateOverlayWeight();
            _overlayCancelElapsedBaseTime = 0f;
            _isOverlayCancelling = true;
        }

        /// <summary>
        ///     キャンセル開始時のウェイトから終了ブレンド時間をかけて0へ補間する。
        /// </summary>
        /// <returns> キャンセル中のオーバーレイウェイトです。 </returns>
        private float CalculateOverlayCancellationWeight()
        {
            if (_overlayExitBlendDuration <= 0f)
            {
                return 0f;
            }

            float progress = _overlayCancelElapsedBaseTime / _overlayExitBlendDuration;
            return Mathf.Lerp(_overlayCancelStartWeight, 0f, progress);
        }

        /// <summary>
        ///     オーバーレイを終了し、必要に応じて回避終了を通知する。
        /// </summary>
        private void CompleteOverlay()
        {
            if (!_hasNotifiedOneShotEnded)
            {
                _hasNotifiedOneShotEnded = true;
                if (_shouldNotifyDodgeEnded
                    && _context.Signal is CharacterAnimationSignal signal)
                {
                    signal.NotifyOneShotEnded();
                }
            }

            _overlayIndex = -1;
            _canCancelOverlayByMovement = false;
            ResetOverlayCancellation();
        }

        /// <summary>
        ///     移動キャンセルの進行状態を初期化する。
        /// </summary>
        private void ResetOverlayCancellation()
        {
            _isOverlayCancelling = false;
            _hasStoppedSinceOverlayStarted = false;
            _overlayCancelStartWeight = 0f;
            _overlayCancelElapsedBaseTime = 0f;
        }

        /// <summary>
        ///     現在のオーバーレイウェイトを計算する。
        /// </summary>
        /// <returns> オーバーレイウェイトです。 </returns>
        private float CalculateOverlayWeight()
        {
            if (_overlayBaseDuration <= 0f)
            {
                return 1f;
            }

            float enterBlendDuration = Mathf.Clamp(_overlayEnterBlendDuration, 0f, _overlayBaseDuration);
            float exitBlendDuration = Mathf.Clamp(_overlayExitBlendDuration, 0f, _overlayBaseDuration);
            float exitBlendStart = Mathf.Max(0f, _overlayBaseDuration - exitBlendDuration);

            if (enterBlendDuration > 0f && _overlayElapsedBaseTime < enterBlendDuration)
            {
                return Mathf.InverseLerp(0f, enterBlendDuration, _overlayElapsedBaseTime);
            }

            if (exitBlendDuration > 0f && _overlayElapsedBaseTime >= exitBlendStart)
            {
                return 1f - Mathf.InverseLerp(exitBlendStart, _overlayBaseDuration, _overlayElapsedBaseTime);
            }

            return 1f;
        }

        /// <summary>
        /// 2乗
        /// </summary>
        private float Square(float x)
        {
            return x * x;
        }
    }
}
