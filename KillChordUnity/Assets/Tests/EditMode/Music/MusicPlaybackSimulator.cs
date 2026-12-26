using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.Persistent.Music;
using System;
using System.Threading;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     曲を鳴らさずに再生時刻だけを進め、予約した処理を実際の MusicSyncService で実行します。
    /// </summary>
    internal sealed class MusicPlaybackSimulator : IMusicActionScheduler
    {
        /// <summary>
        ///     BPM120の曲を、先頭から再生した状態で生成します。
        /// </summary>
        public MusicPlaybackSimulator()
        {
            _musicSyncService = new MusicSyncService(
                new RhythmDefinition(RhythmTestData.BPM),
                RhythmTestData.CreateJudgmentDefinition());
            PlayTo(0d);
        }

        /// <summary>
        ///     指定した時刻まで曲を進め、時刻を迎えた予約を実行します。
        /// </summary>
        /// <param name="playTime"> 曲の再生時刻です。 </param>
        public void PlayTo(double playTime)
        {
            _playTime = playTime;
            _musicSyncService.Update(playTime);
        }

        /// <inheritdoc />
        public double Schedule(in MusicSyncSpec musicSpec, Action action, CancellationToken cancellationToken)
        {
            ExecuteRequestTiming timing = new(
                musicSpec.BarFlag, new Beat(musicSpec.TimeSignature, musicSpec.TargetBeat));

            return _musicSyncService.RegisterAction(
                _playTime * RhythmTestData.BPM / SECONDS_PER_MINUTE, timing, action, cancellationToken);
        }

        private const double SECONDS_PER_MINUTE = 60d;

        private readonly MusicSyncService _musicSyncService;
        private double _playTime;
    }
}
