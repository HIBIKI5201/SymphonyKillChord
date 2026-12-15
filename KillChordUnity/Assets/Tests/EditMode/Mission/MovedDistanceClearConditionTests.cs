using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using NUnit.Framework;
using System;

namespace KillChord.Tests.EditMode.Mission
{
    /// <summary>
    ///     一定の距離を移動するとクリアになる MovedDistanceClearCondition を検証します。
    /// </summary>
    public sealed class MovedDistanceClearConditionTests
    {
        /// <summary>
        ///     必要な距離に届く前は満たさず、届いたときに満たすことを確認します。
        /// </summary>
        [Test]
        public void IsSatisfied_BecomesTrueWhenDistanceReachesRequired()
        {
            MissionProgress progress = new();
            MovedDistanceClearCondition condition = new(REQUIRED_DISTANCE);
            condition.BeginStep(progress);

            progress.RecordMovedDistance(REQUIRED_DISTANCE - SHORT_DISTANCE);
            Assert.That(condition.IsSatisfied(progress), Is.False);

            progress.RecordMovedDistance(SHORT_DISTANCE);
            Assert.That(condition.IsSatisfied(progress), Is.True);
        }

        /// <summary>
        ///     ステップを始める前に移動した距離は数えないことを確認します。
        /// </summary>
        [Test]
        public void IsSatisfied_IgnoresDistanceBeforeStepBegins()
        {
            MissionProgress progress = new();
            progress.RecordMovedDistance(REQUIRED_DISTANCE * 2f);
            MovedDistanceClearCondition condition = new(REQUIRED_DISTANCE);

            condition.BeginStep(progress);

            Assert.That(condition.IsSatisfied(progress), Is.False);
        }

        /// <summary>
        ///     表示用の距離が、ステップ開始からの距離で、必要な距離を超えないことを確認します。
        /// </summary>
        [Test]
        public void GetCurrentDistance_IsRelativeToStepAndClamped()
        {
            MissionProgress progress = new();
            progress.RecordMovedDistance(REQUIRED_DISTANCE);
            MovedDistanceClearCondition condition = new(REQUIRED_DISTANCE);
            condition.BeginStep(progress);
            Assert.That(condition.GetCurrentDistance(progress), Is.Zero);

            progress.RecordMovedDistance(SHORT_DISTANCE);
            Assert.That(condition.GetCurrentDistance(progress), Is.EqualTo(SHORT_DISTANCE).Within(0.001f));

            progress.RecordMovedDistance(REQUIRED_DISTANCE * 2f);
            Assert.That(condition.GetCurrentDistance(progress), Is.EqualTo(REQUIRED_DISTANCE));
        }

        /// <summary>
        ///     必要な距離が0以下の場合は生成できないことを確認します。
        /// </summary>
        [Test]
        public void Constructor_RejectsNonPositiveDistance()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MovedDistanceClearCondition(0f));
        }

        /// <summary>
        ///     負の距離は記録できないことを確認します。
        /// </summary>
        [Test]
        public void RecordMovedDistance_RejectsNegativeDistance()
        {
            MissionProgress progress = new();

            Assert.Throws<ArgumentOutOfRangeException>(() => progress.RecordMovedDistance(-SHORT_DISTANCE));
        }

        /// <summary>
        ///     ステップを始めてから移動した距離を、必要な距離までの範囲で返すことを確認します。
        /// </summary>
        [Test]
        public void GetStepDistance_CountsFromStepBeginAndClampsToRequired()
        {
            MissionProgress progress = new();
            progress.RecordMovedDistance(REQUIRED_DISTANCE);
            MovedDistanceClearCondition condition = new(REQUIRED_DISTANCE);
            condition.BeginStep(progress);

            Assert.That(condition.GetStepDistance(progress), Is.EqualTo(0f));

            progress.RecordMovedDistance(SHORT_DISTANCE);
            Assert.That(condition.GetStepDistance(progress), Is.EqualTo(SHORT_DISTANCE).Within(1e-5f));

            progress.RecordMovedDistance(REQUIRED_DISTANCE * 2f);
            Assert.That(condition.GetStepDistance(progress), Is.EqualTo(REQUIRED_DISTANCE));
        }

        private const float REQUIRED_DISTANCE = 5f;
        private const float SHORT_DISTANCE = 0.5f;
    }
}
