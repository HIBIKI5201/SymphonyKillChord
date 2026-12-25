using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Utility.Constant;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Skill
{
    /// <summary>
    ///     連撃スキルのヒット間隔が、曲のBPMに合わせて変わることを検証します。
    /// </summary>
    public sealed class SkillHitSchedulerTests
    {
        /// <summary>
        ///     BPMが違っても、ヒット間隔が同じ拍数になることを確認します。
        /// </summary>
        /// <param name="bpm"> 曲のBPMです。 </param>
        [TestCase(84d)]
        [TestCase(168d)]
        public void Schedule_IntervalIsProportionalToBeat(double bpm)
        {
            SkillHitScheduler scheduler = new SkillHitScheduler();
            scheduler.SetPlaybackSpeed(MusicConstants.GetPlaybackSpeed(bpm));
            int hitCount = 0;
            scheduler.Schedule(HIT_COUNT, 0f, INTERVAL_SECONDS, appliedHitCount =>
            {
                hitCount = appliedHitCount;
                return true;
            });
            scheduler.Tick(0f);
            float intervalSeconds = (float)(INTERVAL_BEATS * MusicConstants.SECONDS_PER_MINUTE / bpm);

            // 間隔の直前では2発目が出ず、間隔を過ぎると出る。
            scheduler.Tick(intervalSeconds * 0.9f);
            Assert.That(hitCount, Is.EqualTo(1));
            scheduler.Tick(intervalSeconds * 0.2f);
            Assert.That(hitCount, Is.EqualTo(2));
        }

        private const int HIT_COUNT = 5;

        /// <summary> スキル13のマスターデータと同じ、基準BPM60での間隔（秒）。 </summary>
        private const float INTERVAL_SECONDS = 0.06f;

        /// <summary> 基準BPM60では1拍が1秒なので、秒の値がそのまま拍数になる。 </summary>
        private const double INTERVAL_BEATS = 0.06d;
    }
}
