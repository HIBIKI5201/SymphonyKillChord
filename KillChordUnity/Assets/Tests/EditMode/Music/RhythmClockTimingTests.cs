using KillChord.Runtime.Domain.InGame.Music;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     時計型のリズムUIで使う、小節の位置と目印の判定を検証します。
    /// </summary>
    public sealed class RhythmClockTimingTests
    {
        /// <summary>
        ///     拍の位置から、小節の中の位置を求められることを確認します。
        /// </summary>
        [TestCase(0d, 0f)]
        [TestCase(1d, 0.25f)]
        [TestCase(6d, 0.5f)]
        [TestCase(7.5d, 0.875f)]
        public void GetBarPhase_ReturnsPositionInBar(double accurateBeat, float expected)
        {
            Assert.That(RhythmClockTiming.GetBarPhase(accurateBeat, 4d), Is.EqualTo(expected).Within(1e-5f));
        }

        /// <summary>
        ///     1小節の拍数が0以下の場合は、小節の頭として扱うことを確認します。
        /// </summary>
        [Test]
        public void GetBarPhase_InvalidBeatsPerBar_ReturnsZero()
        {
            Assert.That(RhythmClockTiming.GetBarPhase(3d, 0d), Is.EqualTo(0f));
        }

        /// <summary>
        ///     4つの目印の少し後は判定範囲に入り、目印の間は外れることを確認します。
        /// </summary>
        [TestCase(0.26f, true)]
        [TestCase(0.749f, true)]
        [TestCase(0.999f, true)]
        [TestCase(0.01f, true)]
        [TestCase(0.125f, false)]
        [TestCase(0.29f, false)]
        [TestCase(0.24f, false)]
        public void IsInMarkWindow_FourMarks(float barPhase, bool expected)
        {
            bool actual = RhythmClockTiming.IsInMarkWindow(barPhase, 4, -0.003125f, 0.028125f);

            Assert.That(actual, Is.EqualTo(expected));
        }

        /// <summary>
        ///     目印の数が0以下の場合は判定範囲に入らないことを確認します。
        /// </summary>
        [Test]
        public void IsInMarkWindow_NoMarks_ReturnsFalse()
        {
            Assert.That(RhythmClockTiming.IsInMarkWindow(0f, 0, -0.1f, 0.1f), Is.False);
        }
    }
}
