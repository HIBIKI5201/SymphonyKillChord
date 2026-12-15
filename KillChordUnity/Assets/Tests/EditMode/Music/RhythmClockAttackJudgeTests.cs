using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using NUnit.Framework;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     メトロノーム型のリズムUIを出している間の、攻撃の判定とジャスト範囲を検証します。
    /// </summary>
    public sealed class RhythmClockAttackJudgeTests
    {
        /// <summary>
        ///     振り子が端にあるとき、間隔の判定に関係なく課題の拍子のジャストになることを確認します。
        /// </summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        [TestCase(8)]
        public void Judge_OnMark_ReturnsTargetBeatAsJust(int targetBeatCount)
        {
            RhythmClockAttackJudge judge = new(CreateClockState(0d, true), () => targetBeatCount);

            BeatType beatType = judge.Judge(BeatType.Three, false, out bool isJustHit);

            Assert.That((int)beatType, Is.EqualTo(targetBeatCount));
            Assert.That(isJustHit, Is.True);
        }

        /// <summary>
        ///     振り子が端から離れているとき、間隔ではジャストでも外れになることを確認します。
        /// </summary>
        [Test]
        public void Judge_OffMark_IsNotJust()
        {
            // 4拍子の振り子がちょうど真ん中にある位置。
            RhythmClockAttackJudge judge = new(CreateClockState(0.5d, true), () => 4);

            BeatType beatType = judge.Judge(BeatType.Four, true, out bool isJustHit);

            Assert.That(beatType, Is.EqualTo(BeatType.Four));
            Assert.That(isJustHit, Is.False);
        }

        /// <summary>
        ///     リズムUIを出していない間と課題がない間は、間隔の判定を変えないことを確認します。
        /// </summary>
        [TestCase(false, 4)]
        [TestCase(true, null)]
        public void Judge_WithoutClockOrTarget_KeepsIntervalResult(bool isClockMode, int? targetBeatCount)
        {
            RhythmClockAttackJudge judge = new(CreateClockState(0.5d, isClockMode), () => targetBeatCount);

            BeatType beatType = judge.Judge(BeatType.Two, true, out bool isJustHit);

            Assert.That(beatType, Is.EqualTo(BeatType.Two));
            Assert.That(isJustHit, Is.True);
        }

        /// <summary>
        ///     どの拍子でも、ジャスト範囲が振り子の弧の上で同じ広さになることを確認します。
        /// </summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        [TestCase(8)]
        public void TryGetWindow_HasSameWidthOnSwing(int beatCount)
        {
            RhythmClockState clockState = CreateClockState(0d, true);

            Assert.That(clockState.TryGetWindow(beatCount, out float start, out float end), Is.True);
            Assert.That(end * beatCount, Is.EqualTo(JUST_HALF_WIDTH * 8f).Within(1e-5f));
            Assert.That(start, Is.EqualTo(-end));
        }

        /// <summary>
        ///     ジャストの攻撃は拍子とJust攻撃の行動になり、外した攻撃は数えないことを確認します。
        /// </summary>
        [Test]
        public void Classify_InClockMode_CountsOnlyJustHit()
        {
            RhythmClockAttackActionClassifier classifier = new(
                CreateClockState(0d, true), new IntervalAttackActionClassifier());
            List<MissionActionKind> actions = new();

            classifier.Classify(BeatType.Four, false, actions);
            Assert.That(actions, Is.Empty);

            classifier.Classify(BeatType.Four, true, actions);
            Assert.That(actions, Is.EqualTo(new[]
            {
                MissionActionKind.AttackFourBeat, MissionActionKind.JustAttack,
            }));
        }

        private const float JUST_HALF_WIDTH = 0.015625f;
        private const double BPM = 120d;
        private const double BEAT_SECONDS = 0.5d;

        /// <summary>
        ///     指定した拍の位置で止まっている、リズムUIの状態を作ります。
        /// </summary>
        /// <param name="beat"> 曲の先頭から数えた拍の位置です。 </param>
        /// <param name="isClockMode"> リズムUIを出している場合はtrueです。 </param>
        /// <returns> 作成した状態です。 </returns>
        private static RhythmClockState CreateClockState(double beat, bool isClockMode)
        {
            MusicSyncState musicSyncState = new();
            musicSyncState.SetBpm(BPM);
            musicSyncState.UpdatePlayTime(beat * BEAT_SECONDS);

            List<RhythmJudgmentRange> ranges = new();
            foreach (BeatType beatType in new[] { BeatType.Eight, BeatType.Four, BeatType.Two, BeatType.One })
            {
                float center = 1f / (int)beatType;
                float start = center - JUST_HALF_WIDTH;
                ranges.Add(new RhythmJudgmentRange(
                    beatType, start, System.Math.Min(1f, center + JUST_HALF_WIDTH), start, center + JUST_HALF_WIDTH));
            }

            RhythmClockState clockState = new(musicSyncState, new RhythmJudgmentDefinition(ranges));
            clockState.SetClockMode(isClockMode);
            return clockState;
        }
    }
}
