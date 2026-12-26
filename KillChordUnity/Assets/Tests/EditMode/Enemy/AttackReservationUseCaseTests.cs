using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Tests.EditMode.Music;
using NUnit.Framework;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.Enemy
{
    /// <summary>
    ///     敵の攻撃予約が、曲の時刻どおりに予兆と攻撃を通知することを検証します。
    /// </summary>
    public sealed class AttackReservationUseCaseTests
    {
        /// <summary>
        ///     テストごとにBPM120の曲と予約を生成し、通知の順番を記録します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _music = new MusicPlaybackSimulator();
            _useCase = new AttackReservationUseCase(_music);
            _notifications = new List<string>();
            _useCase.On2BeatBefore += () => _notifications.Add(TWO_BEAT_BEFORE);
            _useCase.On1BeatBefore += () => _notifications.Add(ONE_BEAT_BEFORE);
            _useCase.OnReservedTimingReached += () => _notifications.Add(REACHED);
        }

        /// <summary>
        ///     予約を破棄します。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _useCase.Dispose();
        }

        /// <summary>
        ///     2拍前・1拍前・攻撃の順に、それぞれの時刻で1回ずつ通知することを確認します。
        /// </summary>
        [Test]
        public void Reserve_NotifiesWarningsThenAttackAtEachBeat()
        {
            _useCase.Reserve(new MusicSyncSpec(1, 4d, 3d));

            // 次の小節の3拍目は3.0秒、1拍は0.5秒である。
            Assert.That(_useCase.AttackExecutionTime, Is.EqualTo(3d).Within(TOLERANCE));
            _music.PlayTo(1.99d);
            Assert.That(_notifications, Is.Empty);
            Assert.That(_useCase.HasWarningStarted, Is.False);

            _music.PlayTo(2d);
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE }));
            Assert.That(_useCase.HasWarningStarted, Is.True);

            _music.PlayTo(2.49d);
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE }));

            _music.PlayTo(2.5d);
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE, ONE_BEAT_BEFORE }));
            Assert.That(_useCase.HasReservation, Is.True);

            _music.PlayTo(2.99d);
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE, ONE_BEAT_BEFORE }));

            _music.PlayTo(3d);
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE, ONE_BEAT_BEFORE, REACHED }));
            Assert.That(_useCase.HasReservation, Is.False);
            Assert.That(_useCase.HasWarningStarted, Is.False);
        }

        /// <summary>
        ///     処理落ちで3つの時刻をまとめて越えても、早い時刻の順に通知することを確認します。
        /// </summary>
        [Test]
        public void Reserve_LongFrame_KeepsNotificationOrder()
        {
            _useCase.Reserve(new MusicSyncSpec(1, 4d, 3d));

            _music.PlayTo(5d);

            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE, ONE_BEAT_BEFORE, REACHED }));
        }

        /// <summary>
        ///     小節の1拍目への攻撃は、予兆を前の小節で通知することを確認します。
        /// </summary>
        [Test]
        public void Reserve_FirstBeat_WarnsInPreviousBar()
        {
            _useCase.Reserve(new MusicSyncSpec(1, 4d, 1d));

            _music.PlayTo(1d);
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE }));

            _music.PlayTo(1.5d);
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE, ONE_BEAT_BEFORE }));
        }

        /// <summary>
        ///     予兆の途中で取り消すと、残りの予兆と攻撃を通知しないことを確認します。
        /// </summary>
        [Test]
        public void Cancel_AfterWarning_StopsRemainingNotifications()
        {
            _useCase.Reserve(new MusicSyncSpec(1, 4d, 3d));
            _music.PlayTo(2d);

            _useCase.Cancel();
            _music.PlayTo(5d);

            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE }));
            Assert.That(_useCase.HasReservation, Is.False);
            Assert.That(_useCase.HasWarningStarted, Is.False);
        }

        /// <summary>
        ///     予約し直すと、前の予約の通知は出さず、新しい予約だけを通知することを確認します。
        /// </summary>
        [Test]
        public void Reserve_Again_ReplacesPreviousReservation()
        {
            _useCase.Reserve(new MusicSyncSpec(1, 4d, 3d));
            _useCase.Reserve(new MusicSyncSpec(2, 4d, 3d));

            _music.PlayTo(3.9d);
            Assert.That(_notifications, Is.Empty);

            _music.PlayTo(5d);
            Assert.That(_useCase.AttackExecutionTime, Is.EqualTo(5d).Within(TOLERANCE));
            Assert.That(_notifications, Is.EqualTo(new[] { TWO_BEAT_BEFORE, ONE_BEAT_BEFORE, REACHED }));
        }

        private const double TOLERANCE = 1e-9d;
        private const string TWO_BEAT_BEFORE = "2拍前";
        private const string ONE_BEAT_BEFORE = "1拍前";
        private const string REACHED = "攻撃";

        private MusicPlaybackSimulator _music;
        private AttackReservationUseCase _useCase;
        private List<string> _notifications;
    }
}
