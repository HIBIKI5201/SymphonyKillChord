using KillChord.Runtime.Adaptor.Persistent.Environment;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Utility.Constant;
using R3;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     音楽との同期タイミングの更新を制御するコントローラークラス。
    /// </summary>
    public class MusicSyncController : IDisposable
    {
        /// <summary>
        ///     新しいコントローラーを生成する。
        /// </summary>
        /// <param name="musicSyncState"> 音楽同期状態。 </param>
        /// <param name="musicSyncService"> 音楽同期サービス。 </param>
        /// <param name="environmentSettingsViewModel">
        ///     リズム判定オフセットを公開する環境設定ViewModel。
        ///     未指定の場合はオフセット0秒として扱う。
        /// </param>
        public MusicSyncController(
            MusicSyncState musicSyncState,
            IMusicSyncService musicSyncService,
            IEnvironmentSettingsViewModel environmentSettingsViewModel = null)
        {
            _musicSyncState = musicSyncState;
            _musicSyncService = musicSyncService;
            _environmentSettingsViewModel = environmentSettingsViewModel;
        }

        /// <summary> ポーズ解除のカウントダウンのために同期を止めている間はtrue。 </summary>
        public ReadOnlyReactiveProperty<bool> IsResumeHolding => _isResumeHolding;

        /// <summary> 同期の再開までに残っている拍の数。止めていないときは0。 </summary>
        public ReadOnlyReactiveProperty<int> ResumeRemainingBeatCount => _resumeRemainingBeatCount;

        /// <summary>
        ///     毎フレームの更新処理を行う。
        ///     ユーザー設定のリズム判定オフセットを再生時間へ加算してから同期状態・判定処理へ渡す。
        ///     ポーズ解除のカウントダウン中は、ゲーム側の時間がポーズした時刻へ戻るまで同期を止める。
        /// </summary>
        /// <param name="playTime"> 現在の再生時間。 </param>
        /// <param name="unscaledDeltaSeconds"> 前フレームからの実時間の経過秒数。 </param>
        /// <param name="realtimeSeconds"> 更新した実時間（Time.realtimeSinceStartup と同じ基準の秒）。分からなければNaN。 </param>
        public void Tick(double playTime, double unscaledDeltaSeconds = 0d, double realtimeSeconds = double.NaN)
        {
            if (_isDisposed)
            {
                return;
            }

            if (_hold.IsHolding)
            {
                double holdPlayTime = ToAdjustedPlayTime(playTime);
                if (!_hold.TryRelease(holdPlayTime, unscaledDeltaSeconds))
                {
                    _resumeRemainingBeatCount.Value = _hold.CalculateRemainingBeatCount(
                        holdPlayTime,
                        _musicSyncState.BeatLength,
                        _musicSyncState.BeatOffsetSeconds);
                    return;
                }

                // 解除したフレームは、ポーズした時刻から続けて同期を進める。
                PublishHoldState();
            }

            double adjustedPlayTime = ToAdjustedPlayTime(playTime);
            _lastAdjustedPlayTime = adjustedPlayTime;
            _hasTicked = true;

            _musicSyncState.UpdatePlayTime(adjustedPlayTime, realtimeSeconds);
            _musicSyncService.Update(adjustedPlayTime);
        }

        /// <summary>
        ///     BGMを先に再生してカウントダウンするために、ゲーム側の同期を止める。
        ///     BGMが1小節進む間に、ゲーム側の時間がポーズした時刻へ戻るよう換算をずらす。
        /// </summary>
        /// <returns> 同期を止めた場合はtrue。拍を求められない、またはすでに止めている場合はfalse。 </returns>
        public bool TryBeginResumeHold()
        {
            double beatLength = _musicSyncState.BeatLength;
            if (_hold.IsHolding || !_hasTicked || beatLength <= 0d)
            {
                return false;
            }

            // 小節単位でずらし、曲の小節頭とゲーム側の小節頭を揃えたままにする。
            double barLength = beatLength * MusicConstants.STANDARD_BEATS_PER_BAR;
            _hold.Begin(_lastAdjustedPlayTime, barLength, barLength * HOLD_TIMEOUT_BAR_COUNT + HOLD_TIMEOUT_MARGIN_SECONDS);
            PublishHoldState();
            return true;
        }

        /// <summary>
        ///     カウントダウンを取りやめ、加えたずれを取り消して同期の停止を解除する。
        /// </summary>
        public void CancelResumeHold()
        {
            if (!_hold.IsHolding)
            {
                return;
            }

            _hold.Cancel();
            PublishHoldState();
        }

        /// <summary>
        ///     ビート同期情報が取れないフレームの再生位置を求める。
        ///     一度でもビート同期情報で位置を求めていれば、時間の基準を混ぜないよう、その位置を使い続ける。
        /// </summary>
        /// <param name="elapsedPlayTime"> 再生開始からの経過時間（秒）。 </param>
        /// <returns> 音楽の再生位置（秒）。 </returns>
        public double ResolvePlayTime(double elapsedPlayTime)
        {
            return _beatClock.HasPosition ? ToBeatClockPlayTime() : elapsedPlayTime;
        }

        /// <summary>
        ///     CRI のビート同期情報から音楽の再生位置を求める（#2369）。
        ///     曲のBPMを正とし、BPMが変わったときは同期状態と判定へ反映する。
        ///     情報が不正なときは、再生開始からの経過時間を使う。
        /// </summary>
        /// <param name="elapsedPlayTime"> 再生開始からの経過時間（秒）。 </param>
        /// <param name="barCount"> CRI の小節数。 </param>
        /// <param name="beatCount"> 小節内の拍数。 </param>
        /// <param name="beatProgress"> 拍の進捗（0〜1）。 </param>
        /// <param name="numBeats"> 1小節の拍数。 </param>
        /// <param name="bpm"> 曲のBPM。 </param>
        /// <param name="unscaledDeltaSeconds"> 前フレームからの実時間の経過秒数。 </param>
        /// <returns> 音楽の再生位置（秒）。 </returns>
        public double ResolvePlayTime(
            double elapsedPlayTime,
            int barCount,
            int beatCount,
            float beatProgress,
            int numBeats,
            double bpm,
            double unscaledDeltaSeconds)
        {
            if (!_beatClock.Update(barCount, beatCount, beatProgress, numBeats, bpm, unscaledDeltaSeconds))
            {
                return ResolvePlayTime(elapsedPlayTime);
            }

            if (Math.Abs(_musicSyncState.Bpm - bpm) > BPM_CHANGE_TOLERANCE)
            {
                SetRhythm(bpm, _musicSyncState.BeatOffsetSeconds);
            }

            return ToBeatClockPlayTime();
        }

        /// <summary>
        ///     曲の切り替えに合わせて、ビート同期情報から求めた位置を破棄する。
        /// </summary>
        public void ResetBeatClock()
        {
            _beatClock.Reset();
        }

        /// <summary>
        ///     曲のBPMと小節頭のオフセットを、同期状態と判定の両方へ反映する。
        /// </summary>
        /// <param name="bpm"> 曲のBPM。 </param>
        /// <param name="beatOffsetSeconds"> 音源先頭から最初の小節頭までの秒数。 </param>
        public void SetRhythm(double bpm, double beatOffsetSeconds)
        {
            if (_isDisposed)
            {
                return;
            }

            // 同期状態は不正なBPMを受けると拍を0に戻すため、そのまま渡す。
            _musicSyncState.SetRhythm(bpm, beatOffsetSeconds);
            if (bpm <= 0d || double.IsNaN(bpm) || double.IsInfinity(bpm)
                || double.IsNaN(beatOffsetSeconds) || double.IsInfinity(beatOffsetSeconds))
            {
                return;
            }

            _musicSyncService.SetRhythmDefinition(new RhythmDefinition(bpm, beatOffsetSeconds));
        }

        /// <summary>
        ///     音源の停止・切り替えに合わせて入力とゲージ基準を破棄する。
        /// </summary>
        public void ResetPlayback()
        {
            _musicSyncService.ResetPlayback();
            _hold.Reset();
            _hasTicked = false;
            PublishHoldState();
        }

        /// <summary>
        ///     公開している状態の通知を破棄する。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _isResumeHolding.Dispose();
            _resumeRemainingBeatCount.Dispose();
        }

        /// <summary> 実時間でこの小節数を過ぎても同期が戻らないときは、ずれを取り消して再開する。 </summary>
        private const double HOLD_TIMEOUT_BAR_COUNT = 2d;

        /// <summary> 同期の停止を打ち切るまでの時間へ加える余裕（秒）。 </summary>
        private const double HOLD_TIMEOUT_MARGIN_SECONDS = 1d;

        /// <summary> ビート同期情報のBPMがこの値より変わったときだけ、BPMを置き換える。 </summary>
        private const double BPM_CHANGE_TOLERANCE = 0.001d;

        private readonly MusicSyncState _musicSyncState;
        private readonly IMusicSyncService _musicSyncService;
        private readonly IEnvironmentSettingsViewModel _environmentSettingsViewModel;
        private readonly MusicPlaybackHold _hold = new();
        /// <summary> CRI のビート同期情報から曲の頭からの通しの拍数を求める時計。 </summary>
        private readonly MusicBeatClock _beatClock = new();
        private readonly ReactiveProperty<bool> _isResumeHolding = new(false);
        private readonly ReactiveProperty<int> _resumeRemainingBeatCount = new(0);
        private double _lastAdjustedPlayTime;
        private bool _hasTicked;
        private bool _isDisposed;

        /// <summary>
        ///     音源の再生時間を、ずれと判定オフセットを反映したゲーム側の時間へ換算する。
        /// </summary>
        /// <param name="playTime"> 音源の再生時間。 </param>
        /// <returns> ゲーム側の再生時間。 </returns>
        private double ToAdjustedPlayTime(double playTime)
        {
            double rhythmOffsetSeconds = _environmentSettingsViewModel?.RhythmOffsetSeconds.CurrentValue ?? 0d;
            return playTime - _hold.ShiftSeconds + rhythmOffsetSeconds;
        }

        /// <summary>
        ///     ビート同期情報から求めた通しの拍数を、再生位置（秒）へ換算する。
        /// </summary>
        /// <returns> 音楽の再生位置（秒）。 </returns>
        private double ToBeatClockPlayTime()
        {
            return _musicSyncState.BeatOffsetSeconds + _beatClock.TotalBeats * _musicSyncState.BeatLength;
        }

        /// <summary>
        ///     同期の停止状態と残りの拍数を購読者へ通知する。
        /// </summary>
        private void PublishHoldState()
        {
            // 破棄した後は、通知先が無いため何もしない。
            if (_isDisposed)
            {
                return;
            }

            if (!_hold.IsHolding)
            {
                _resumeRemainingBeatCount.Value = 0;
            }

            _isResumeHolding.Value = _hold.IsHolding;
        }
    }
}
