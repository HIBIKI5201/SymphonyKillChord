using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     時計型のリズムUIを出している間の、攻撃のジャスト判定を検証します。
    ///     BPM60（1拍1秒・1小節4秒）で、ジャスト範囲の幅はどの拍子も0.03125小節にします。
    /// </summary>
    public sealed class RhythmClockAttackJudgmentTests
    {
        /// <summary>
        ///     時計を出している間に目印のジャスト範囲で攻撃すると、拍子の行動とJust攻撃が数えられることを確認します。
        /// </summary>
        [Test]
        public void Classifier_OnMark_AddsBeatKindsAndJustAttack()
        {
            RhythmClockState clockState = CreateClockState(ON_FOUR_MARK_PLAY_TIME, true);
            var classifier = new RhythmClockAttackActionClassifier(clockState, new IntervalAttackActionClassifier());
            var actions = new List<MissionActionKind>();

            classifier.Classify(BeatType.Eight, false, actions);

            Assert.That(actions, Is.EquivalentTo(new[]
            {
                MissionAttackActionKinds.FromBeatType(BeatType.Four),
                MissionAttackActionKinds.FromBeatType(BeatType.Eight),
                MissionActionKind.JustAttack,
            }));
        }

        /// <summary>
        ///     時計を出している間に目印の間で攻撃すると、行動が数えられないことを確認します。
        /// </summary>
        [Test]
        public void Classifier_OffMark_AddsNothing()
        {
            RhythmClockState clockState = CreateClockState(OFF_MARK_PLAY_TIME, true);
            var classifier = new RhythmClockAttackActionClassifier(clockState, new IntervalAttackActionClassifier());
            var actions = new List<MissionActionKind>();

            classifier.Classify(BeatType.Eight, true, actions);

            Assert.That(actions, Is.Empty);
        }

        /// <summary>
        ///     時計を出している間は、元の判定がジャストでなくても、目印のジャスト範囲ならジャストを通知することを確認します。
        /// </summary>
        [Test]
        public void Signal_ClockModeOnMark_NotifiesJust()
        {
            RhythmClockState clockState = CreateClockState(ON_FOUR_MARK_PLAY_TIME, true);

            bool? notified = PushAndCapture(clockState, false);

            Assert.That(notified, Is.True);
        }

        /// <summary>
        ///     時計を出している間は、元の判定がジャストでも、目印の間ならジャストを通知しないことを確認します。
        /// </summary>
        [Test]
        public void Signal_ClockModeOffMark_NotifiesNotJust()
        {
            RhythmClockState clockState = CreateClockState(OFF_MARK_PLAY_TIME, true);

            bool? notified = PushAndCapture(clockState, true);

            Assert.That(notified, Is.False);
        }

        /// <summary>
        ///     時計を出していない間は、元の判定をそのまま通知することを確認します。
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void Signal_NotClockMode_PassesOriginalJudgment(bool isJustHit)
        {
            RhythmClockState clockState = CreateClockState(OFF_MARK_PLAY_TIME, false);

            bool? notified = PushAndCapture(clockState, isJustHit);

            Assert.That(notified, Is.EqualTo(isJustHit));
        }

        /// <summary>
        ///     購読を解除した後は、元のSignalの通知を受け取らないことを確認します。
        /// </summary>
        [Test]
        public void Signal_AfterDispose_DoesNotNotify()
        {
            RhythmClockState clockState = CreateClockState(ON_FOUR_MARK_PLAY_TIME, true);
            var inner = new FakePlayerAttackSignal();
            var signal = new RhythmClockAttackSignal(inner, clockState);
            bool called = false;
            signal.OnAttackExecuted += (_, _) => called = true;

            signal.Dispose();
            inner.Push(new PlayerAttackDto((int)BeatType.Four, true));

            Assert.That(called, Is.False);
        }

        /// <summary> 小節の4分の1（4拍子と8拍子の目印）に当たる再生時間です。 </summary>
        private const double ON_FOUR_MARK_PLAY_TIME = 1d;

        /// <summary> 8拍子の目印どうしの真ん中に当たる再生時間です。 </summary>
        private const double OFF_MARK_PLAY_TIME = 0.25d;

        private const double BPM = 60d;

        /// <summary>
        ///     指定の再生時間と時計の表示状態で、時計型のUIの状態を生成します。
        /// </summary>
        /// <param name="playTime"> 曲の再生時間（秒）です。 </param>
        /// <param name="isClockMode"> 時計型のUIを出す場合はtrue。 </param>
        /// <returns> 時計型のUIの状態です。 </returns>
        private static RhythmClockState CreateClockState(double playTime, bool isClockMode)
        {
            var musicSyncState = new MusicSyncState();
            musicSyncState.SetBpm(BPM);
            musicSyncState.UpdatePlayTime(playTime);

            var definition = new RhythmJudgmentDefinition(new[]
            {
                new RhythmJudgmentRange(BeatType.Eight, 0f, 0.1875f, 0.109375f, 0.140625f),
                new RhythmJudgmentRange(BeatType.Four, 0.1875f, 0.375f, 0.234375f, 0.265625f),
                new RhythmJudgmentRange(BeatType.Two, 0.375f, 0.75f, 0.484375f, 0.515625f),
                new RhythmJudgmentRange(BeatType.One, 0.75f, 1f, 0.984375f, 1.015625f),
            });

            var clockState = new RhythmClockState(musicSyncState, definition);
            clockState.SetClockMode(isClockMode);
            return clockState;
        }

        /// <summary>
        ///     元のSignalへ攻撃を通知し、時計の判定を通した後のジャスト成否を受け取ります。
        /// </summary>
        /// <param name="clockState"> 時計型のUIの状態です。 </param>
        /// <param name="isJustHit"> 元のSignalのジャスト成否です。 </param>
        /// <returns> 通知されたジャスト成否です。通知が無い場合はnullです。 </returns>
        private static bool? PushAndCapture(RhythmClockState clockState, bool isJustHit)
        {
            var inner = new FakePlayerAttackSignal();
            using var signal = new RhythmClockAttackSignal(inner, clockState);
            bool? notified = null;
            signal.OnAttackExecuted += (_, isJust) => notified = isJust;

            signal.Push(new PlayerAttackDto((int)BeatType.Four, isJustHit));

            return notified;
        }

        /// <summary>
        ///     受け取った攻撃をそのまま通知するテスト用のSignalです。
        /// </summary>
        private sealed class FakePlayerAttackSignal : IPlayerAttackSignal
        {
            /// <inheritdoc />
            public event Action<int, bool> OnAttackExecuted;

            /// <inheritdoc />
            public void Push(in PlayerAttackDto dto)
            {
                OnAttackExecuted?.Invoke(dto.BeatCount, dto.IsJustHit);
            }
        }
    }
}
