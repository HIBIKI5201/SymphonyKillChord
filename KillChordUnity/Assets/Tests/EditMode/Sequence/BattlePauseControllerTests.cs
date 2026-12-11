using KillChord.Runtime.Adaptor.InGame.Sequence;
using NUnit.Framework;
using System;

namespace KillChord.Tests.EditMode.Sequence
{
    /// <summary>
    ///     戦闘ポーズのControllerが、破棄の後にモジュールの通知を受け取らないことを検証します。
    /// </summary>
    public sealed class BattlePauseControllerTests
    {
        /// <summary>
        ///     破棄の前は、カウントダウンの完了でポーズが解除されることを確認します。
        /// </summary>
        [Test]
        public void HandleResumeCountdownCompleted_BeforeDispose_ResumesBattle()
        {
            FakeBattlePauseModule module = new FakeBattlePauseModule();
            BattlePauseController controller = new BattlePauseController(module);
            controller.Pause();
            controller.RequestResume();

            module.CompleteResumeCountdown();

            Assert.IsFalse(controller.IsPaused);
        }

        /// <summary>
        ///     破棄の後は、カウントダウンの完了を受け取らず、購読も残らないことを確認します。
        /// </summary>
        [Test]
        public void Dispose_UnsubscribesResumeCountdownCompleted()
        {
            FakeBattlePauseModule module = new FakeBattlePauseModule();
            BattlePauseController controller = new BattlePauseController(module);
            controller.Pause();
            controller.RequestResume();

            controller.Dispose();
            module.CompleteResumeCountdown();

            Assert.IsTrue(controller.IsPaused);
            Assert.AreEqual(0, module.SubscriberCount);
        }

        /// <summary>
        ///     破棄を2回呼んでも例外にならないことを確認します。
        /// </summary>
        [Test]
        public void Dispose_CalledTwice_DoesNotThrow()
        {
            BattlePauseController controller = new BattlePauseController(new FakeBattlePauseModule());

            controller.Dispose();

            Assert.DoesNotThrow(controller.Dispose);
        }

        /// <summary>
        ///     ポーズとカウントダウンを常に受け付けるテスト用のモジュールです。
        /// </summary>
        private sealed class FakeBattlePauseModule : IBattlePauseModule
        {
            /// <summary> カウントダウンの完了を受け取る購読者の数です。 </summary>
            public int SubscriberCount => _onResumeCountdownCompleted?.GetInvocationList().Length ?? 0;

            /// <inheritdoc/>
            public event Action OnResumeCountdownCompleted
            {
                add { _onResumeCountdownCompleted += value; }
                remove { _onResumeCountdownCompleted -= value; }
            }

            /// <summary>
            ///     カウントダウンの完了を通知します。
            /// </summary>
            public void CompleteResumeCountdown()
            {
                _onResumeCountdownCompleted?.Invoke();
            }

            /// <inheritdoc/>
            public bool TryPause()
            {
                return true;
            }

            /// <inheritdoc/>
            public void Resume()
            {
            }

            /// <inheritdoc/>
            public bool TryBeginResumeCountdown()
            {
                return true;
            }

            /// <inheritdoc/>
            public void CancelResumeCountdown()
            {
            }

            private Action _onResumeCountdownCompleted;
        }
    }
}
