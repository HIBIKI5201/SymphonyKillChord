using KillChord.Runtime.Application.InGame.Music;
using NUnit.Framework;
using System.Threading;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     予約の取り消しを管理する ReservationCancellationSource を検証します。
    /// </summary>
    public sealed class ReservationCancellationSourceTests
    {
        /// <summary>
        ///     作り直すと、前のトークンだけが取り消されることを確認します。
        /// </summary>
        [Test]
        public void Renew_CancelsOnlyPreviousToken()
        {
            using ReservationCancellationSource source = new();
            CancellationToken first = source.Renew();

            CancellationToken second = source.Renew();

            Assert.That(first.IsCancellationRequested, Is.True);
            Assert.That(second.IsCancellationRequested, Is.False);
        }

        /// <summary>
        ///     予約の前や、取り消した後にもう一度取り消しても、例外にならないことを確認します。
        /// </summary>
        [Test]
        public void Cancel_CanBeCalledRepeatedly()
        {
            ReservationCancellationSource source = new();
            Assert.DoesNotThrow(source.Cancel);

            CancellationToken token = source.Renew();
            source.Cancel();

            Assert.That(token.IsCancellationRequested, Is.True);
            Assert.DoesNotThrow(source.Cancel);
            Assert.DoesNotThrow(source.Dispose);
        }
    }
}
