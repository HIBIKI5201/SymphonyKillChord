using CriWare;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Utility.Constant;
using KillChord.Runtime.Utility.Diagnostics;
using KillChord.Runtime.View.Persistent.Music;
using R3;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Music
{
    /// <summary>
    ///     音楽との同期タイミングを管理するViewクラス。
    /// </summary>
    [DefaultExecutionOrder(-900)]
    [AddComponentMenu("KillChord/View/Music/MusicSyncView")]
    public class MusicSyncView : MonoBehaviour
    {
        /// <summary> 音楽同期状態。 </summary>
        public MusicSyncState MusicSyncState => _musicSyncState;

        /// <summary>
        ///     依存オブジェクトをバインドする。
        /// </summary>
        /// <param name="musicPlayer"> 音楽プレイヤー。 </param>
        /// <param name="musicSyncState"> 音楽同期状態。 </param>
        /// <param name="musicSyncController"> 音楽同期コントローラー。 </param>
        /// <param name="testBpm"> BGMのキューからビート同期情報を取れないときに使う予備のBPM。 </param>
        /// <param name="beatOffsetSeconds"> 音源先頭から最初の小節頭までの秒数。 </param>
        public void Bind(
            MusicPlayer musicPlayer,
            MusicSyncState musicSyncState,
            MusicSyncController musicSyncController,
            double testBpm,
            double beatOffsetSeconds)
        {
            _musicPlayer = musicPlayer;
            _musicSyncState = musicSyncState;
            _musicSyncController = musicSyncController;
            _musicViewModel = _musicPlayer.MusicVM;
            _testBpm = testBpm;
            _beatOffsetSeconds = beatOffsetSeconds;

            _musicViewModel.CueName
                .Subscribe(PlayBgm)
                .RegisterTo(destroyCancellationToken);
        }

        /// <summary>
        ///     ゲームプレイ中だけ音楽同期を更新し、終了時に入力系列を破棄する。
        /// </summary>
        public void SetGameplayActive(bool isActive)
        {
            _isGameplayActive = isActive;
            if (!isActive)
            {
                _musicSyncController?.ResetPlayback();
            }
        }

        private bool _isGameplayActive;
        private bool _hasMusicCue;
        private double _testBpm;
        private double _beatOffsetSeconds;
        private MusicPlayer _musicPlayer;
        private MusicViewModel _musicViewModel;
        private MusicSyncState _musicSyncState;
        private MusicSyncController _musicSyncController;
        /// <summary> ずれを調べるログを最後に出した小節の番号です。まだ出していない場合は-1です。 </summary>
        private long _lastDriftLogBarIndex = -1;
        /// <summary> ずれを調べるログで、前のフレームに取得したビート同期の拍の進捗です。 </summary>
        private float _lastBeatSyncProgress = -1f;
        /// <summary> ずれを調べるログで、1小節の間にビート同期の拍の進捗が変わった回数です。 </summary>
        private int _beatSyncProgressChangeCount;
        /// <summary> ずれを調べるログで、1小節の間のフレーム数です。 </summary>
        private int _driftLogFrameCount;

        /// <summary> ずれを調べるログで、曲の中の位置を求めるときの1周の小節数です。BGMの波形は16小節で1周します。 </summary>
        private const int DRIFT_LOG_LOOP_BAR_COUNT = 16;

        /// <summary>
        ///     毎フレームの更新処理。音楽同期コントローラーを更新する。
        /// </summary>
        private void Update()
        {
            if (!_isGameplayActive
                || !_hasMusicCue
                || _musicPlayer == null
                || _musicSyncState == null
                || _musicSyncController == null
                || _musicSyncState.Bpm <= 0
                || _musicSyncState.BeatLength <= 0)
            {
                // 同期を進められない間にカウントダウンが止まったままにならないよう、停止を取り消す。
                _musicSyncController?.CancelResumeHold();
                return;
            }

            double playbackTime = ReadPlaybackTime();
            if (playbackTime < 0d)
            {
                _musicSyncController.ResetPlayback();
                return;
            }

            _musicSyncController.Tick(playbackTime, Time.unscaledDeltaTime, Time.realtimeSinceStartupAsDouble);
            LogDriftPerBar(playbackTime);
        }

        /// <summary>
        ///     音楽の再生位置を秒で求める。
        ///     BGMのキューにビート同期情報があれば、その小節・拍・拍の進捗とBPMを正とし（#2369）、
        ///     取れないときは再生開始からの経過時間と予備のBPMを使う。
        /// </summary>
        /// <returns> 音楽の再生位置（秒）。 </returns>
        private double ReadPlaybackTime()
        {
            double elapsedPlayTime = _musicPlayer.Time;
            if (!_musicPlayer.TryGetBeatSyncInfo(out CriAtomExBeatSync.Info beatSync))
            {
                return _musicSyncController.ResolvePlayTime(elapsedPlayTime);
            }

            return _musicSyncController.ResolvePlayTime(
                elapsedPlayTime,
                (int)beatSync.barCount,
                (int)beatSync.beatCount,
                beatSync.beatProgress,
                (int)beatSync.numBeats,
                beatSync.bpm,
                Time.unscaledDeltaTime);
        }

        /// <summary>
        ///     試遊の確認用に、小節が変わるたびに、ゲーム側の再生時間と実際に鳴らしたサンプル数から求めた時間の差をログに出す。
        ///     エディタと、チェックを有効にしたビルド（UNITY_ENABLE_CHECKS）だけで出す。
        /// </summary>
        /// <param name="playbackTime"> ゲーム側の再生時間（秒）です。 </param>
        private void LogDriftPerBar(double playbackTime)
        {
#if UNITY_EDITOR || UNITY_ENABLE_CHECKS
            double barLength = _musicSyncState.BeatLength * MusicConstants.STANDARD_BEATS_PER_BAR;
            if (barLength <= 0d)
            {
                return;
            }

            // ビート同期の拍の進捗が、フレームごとにどれだけ細かく更新されるかを数える（#2369 の事前確認）。
            bool hasBeatSync = _musicPlayer.TryGetBeatSyncInfo(out CriAtomExBeatSync.Info beatSync);
            _driftLogFrameCount++;
            if (hasBeatSync && !Mathf.Approximately(beatSync.beatProgress, _lastBeatSyncProgress))
            {
                _beatSyncProgressChangeCount++;
                _lastBeatSyncProgress = beatSync.beatProgress;
            }

            long barIndex = (long)System.Math.Floor((playbackTime - _beatOffsetSeconds) / barLength);
            if (barIndex == _lastDriftLogBarIndex)
            {
                return;
            }

            _lastDriftLogBarIndex = barIndex;
            string beatSyncText = hasBeatSync
                ? $"CRI小節={beatSync.barCount} CRI拍={beatSync.beatCount} 拍の進捗={beatSync.beatProgress:F3} CRI_BPM={beatSync.bpm} 拍子={beatSync.numBeats} オフセット={beatSync.offset}ms ラベル={beatSync.label} 進捗の更新={_beatSyncProgressChangeCount}/{_driftLogFrameCount}フレーム ゲームの拍={_musicSyncState.AccurateBeat:F3}"
                : "CRIビート同期=取得できない";
            _beatSyncProgressChangeCount = 0;
            _driftLogFrameCount = 0;
            DevLog.Log($"[MusicBeatSync] 小節={barIndex} {beatSyncText}");
            double loopLength = barLength * DRIFT_LOG_LOOP_BAR_COUNT;
            double positionInLoop = playbackTime - _beatOffsetSeconds;
            positionInLoop -= System.Math.Floor(positionInLoop / loopLength) * loopLength;
            if (!_musicPlayer.TryGetPlayedSamples(out long numSamples, out int samplingRate))
            {
                DevLog.Log($"[MusicDrift] 小節={barIndex} ゲーム={playbackTime:F4}s 16小節内={positionInLoop:F4}s 実音=取得できない");
                return;
            }

            double audioTime = (double)numSamples / samplingRate;
            double differenceMs = (playbackTime - audioTime) * 1000d;
            DevLog.Log($"[MusicDrift] 小節={barIndex} ゲーム={playbackTime:F4}s 実音={audioTime:F4}s 差={differenceMs:+0.0;-0.0;0.0}ms サンプル={numSamples}/{samplingRate}Hz 16小節内={positionInLoop:F4}s");
#endif
        }

        /// <summary>
        ///     BGMを再生する際の処理。
        /// </summary>
        /// <param name="cueName"> キュー名。 </param>
        private void PlayBgm(string cueName)
        {
            _hasMusicCue = !string.IsNullOrEmpty(cueName);
            _lastDriftLogBarIndex = -1;
            _lastBeatSyncProgress = -1f;
            _beatSyncProgressChangeCount = 0;
            _driftLogFrameCount = 0;
            _musicSyncController.ResetPlayback();
            _musicSyncController.ResetBeatClock();
            _musicSyncController.SetRhythm(_testBpm, _beatOffsetSeconds);
        }
    }
}
