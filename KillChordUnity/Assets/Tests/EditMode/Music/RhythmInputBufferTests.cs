using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using NUnit.Framework;
using System;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     リズム入力の履歴を保持する RhythmInputBuffer を検証します。
    /// </summary>
    public sealed class RhythmInputBufferTests
    {
        /// <summary>
        ///     容量を超えた入力は古いものから捨て、3種類の履歴が同じ順番に並ぶことを確認します。
        /// </summary>
        [Test]
        public void Enqueue_OverCapacity_KeepsLatestInOrder()
        {
            RhythmInputBuffer buffer = new(2);
            buffer.Enqueue(BeatType.One, 1f, BattleActionType.Attack);
            buffer.Enqueue(BeatType.Two, 2f, BattleActionType.Attack);
            buffer.Enqueue(BeatType.Four, 3f, BattleActionType.Attack);

            Assert.That(buffer.Count, Is.EqualTo(2));
            Assert.That(buffer.LastTiming, Is.EqualTo(3f));
            Assert.That(buffer.GetHistoryBeatType().ToArray(), Is.EqualTo(new[] { BeatType.Two, BeatType.Four }));
            Assert.That(buffer.GetHistoryTiming().ToArray(), Is.EqualTo(new[] { 2f, 3f }));
            Assert.That(buffer.GetHistoryActionType().Length, Is.EqualTo(2));
        }

        /// <summary>
        ///     履歴を読んだ後に続けて入力しても、順番が崩れないことを確認します。
        /// </summary>
        [Test]
        public void Enqueue_AfterReadingWrappedHistory_KeepsOrder()
        {
            RhythmInputBuffer buffer = new(3);
            for (int i = 1; i <= 4; i++)
            {
                buffer.Enqueue(BeatType.Four, i, BattleActionType.Attack);
            }
            Assert.That(buffer.GetHistoryTiming().ToArray(), Is.EqualTo(new[] { 2f, 3f, 4f }));

            buffer.Enqueue(BeatType.Four, 5f, BattleActionType.Attack);

            Assert.That(buffer.GetHistoryTiming().ToArray(), Is.EqualTo(new[] { 3f, 4f, 5f }));
        }

        /// <summary>
        ///     消去すると履歴が空になり、最後の入力時刻が0に戻ることを確認します。
        /// </summary>
        [Test]
        public void Clear_RemovesAllRecords()
        {
            RhythmInputBuffer buffer = new(2);
            buffer.Enqueue(BeatType.Four, 3f, BattleActionType.Attack);

            buffer.Clear();

            Assert.That(buffer.Count, Is.Zero);
            Assert.That(buffer.LastTiming, Is.Zero);
            Assert.That(buffer.GetHistoryBeatType().Length, Is.Zero);
        }

        /// <summary>
        ///     0以下の容量を受け付けないことを確認します。
        /// </summary>
        /// <param name="capacity"> 容量です。 </param>
        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_NonPositiveCapacity_Throws(int capacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RhythmInputBuffer(capacity));
        }
    }
}
