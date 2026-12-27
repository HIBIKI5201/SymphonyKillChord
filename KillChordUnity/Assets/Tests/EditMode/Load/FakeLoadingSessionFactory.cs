using KillChord.Runtime.Application.Persistent.Load;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Load
{
    /// <summary>
    ///     ロード画面の開閉だけを記録する、テスト用のロードセッション生成元です。
    /// </summary>
    internal sealed class FakeLoadingSessionFactory : ILoadingSessionFactory
    {
        /// <summary> ロード画面が開いている場合はtrueです。 </summary>
        public bool IsLoading => _activeSession != null;

        /// <summary> ロード画面を正常に閉じた回数です。 </summary>
        public int CompletedCount { get; private set; }

        /// <summary> ロード画面を失敗として閉じた回数です。 </summary>
        public int FailedCount { get; private set; }

        /// <summary>
        ///     本番のロード画面と同じ条件でセッションを始めるか、実行中のものを返します。
        /// </summary>
        /// <param name="reuseActiveSession"> 実行中のセッションを引き継ぐ場合はtrueです。 </param>
        /// <returns> ロードセッションです。 </returns>
        public ILoadingSession Begin(bool reuseActiveSession = false)
        {
            if (reuseActiveSession)
            {
                return _activeSession
                    ?? throw new InvalidOperationException("再利用するアクティブなセッションが存在しません。");
            }

            if (_activeSession != null)
            {
                throw new InvalidOperationException("既にアクティブなセッションが存在します。");
            }

            _activeSession = new FakeSession(this);
            return _activeSession;
        }

        private FakeSession _activeSession;

        /// <summary>
        ///     開閉の回数を生成元へ伝えるセッションです。
        /// </summary>
        private sealed class FakeSession : ILoadingSession
        {
            /// <summary>
            ///     生成元を指定して生成します。
            /// </summary>
            /// <param name="owner"> 生成元です。 </param>
            public FakeSession(FakeLoadingSessionFactory owner)
            {
                _owner = owner;
            }

            /// <summary> セッションが終了済みの場合はtrueです。 </summary>
            public bool IsEnded { get; private set; }

            /// <summary>
            ///     進捗は検証しないため、何もしません。
            /// </summary>
            /// <param name="value"> 進捗です。 </param>
            public void Report(float value)
            {
            }

            /// <summary>
            ///     正常に閉じたことを記録します。
            /// </summary>
            public void Complete()
            {
                if (IsEnded) { return; }

                _owner.CompletedCount++;
                End();
            }

            /// <summary>
            ///     待たずに正常に閉じます。
            /// </summary>
            /// <param name="cancellationToken"> キャンセルトークンです。 </param>
            /// <returns> 完了済みのタスクです。 </returns>
            public Task CompleteAsync(CancellationToken cancellationToken)
            {
                Complete();
                return Task.CompletedTask;
            }

            /// <summary>
            ///     画面はすでに覆われたものとして扱います。
            /// </summary>
            /// <param name="cancellationToken"> キャンセルトークンです。 </param>
            /// <returns> 完了済みのタスクです。 </returns>
            public Task WaitUntilScreenCoveredAsync(CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }

            /// <summary>
            ///     失敗として閉じたことを記録します。
            /// </summary>
            public void Fail()
            {
                if (IsEnded) { return; }

                _owner.FailedCount++;
                End();
            }

            private readonly FakeLoadingSessionFactory _owner;

            /// <summary>
            ///     セッションを終了します。
            /// </summary>
            private void End()
            {
                IsEnded = true;
                _owner._activeSession = null;
            }
        }
    }
}
