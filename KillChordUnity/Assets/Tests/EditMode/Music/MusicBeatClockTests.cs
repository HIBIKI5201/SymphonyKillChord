using KillChord.Runtime.Domain.InGame.Music;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     CRI のビート同期情報から通しの拍数を求める MusicBeatClock を検証します。
    /// </summary>
    public sealed class MusicBeatClockTests
    {
        /// <summary>
        ///     小節・拍・拍の進捗から通しの拍数を求めることを確認します。
        /// </summary>
        [Test]
        public void Update_ComputesTotalBeats()
        {
            MusicBeatClock clock = new();

            Assert.That(clock.Update(2, 3, 0.5f, NUM_BEATS, BPM, FRAME), Is.True);

            Assert.That(clock.HasPosition, Is.True);
            Assert.That(clock.TotalBeats, Is.EqualTo(11.5d).Within(TOLERANCE));
        }

        /// <summary>
        ///     ループで小節数が0に戻っても、通しの拍数が増え続けることを確認します。
        /// </summary>
        [Test]
        public void Update_KeepsCountingAcrossLoop()
        {
            MusicBeatClock clock = new();
            clock.Update(15, 3, 0.9f, NUM_BEATS, BPM, FRAME);

            clock.Update(0, 0, 0.1f, NUM_BEATS, BPM, FRAME);

            Assert.That(clock.TotalBeats, Is.EqualTo(64.1d).Within(TOLERANCE));

            clock.Update(1, 0, 0f, NUM_BEATS, BPM, FRAME);
            Assert.That(clock.TotalBeats, Is.EqualTo(68d).Within(TOLERANCE));
        }

        /// <summary>
        ///     拍の進捗が更新されないフレームは、BPMから先読みして進めることを確認します。
        /// </summary>
        [Test]
        public void Update_ExtrapolatesWhenProgressIsUnchanged()
        {
            MusicBeatClock clock = new();
            clock.Update(0, 1, 0.2f, NUM_BEATS, BPM, FRAME);

            clock.Update(0, 1, 0.2f, NUM_BEATS, BPM, FRAME);

            double expected = 1.2d + FRAME * BPM / 60d;
            Assert.That(clock.TotalBeats, Is.EqualTo(expected).Within(TOLERANCE));
        }

        /// <summary>
        ///     止まっている間は、先読みが短い上限で止まることを確認します。
        /// </summary>
        [Test]
        public void Update_LimitsExtrapolationWhenStopped()
        {
            MusicBeatClock clock = new();
            clock.Update(0, 1, 0.2f, NUM_BEATS, BPM, FRAME);

            for (int i = 0; i < 60; i++)
            {
                clock.Update(0, 1, 0.2f, NUM_BEATS, BPM, FRAME);
            }

            double maxExpected = 1.2d + 0.05d * BPM / 60d;
            Assert.That(clock.TotalBeats, Is.EqualTo(maxExpected).Within(TOLERANCE));
        }

        /// <summary>
        ///     先読みより少し手前の値が届いても、通しの拍数が戻らないことを確認します。
        /// </summary>
        [Test]
        public void Update_DoesNotGoBackwardsSlightly()
        {
            MusicBeatClock clock = new();
            clock.Update(0, 1, 0.2f, NUM_BEATS, BPM, FRAME);
            clock.Update(0, 1, 0.2f, NUM_BEATS, BPM, FRAME);
            double before = clock.TotalBeats;

            clock.Update(0, 1, 0.21f, NUM_BEATS, BPM, FRAME);

            Assert.That(clock.TotalBeats, Is.EqualTo(before).Within(TOLERANCE));
        }

        /// <summary>
        ///     不正な情報（BPMが0など）は受け付けず、位置を変えないことを確認します。
        /// </summary>
        [Test]
        public void Update_RejectsInvalidInfo()
        {
            MusicBeatClock clock = new();

            Assert.That(clock.Update(0, 0, 0f, NUM_BEATS, 0d, FRAME), Is.False);
            Assert.That(clock.Update(0, 0, 0f, 0, BPM, FRAME), Is.False);
            Assert.That(clock.HasPosition, Is.False);
        }

        /// <summary>
        ///     破棄すると、ループの積み上げも含めて最初からになることを確認します。
        /// </summary>
        [Test]
        public void Reset_ClearsPosition()
        {
            MusicBeatClock clock = new();
            clock.Update(15, 3, 0.9f, NUM_BEATS, BPM, FRAME);
            clock.Update(0, 0, 0.1f, NUM_BEATS, BPM, FRAME);

            clock.Reset();
            clock.Update(0, 0, 0.1f, NUM_BEATS, BPM, FRAME);

            Assert.That(clock.TotalBeats, Is.EqualTo(0.1d).Within(TOLERANCE));
        }

        private const int NUM_BEATS = 4;
        private const double BPM = 84d;
        private const double FRAME = 1d / 60d;
        private const double TOLERANCE = 1e-6d;
    }
}
