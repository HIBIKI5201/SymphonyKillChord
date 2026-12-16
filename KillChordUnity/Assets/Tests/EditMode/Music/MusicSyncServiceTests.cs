using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.Persistent.Music;
using NUnit.Framework;
using System.Threading;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     入力履歴・タイムアウト・予約実行を管理する MusicSyncService を検証します。
    /// </summary>
    public sealed class MusicSyncServiceTests
    {
        /// <summary>
        ///     テストごとにBPM120・オフセットなしのサービスを生成します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _service = new MusicSyncService(
                new RhythmDefinition(RhythmTestData.BPM),
                RhythmTestData.CreateJudgmentDefinition());
            _timedOutCount = 0;
            _service.OnRhythmTimedOut += () => _timedOutCount++;
        }

        /// <summary>
        ///     最初の入力の前は1拍・ジャストなしとして扱うことを確認します。
        /// </summary>
        [Test]
        public void GetCurrentBeatType_BeforeFirstInput_IsOneWithoutJust()
        {
            _service.Update(1d);

            Assert.That(_service.GetCurrentBeatType(out bool isJust), Is.EqualTo(BeatType.One));
            Assert.That(isJust, Is.False);
        }

        /// <summary>
        ///     直前の入力からの経過でジャストと拍種を判定することを確認します。
        /// </summary>
        [Test]
        public void GetCurrentBeatType_HalfBarAfterInput_IsJustTwo()
        {
            _service.Update(0d);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, BeatType.One, 0d);
            _service.Update(RhythmTestData.BAR_SECONDS * 0.5d);

            Assert.That(_service.GetCurrentBeatType(out bool isJust), Is.EqualTo(BeatType.Two));
            Assert.That(isJust, Is.True);
        }

        /// <summary>
        ///     1拍のジャストは小節末尾でクランプせず、実際の経過で判定することを確認します。
        /// </summary>
        [Test]
        public void GetCurrentBeatType_AfterOneJustWindow_IsNotJust()
        {
            _service.Update(0d);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, BeatType.One, 0d);
            _service.Update(RhythmTestData.BAR_SECONDS * 1.5d);

            Assert.That(_service.GetCurrentBeatType(out bool isJust), Is.EqualTo(BeatType.One));
            Assert.That(isJust, Is.False);
        }

        /// <summary>
        ///     拍から遅れて押した入力の基準が曲の拍へクオンタイズされ、次のジャストがずれないことを確認します。
        /// </summary>
        [Test]
        public void RegisterBattleActionHistory_LateInput_QuantizesGaugeStart()
        {
            // 1小節目の頭（2秒）より0.04秒遅れて押す。
            _service.Update(RhythmTestData.BAR_SECONDS + 0.04d);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, BeatType.One, RhythmTestData.BAR_SECONDS + 0.04d);

            Assert.That(_service.GetBeatTypeTiming()[0], Is.EqualTo((float)RhythmTestData.BAR_SECONDS).Within(TOLERANCE));

            // ゲージの基準は、揃えた2秒と押した2.04秒の中間になる。
            _service.Update(RhythmTestData.BAR_SECONDS * 1.5d);
            Assert.That(_service.GetBarProgress(), Is.EqualTo(0.49f).Within(TOLERANCE));
            Assert.That(_service.GetCurrentBeatType(out bool isJust), Is.EqualTo(BeatType.Two));
            Assert.That(isJust, Is.True);
        }

        /// <summary>
        ///     拍より早く押した入力は先の拍へクオンタイズされ、基準に届くまで進捗が0のままになることを確認します。
        /// </summary>
        [Test]
        public void RegisterBattleActionHistory_EarlyInput_QuantizesToNextGrid()
        {
            // 2秒の小節頭より0.05秒早く押す。
            _service.Update(RhythmTestData.BAR_SECONDS - 0.05d);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, BeatType.One, RhythmTestData.BAR_SECONDS - 0.05d);

            Assert.That(_service.GetBeatTypeTiming()[0], Is.EqualTo((float)RhythmTestData.BAR_SECONDS).Within(TOLERANCE));
            Assert.That(_service.GetBarProgressUnclamped(), Is.EqualTo(0f));
        }

        /// <summary>
        ///     入力から2小節経つと履歴を破棄してタイムアウトを1回通知することを確認します。
        /// </summary>
        [Test]
        public void Update_TwoBarsAfterInput_TimesOut()
        {
            _service.Update(0d);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, BeatType.One, 0d);

            _service.Update(RhythmTestData.BAR_SECONDS * 2d - 0.01d);
            Assert.That(_service.GetHistoryLength(), Is.EqualTo(1));
            Assert.That(_timedOutCount, Is.EqualTo(0));

            _service.Update(RhythmTestData.BAR_SECONDS * 2d);
            Assert.That(_service.GetHistoryLength(), Is.EqualTo(0));
            Assert.That(_timedOutCount, Is.EqualTo(1));

            // 履歴が空のまま周回しても、再び通知はしない。
            _service.Update(RhythmTestData.BAR_SECONDS * 4d);
            Assert.That(_timedOutCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     被弾などによる強制タイムアウトで履歴を破棄し通知すること、入力が無ければ何もしないことを確認します。
        /// </summary>
        [Test]
        public void ForceRhythmTimeout_ClearsHistoryOnlyAfterInput()
        {
            _service.ForceRhythmTimeout();
            Assert.That(_timedOutCount, Is.EqualTo(0));

            _service.Update(0d);
            _service.RegisterBattleActionHistory(BattleActionType.Dodge, BeatType.Two, 0d);
            _service.ForceRhythmTimeout();

            Assert.That(_service.GetHistoryLength(), Is.EqualTo(0));
            Assert.That(_timedOutCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     ジャスト回避で猶予を戻すと、入力履歴を残したままタイムアウトが先へ延びることを確認します。
        /// </summary>
        [Test]
        public void ExtendRhythmTimeout_KeepsHistoryAndDelaysTimeout()
        {
            _service.Update(0d);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, BeatType.Four, 0d);
            _service.Update(RhythmTestData.BAR_SECONDS * 1.5d);

            _service.ExtendRhythmTimeout();
            _service.Update(RhythmTestData.BAR_SECONDS * 2.5d);

            Assert.That(_timedOutCount, Is.EqualTo(0));
            Assert.That(_service.GetHistoryLength(), Is.EqualTo(1));
            Assert.That(_service.GetBarProgressUnclamped(), Is.EqualTo(1.5f).Within(TOLERANCE));
        }

        /// <summary>
        ///     入力が無いときは、猶予を戻しても何も変えないことを確認します。
        /// </summary>
        [Test]
        public void ExtendRhythmTimeout_WithoutHistory_DoesNothing()
        {
            _service.Update(RhythmTestData.BAR_SECONDS * 1.5d);

            _service.ExtendRhythmTimeout();

            Assert.That(_service.GetHistoryLength(), Is.EqualTo(0));
            Assert.That(_timedOutCount, Is.EqualTo(0));
        }

        /// <summary>
        ///     再生位置が巻き戻ったら、通知せずに履歴を破棄することを確認します。
        /// </summary>
        [Test]
        public void Update_Rewind_ResetsWithoutNotification()
        {
            _service.Update(3d);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, BeatType.One, 3d);
            _service.Update(1d);

            Assert.That(_service.GetHistoryLength(), Is.EqualTo(0));
            Assert.That(_timedOutCount, Is.EqualTo(0));
        }

        /// <summary>
        ///     予約したアクションが実行時刻になってから1回だけ実行されることを確認します。
        /// </summary>
        [Test]
        public void RegisterAction_RunsAtExecutionTime()
        {
            int runCount = 0;
            _service.Update(0d);

            // 次の小節の1拍目 = 2秒。
            double executeTime = _service.RegisterAction(
                0d,
                new ExecuteRequestTiming(1, new Beat(4d, 1d)),
                () => runCount++,
                CancellationToken.None);
            Assert.That(executeTime, Is.EqualTo(RhythmTestData.BAR_SECONDS).Within(TOLERANCE));

            _service.Update(1.99d);
            Assert.That(runCount, Is.EqualTo(0));

            _service.Update(2d);
            _service.Update(2.5d);
            Assert.That(runCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     キャンセルされた予約は実行しないことを確認します。
        /// </summary>
        [Test]
        public void RegisterAction_Cancelled_IsSkipped()
        {
            int runCount = 0;
            using CancellationTokenSource cancellation = new();
            _service.Update(0d);
            _service.RegisterAction(
                0d,
                new ExecuteRequestTiming(1, new Beat(4d, 1d)),
                () => runCount++,
                cancellation.Token);

            cancellation.Cancel();
            _service.Update(3d);

            Assert.That(runCount, Is.EqualTo(0));
        }

        /// <summary>
        ///     いつも同じだけ早く押していれば、ジャスト範囲の半分より大きく早くても、次からジャストになり続けることを確認します。
        /// </summary>
        [Test]
        public void RegisterBattleActionHistory_ConstantEarlyInput_KeepsJust()
        {
            // ジャスト範囲の半分（0.1秒）を超えて、毎回0.12秒早く押す。
            const double EARLY_SECONDS = 0.12d;
            Press(RhythmTestData.BAR_SECONDS - EARLY_SECONDS, out _);
            for (int i = 1; i <= 16; i++)
            {
                BeatType beatType = Press(RhythmTestData.BAR_SECONDS + i * BEAT_SECONDS - EARLY_SECONDS, out bool isJust);
                Assert.That(beatType, Is.EqualTo(BeatType.Four));
                Assert.That(isJust, Is.True);
            }

            // 揃えた位置は拍の真上のままで、ずれは積み重ならない。
            System.ReadOnlySpan<float> timings = _service.GetBeatTypeTiming();
            Assert.That(
                timings[timings.Length - 1],
                Is.EqualTo((float)(RhythmTestData.BAR_SECONDS + 16 * BEAT_SECONDS)).Within(1e-4f));
        }

        /// <summary>
        ///     大きく外した入力の次に拍の真上で押すと、ジャストに戻ることを確認します。
        /// </summary>
        [Test]
        public void RegisterBattleActionHistory_AfterLargeMiss_OnBeatIsJust()
        {
            Press(RhythmTestData.BAR_SECONDS, out _);
            Press(RhythmTestData.BAR_SECONDS + BEAT_SECONDS + 0.07d, out _);
            Press(RhythmTestData.BAR_SECONDS + 2d * BEAT_SECONDS, out bool isJust);

            Assert.That(isJust, Is.True);
        }

        /// <summary>
        ///     直前の位置が6分割の上にあるとき、4拍子のジャストが近くの8分割へ吸われず、
        ///     直前の位置からちょうど1拍の位置へ揃うことを確認します。
        /// </summary>
        [Test]
        public void RegisterBattleActionHistory_JustFromSixthGrid_SnapsToJustPosition()
        {
            double sixth = RhythmTestData.BAR_SECONDS * (1d + 1d / 6d);
            Press(sixth, out _);
            Press(sixth + BEAT_SECONDS + 0.01d, out bool isJust);

            Assert.That(isJust, Is.True);
            Assert.That(_service.GetBeatTypeTiming()[1], Is.EqualTo((float)(sixth + BEAT_SECONDS)).Within(1e-5f));
        }

        /// <summary>
        ///     タイムアウトの後は直前の位置を使わず、曲の分割へ揃え直すことを確認します。
        /// </summary>
        [Test]
        public void RegisterBattleActionHistory_AfterTimeout_SnapsToGrid()
        {
            Press(0d, out _);
            _service.Update(1.03d);
            _service.ForceRhythmTimeout();
            Press(1.03d + BEAT_SECONDS, out bool isJust);

            Assert.That(isJust, Is.True);
            Assert.That(_service.GetBeatTypeTiming()[0], Is.EqualTo(1.5f).Within(1e-5f));
        }

        /// <summary>
        ///     フレームの更新より後に押した入力を、押した時刻で判定することを確認します。
        /// </summary>
        [Test]
        public void GetBeatTypeAt_UsesInputTimeInsteadOfFrameTime()
        {
            Press(RhythmTestData.BAR_SECONDS, out _);
            double justStart = RhythmTestData.BAR_SECONDS + 0.2d * RhythmTestData.BAR_SECONDS;
            _service.Update(justStart - 0.01d);

            _service.GetCurrentBeatType(out bool isJustAtFrame);
            _service.GetBeatTypeAt(justStart + 0.001d, out bool isJustAtInput);

            Assert.That(isJustAtFrame, Is.False);
            Assert.That(isJustAtInput, Is.True);
        }

        /// <summary>
        ///     再生時間を進め、その時刻に攻撃を入力します。
        /// </summary>
        /// <param name="playTime"> 押した時点の再生時間（秒）です。 </param>
        /// <param name="isJust"> ジャスト範囲内だった場合はtrueです。 </param>
        /// <returns> 判定した拍種です。 </returns>
        private BeatType Press(double playTime, out bool isJust)
        {
            _service.Update(playTime);
            BeatType beatType = _service.GetBeatTypeAt(playTime, out isJust);
            _service.RegisterBattleActionHistory(BattleActionType.Attack, beatType, playTime);
            return beatType;
        }

        private const double TOLERANCE = 1e-6d;
        private const double BEAT_SECONDS = RhythmTestData.BAR_SECONDS / 4d;

        private MusicSyncService _service;
        private int _timedOutCount;
    }
}
