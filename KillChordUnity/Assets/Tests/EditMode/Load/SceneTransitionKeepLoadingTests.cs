using KillChord.Runtime.Application.Persistent.Load;
using KillChord.Runtime.Application.Persistent.SceneManagement;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Load
{
    /// <summary>
    ///     ロード画面を閉じずに行うシーン遷移が、新しい画面と引き継いだ画面の両方で正しく開閉することを検証します。
    /// </summary>
    public sealed class SceneTransitionKeepLoadingTests
    {
        /// <summary>
        ///     ロード画面が無いときは新しく開き、遷移先が閉じるまで開いたままにすることを確認します。
        /// </summary>
        [Test]
        public async Task ChangeSceneKeepLoadingAsync_NewSession_LeavesScreenOpen()
        {
            FakeLoadingSessionFactory factory = new FakeLoadingSessionFactory();
            SceneTransitionUseCase useCase = CreateUseCase(factory, out _);

            bool isSuccess = await useCase.ChangeSceneKeepLoadingAsync(
                FROM_SCENE_NAME, TO_SCENE_NAME, CancellationToken.None);

            Assert.IsTrue(isSuccess);
            Assert.IsTrue(factory.IsLoading);
            Assert.AreEqual(0, factory.CompletedCount);
        }

        /// <summary>
        ///     ロード中に呼ばれたときは画面を引き継ぎ、遷移が終わったら1回だけ閉じることを確認します。
        /// </summary>
        [Test]
        public async Task ChangeSceneKeepLoadingAsync_ActiveSession_ReusesAndClosesOnce()
        {
            FakeLoadingSessionFactory factory = new FakeLoadingSessionFactory();
            SceneTransitionUseCase useCase = CreateUseCase(factory, out LoadingOperationExecutor executor);
            TaskCompletionSource<bool> firstSource = new TaskCompletionSource<bool>();
            Task<bool> first = executor.ExecuteAsync(_ => firstSource.Task);

            bool isSuccess = await useCase.ChangeSceneKeepLoadingAsync(
                FROM_SCENE_NAME, TO_SCENE_NAME, CancellationToken.None);
            firstSource.SetResult(true);

            Assert.IsTrue(isSuccess);
            Assert.IsTrue(await first);
            Assert.IsFalse(factory.IsLoading);
            Assert.AreEqual(1, factory.CompletedCount);
        }

        private const string FROM_SCENE_NAME = "From";
        private const string TO_SCENE_NAME = "To";

        /// <summary>
        ///     読み込みと初期化がすぐ終わる遷移のユースケースを生成します。
        /// </summary>
        /// <param name="factory"> ロードセッションの生成元です。 </param>
        /// <param name="executor"> ユースケースと同じロード画面を使う実行機能です。 </param>
        /// <returns> ユースケースです。 </returns>
        private static SceneTransitionUseCase CreateUseCase(
            ILoadingSessionFactory factory,
            out LoadingOperationExecutor executor)
        {
            executor = new LoadingOperationExecutor(factory, new NoWaitTimeResolver());
            SceneInitializationReadinessRegistry readiness = new SceneInitializationReadinessRegistry();
            return new SceneTransitionUseCase(
                new ImmediateSceneTransitionService(readiness),
                executor,
                readiness);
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

        /// <summary>
        ///     実シーンを触らず、遷移先の初期化までその場で終える遷移サービスです。
        /// </summary>
        private sealed class ImmediateSceneTransitionService : ISceneTransitionService
        {
            /// <summary>
            ///     初期化の完了を通知する先を指定して生成します。
            /// </summary>
            /// <param name="readiness"> 初期化の完了待機機能です。 </param>
            public ImmediateSceneTransitionService(ISceneInitializationReadiness readiness)
            {
                _readiness = readiness;
            }

            /// <summary>
            ///     遷移先の初期化を完了にします。
            /// </summary>
            public Task<bool> ChangeSceneAsync(
                string fromSceneName, string toSceneName,
                IProgress<float> progress, CancellationToken cancellationToken)
            {
                _readiness.Complete(toSceneName, true);
                return Task.FromResult(true);
            }

            /// <summary>
            ///     このテストでは使いません。
            /// </summary>
            public Task<bool> LoadAdditiveAsync(
                string sceneName, IProgress<float> progress, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }

            /// <summary>
            ///     このテストでは使いません。
            /// </summary>
            public Task<bool> UnloadAsync(
                string sceneName, IProgress<float> progress, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }

            /// <summary>
            ///     このテストでは使いません。
            /// </summary>
            public Task<bool> UnloadAndSetActiveAsync(
                string unloadSceneName, string activeSceneName,
                IProgress<float> progress, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }

            /// <summary>
            ///     このテストでは使いません。
            /// </summary>
            public Task<bool> ReloadSceneAsync(
                string sceneName, IProgress<float> progress, CancellationToken cancellationToken)
            {
                throw new NotSupportedException();
            }

            private readonly ISceneInitializationReadiness _readiness;
        }
    }
}
