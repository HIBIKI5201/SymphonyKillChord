using KillChord.Runtime.Application.Persistent.Load;
using NUnit.Framework;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Load
{
    /// <summary>
    ///     ロード画面を複数の処理で引き継いだときに、最後の処理だけが画面を閉じることを検証します。
    /// </summary>
    public sealed class LoadingOperationExecutorTests
    {
        /// <summary>
        ///     引き継ぎの無い処理は、成功したら自分でロード画面を閉じることを確認します。
        /// </summary>
        [Test]
        public async Task ExecuteAsync_WithoutTakeover_ClosesScreen()
        {
            FakeLoadingSessionFactory factory = new FakeLoadingSessionFactory();
            LoadingOperationExecutor executor = CreateExecutor(factory);

            bool isSuccess = await executor.ExecuteAsync(_ => Task.FromResult(true));

            Assert.IsTrue(isSuccess);
            Assert.IsFalse(factory.IsLoading);
            Assert.AreEqual(1, factory.CompletedCount);
        }

        /// <summary>
        ///     先の処理が先に終わっても、引き継いだ処理が終わるまでロード画面を閉じないことを確認します。
        /// </summary>
        [Test]
        public async Task ExecuteAsync_FirstFinishesBeforeSuccessor_KeepsScreenUntilSuccessorFinishes()
        {
            FakeLoadingSessionFactory factory = new FakeLoadingSessionFactory();
            LoadingOperationExecutor executor = CreateExecutor(factory);
            TaskCompletionSource<bool> firstSource = new TaskCompletionSource<bool>();
            TaskCompletionSource<bool> successorSource = new TaskCompletionSource<bool>();

            Task<bool> first = executor.ExecuteAsync(_ => firstSource.Task);
            Task<bool> successor = executor.ExecuteAsync(
                _ => successorSource.Task,
                LoadingExecutionOptions.ContinueAndComplete(0f, 1f));

            firstSource.SetResult(true);
            Assert.IsTrue(await first);
            Assert.IsTrue(factory.IsLoading, "引き継いだ処理の途中でロード画面が閉じています。");

            successorSource.SetResult(true);
            Assert.IsTrue(await successor);
            Assert.IsFalse(factory.IsLoading);
            Assert.AreEqual(1, factory.CompletedCount);
        }

        /// <summary>
        ///     先の処理が先に終わった後でも、さらに次の処理がロード画面を引き継げることを確認します。
        ///     <para> タイトルからの遷移中にインゲームへ続けて遷移し、インゲームの初期化が画面を閉じる流れに当たります。 </para>
        /// </summary>
        [Test]
        public async Task ExecuteAsync_FirstFinishesBeforeNestedBegin_NestedCanReuseSession()
        {
            FakeLoadingSessionFactory factory = new FakeLoadingSessionFactory();
            LoadingOperationExecutor executor = CreateExecutor(factory);
            TaskCompletionSource<bool> firstSource = new TaskCompletionSource<bool>();
            TaskCompletionSource<bool> successorSource = new TaskCompletionSource<bool>();

            Task<bool> first = executor.ExecuteAsync(_ => firstSource.Task);
            Task<bool> successor = executor.ExecuteAsync(
                _ => successorSource.Task,
                LoadingExecutionOptions.ContinueAndComplete(0f, 0.5f));
            firstSource.SetResult(true);
            await first;

            bool isNestedSuccess = await executor.ExecuteAsync(
                _ => Task.FromResult(true),
                LoadingExecutionOptions.ContinueAndComplete(0.5f, 1f));
            successorSource.SetResult(true);

            Assert.IsTrue(isNestedSuccess);
            Assert.IsTrue(await successor);
            Assert.IsFalse(factory.IsLoading);
            Assert.AreEqual(1, factory.CompletedCount);
            Assert.AreEqual(0, factory.FailedCount);
        }

        /// <summary>
        ///     引き継いだ処理が失敗したら、ロード画面を失敗として閉じることを確認します。
        /// </summary>
        [Test]
        public async Task ExecuteAsync_SuccessorFails_ClosesScreenAsFailure()
        {
            FakeLoadingSessionFactory factory = new FakeLoadingSessionFactory();
            LoadingOperationExecutor executor = CreateExecutor(factory);
            TaskCompletionSource<bool> firstSource = new TaskCompletionSource<bool>();

            Task<bool> first = executor.ExecuteAsync(_ => firstSource.Task);
            bool isSuccess = await executor.ExecuteAsync(
                _ => Task.FromResult(false),
                LoadingExecutionOptions.ContinueAndComplete(0f, 1f));
            firstSource.SetResult(true);
            await first;

            Assert.IsFalse(isSuccess);
            Assert.IsFalse(factory.IsLoading);
            Assert.AreEqual(1, factory.FailedCount);
            Assert.AreEqual(0, factory.CompletedCount);
        }

        /// <summary>
        ///     最低表示時間を待たない実行機能を生成します。
        /// </summary>
        /// <param name="factory"> ロードセッションの生成元です。 </param>
        /// <returns> 実行機能です。 </returns>
        private static LoadingOperationExecutor CreateExecutor(ILoadingSessionFactory factory)
        {
            return new LoadingOperationExecutor(factory, new NoWaitTimeResolver());
        }

        /// <summary>
        ///     最低表示時間を0にする設定です。
        /// </summary>
        private sealed class NoWaitTimeResolver : ILoadingWaitTimeResolver
        {
            /// <summary>
            ///     常に0を返します。
            /// </summary>
            /// <param name="fromSceneName"> 遷移元のシーン名です。 </param>
            /// <param name="toSceneName"> 遷移先のシーン名です。 </param>
            /// <returns> 0秒です。 </returns>
            public float ResolveMinimumDisplayTime(string fromSceneName, string toSceneName)
            {
                return 0f;
            }
        }
    }
}
