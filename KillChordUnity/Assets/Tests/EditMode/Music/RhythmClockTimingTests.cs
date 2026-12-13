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

        /// <summary>
        ///     拍の位置から、曲の先頭から数えた小節の番号を求められることを確認します。
        /// </summary>
        [TestCase(0d, 0L)]
        [TestCase(3.99d, 0L)]
        [TestCase(4d, 1L)]
        [TestCase(13d, 3L)]
        public void GetBarIndex_ReturnsBarNumber(double accurateBeat, long expected)
        {
            Assert.That(RhythmClockTiming.GetBarIndex(accurateBeat, 4d), Is.EqualTo(expected));
        }

        /// <summary>
        ///     拍の頭で端に来て、1拍ごとに向きが変わることを確認します（4拍子）。
        /// </summary>
        [TestCase(0L, 0f, 0f, false)]
        [TestCase(0L, 0.125f, 0.5f, false)]
        [TestCase(0L, 0.25f, 1f, true)]
        [TestCase(0L, 0.375f, 0.5f, true)]
        [TestCase(0L, 0.5f, 0f, false)]
        [TestCase(1L, 0f, 0f, false)]
        public void GetSwingProgress_HalfSwingPerBeat(long barIndex, float barPhase, float expected, bool expectedReturning)
        {
            float progress = RhythmClockTiming.GetSwingProgress(barIndex, barPhase, 4, out bool isReturning);
            Assert.That(progress, Is.EqualTo(expected).Within(1e-5f));
            Assert.That(isReturning, Is.EqualTo(expectedReturning));
        }

        /// <summary>
        ///     半往復の回数が奇数の拍子でも、小節をまたいで振り子が途切れないことを確認します（3拍子）。
        /// </summary>
        [Test]
        public void GetSwingProgress_OddMeter_ContinuesAcrossBars()
        {
            float endOfBar = RhythmClockTiming.GetSwingProgress(0L, 0.999f, 3, out bool endReturning);
            float startOfNextBar = RhythmClockTiming.GetSwingProgress(1L, 0f, 3, out bool nextReturning);
            Assert.That(endOfBar, Is.EqualTo(1f).Within(0.01f));
            Assert.That(endReturning, Is.False);
            Assert.That(startOfNextBar, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(nextReturning, Is.True);
        }

        /// <summary>
        ///     半往復の回数が0以下の場合は左端に止めることを確認します。
        /// </summary>
        [Test]
        public void GetSwingProgress_InvalidSwings_ReturnsLeftEnd()
        {
            Assert.That(RhythmClockTiming.GetSwingProgress(2L, 0.3f, 0, out bool isReturning), Is.EqualTo(0f));
            Assert.That(isReturning, Is.False);
        }
    }
}
