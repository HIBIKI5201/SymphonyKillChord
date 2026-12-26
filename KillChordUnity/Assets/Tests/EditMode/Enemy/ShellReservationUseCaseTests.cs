using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Tests.EditMode.Music;
using NUnit.Framework;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.Enemy
{
    /// <summary>
    ///     砲弾の着弾予約が、曲の時刻どおりに2段階の予告と爆発を通知することを検証します。
    /// </summary>
    public sealed class ShellReservationUseCaseTests
    {
        /// <summary>
        ///     次の小節の3拍目（3.0秒）に爆発する砲弾を予約し、通知の順番を記録します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _music = new MusicPlaybackSimulator();
            _useCase = new ShellReservationUseCase(
                new ShellEntity(default, new MusicSyncSpec(1, 4d, 3d), default), _music);
            _notifications = new List<string>();
            _useCase.OnAreaWarning += () => _notifications.Add(FIRST_WARNING);
            _useCase.OnAreaWarningSecond += () => _notifications.Add(SECOND_WARNING);
            _useCase.OnReservedTimingReached += () => _notifications.Add(DETONATED);
            _useCase.ReserveDetonate();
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
        ///     2拍前・1拍前・爆発の順に、それぞれの時刻で1回ずつ通知することを確認します。
        /// </summary>
        [Test]
        public void ReserveDetonate_NotifiesWarningsThenDetonation()
        {
            Assert.That(_useCase.DetonateExecutionTime, Is.EqualTo(3d).Within(TOLERANCE));
            _music.PlayTo(1.99d);
            Assert.That(_notifications, Is.Empty);

            _music.PlayTo(2d);
            Assert.That(_notifications, Is.EqualTo(new[] { FIRST_WARNING }));

            _music.PlayTo(2.49d);
            Assert.That(_notifications, Is.EqualTo(new[] { FIRST_WARNING }));

            _music.PlayTo(2.5d);
            Assert.That(_notifications, Is.EqualTo(new[] { FIRST_WARNING, SECOND_WARNING }));
            Assert.That(_useCase.HasDetonateReservation, Is.True);

            _music.PlayTo(2.99d);
            Assert.That(_notifications, Is.EqualTo(new[] { FIRST_WARNING, SECOND_WARNING }));

            _music.PlayTo(3d);
            Assert.That(_notifications, Is.EqualTo(new[] { FIRST_WARNING, SECOND_WARNING, DETONATED }));
            Assert.That(_useCase.HasDetonateReservation, Is.False);
        }

        /// <summary>
        ///     予告の途中で取り消すと、残りの予告と爆発を通知しないことを確認します。
        /// </summary>
        [Test]
        public void Cancel_AfterFirstWarning_StopsRemainingNotifications()
        {
            _music.PlayTo(2d);

            _useCase.Cancel();
            _music.PlayTo(5d);

            Assert.That(_notifications, Is.EqualTo(new[] { FIRST_WARNING }));
            Assert.That(_useCase.HasDetonateReservation, Is.False);
        }

        /// <summary>
        ///     プールから再利用して予約し直しても、前の爆発が重ならないことを確認します。
        /// </summary>
        [Test]
        public void ReserveDetonate_Again_ReplacesPreviousReservation()
        {
            _useCase.ReserveDetonate(new MusicSyncSpec(2, 4d, 3d));

            _music.PlayTo(3.9d);
            Assert.That(_notifications, Is.Empty);

            _music.PlayTo(5d);
            Assert.That(_notifications, Is.EqualTo(new[] { FIRST_WARNING, SECOND_WARNING, DETONATED }));
        }

        private const double TOLERANCE = 1e-9d;
        private const string FIRST_WARNING = "1回目の予告";
        private const string SECOND_WARNING = "2回目の予告";
        private const string DETONATED = "爆発";

        private MusicPlaybackSimulator _music;
        private ShellReservationUseCase _useCase;
        private List<string> _notifications;
    }
}
