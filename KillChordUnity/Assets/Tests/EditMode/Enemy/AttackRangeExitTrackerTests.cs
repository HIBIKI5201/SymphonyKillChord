using KillChord.Runtime.Adaptor.InGame.Enemy;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Enemy
{
    /// <summary>
    ///     攻撃範囲を出た時刻の記録を検証します。
    /// </summary>
    public sealed class AttackRangeExitTrackerTests
    {
        /// <summary>
        ///     一度も範囲に入っていない攻撃には、出た時刻がないことを検証します。
        /// </summary>
        [Test]
        public void GetExitTime_範囲に入っていなければnull()
        {
            AttackRangeExitTracker tracker = new();
            tracker.Record(false, 1f);

            Assert.That(tracker.GetExitTime(2f), Is.Null);
        }

        /// <summary>
        ///     外に居続けても、最初に出た時刻を保つことを検証します。
        /// </summary>
        [Test]
        public void GetExitTime_最初に出た時刻を返す()
        {
            AttackRangeExitTracker tracker = new();
            tracker.Record(true, 1f);
            tracker.Record(false, 1.1f);
            tracker.Record(false, 1.2f);

            Assert.That(tracker.GetExitTime(1.3f), Is.EqualTo(1.1f));
        }

        /// <summary>
        ///     記録の直後に外れた場合は、今出たものとして扱うことを検証します。
        /// </summary>
        [Test]
        public void GetExitTime_最後の記録が範囲内なら今の時刻を返す()
        {
            AttackRangeExitTracker tracker = new();
            tracker.Record(true, 1f);

            Assert.That(tracker.GetExitTime(1.02f), Is.EqualTo(1.02f));
        }

        /// <summary>
        ///     範囲へ戻ってから出た場合は、新しい時刻になることを検証します。
        /// </summary>
        [Test]
        public void GetExitTime_範囲へ戻ったら測り直す()
        {
            AttackRangeExitTracker tracker = new();
            tracker.Record(true, 1f);
            tracker.Record(false, 1.1f);
            tracker.Record(true, 1.5f);
            tracker.Record(false, 1.6f);

            Assert.That(tracker.GetExitTime(1.7f), Is.EqualTo(1.6f));
        }

        /// <summary>
        ///     前の攻撃の記録を次の攻撃へ持ち越さないことを検証します。
        /// </summary>
        [Test]
        public void Reset_記録を消す()
        {
            AttackRangeExitTracker tracker = new();
            tracker.Record(true, 1f);
            tracker.Record(false, 1.1f);
            tracker.Reset();

            Assert.That(tracker.GetExitTime(1.2f), Is.Null);
        }
    }
}
