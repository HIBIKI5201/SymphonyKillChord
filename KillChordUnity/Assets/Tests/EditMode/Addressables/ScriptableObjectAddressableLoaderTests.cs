using KillChord.Runtime.InfraStructure.Addressables;
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.TestTools;
using UnityAddressables = UnityEngine.AddressableAssets.Addressables;

namespace KillChord.Tests.EditMode.Addressables
{
    /// <summary>
    ///     Addressables ロード補助のキャンセルと、共有ハンドルの解放を確認するテスト。
    ///     <para>
    ///         完了のタイミングをテストから決められるよう、専用の Provider でロードする。
    ///         await の続きもテストランナーに頼らず、専用の同期コンテキストで進める。
    ///     </para>
    /// </summary>
    public sealed class ScriptableObjectAddressableLoaderTests
    {
        /// <summary>
        ///     Addressables の初期化を待ち、テスト用の Provider とキーを登録する。
        /// </summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AsyncOperationHandle<IResourceLocator> initialization = UnityAddressables.InitializeAsync();
            _synchronizationContext = new ManualSynchronizationContext();
            yield return WaitUntil(
                () => initialization.IsDone,
                () => $"Addressables の初期化（進み具合: {initialization.PercentComplete:P0}、状態: {initialization.Status}）");

            _context = ScriptableObject.CreateInstance<TestContext>();
            _asset = new TextAsset(nameof(ScriptableObjectAddressableLoaderTests));
            _provider = new ManualProvider();
            UnityAddressables.ResourceManager.ResourceProviders.Add(_provider);

            _locator = new ResourceLocationMap(LOCATOR_ID);
            _locator.Add(KEY, new ResourceLocationBase(KEY, KEY, _provider.ProviderId, typeof(TextAsset)));
            UnityAddressables.AddResourceLocator(_locator);
        }

        /// <summary>
        ///     残ったロードを終わらせ、登録した Provider とキーを外す。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _provider?.CompleteAll(_asset);
            KEY.ReleaseLoadedAsset(_context);
            UnityAddressables.RemoveResourceLocator(_locator);
            UnityAddressables.ResourceManager.ResourceProviders.Remove(_provider);
            UnityEngine.Object.DestroyImmediate(_asset);
            UnityEngine.Object.DestroyImmediate(_context);
        }

        /// <summary>
        ///     ロードの完了を待たずにキャンセルが伝わり、完了した後でハンドルを解放することを確認する。
        /// </summary>
        [UnityTest]
        public IEnumerator LoadAssetAsync_CanceledWhileLoading_ThrowsBeforeCompletionAndReleasesAfter()
        {
            using CancellationTokenSource cancellation = new();
            Task<TextAsset> load = Load(cancellation.Token);
            yield return WaitUntil(() => _provider.PendingCount == 1, "ロードの開始");

            cancellation.Cancel();
            yield return WaitUntil(() => load.IsCompleted, "ロードの終了");

            Assert.That(load.IsCanceled, Is.True, "ロードの完了を待たずにキャンセルになる。");
            Assert.That(_provider.PendingCount, Is.EqualTo(1), "ロード自体はまだ終わっていない。");
            Assert.That(_provider.ReleaseCount, Is.Zero, "ロード中のハンドルは解放しない。");

            _provider.CompleteAll(_asset);
            yield return WaitUntil(() => _provider.ReleaseCount > 0, "ハンドルの解放");

            Assert.That(_provider.ReleaseCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     同じハンドルを待つ片方がキャンセルしても、もう片方は使え、明示的に解放するまで残ることを確認する。
        /// </summary>
        [UnityTest]
        public IEnumerator LoadAssetAsync_OneOfSharedLoadsCanceled_KeepsHandleForOther()
        {
            using CancellationTokenSource cancellation = new();
            Task<TextAsset> canceledLoad = Load(cancellation.Token);
            Task<TextAsset> remainingLoad = Load(CancellationToken.None);
            yield return WaitUntil(() => _provider.PendingCount == 1, "ロードの開始");

            cancellation.Cancel();
            yield return WaitUntil(() => canceledLoad.IsCompleted, "キャンセルしたロードの終了");
            _provider.CompleteAll(_asset);
            yield return WaitUntil(() => remainingLoad.IsCompleted, "残したロードの終了");

            Assert.That(canceledLoad.IsCanceled, Is.True);
            Assert.That(remainingLoad.Result, Is.SameAs(_asset));
            Assert.That(_provider.ProvideCount, Is.EqualTo(1), "同じ組のロードは1つのハンドルを共有する。");
            Assert.That(_provider.ReleaseCount, Is.Zero, "使用中の共有ハンドルを解放しない。");

            KEY.ReleaseLoadedAsset(_context);
            yield return WaitUntil(() => _provider.ReleaseCount > 0, "ハンドルの解放");

            Assert.That(_provider.ReleaseCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     受け取り済みのアセットは、後から同じ組をキャンセル済みのトークンで要求しても解放されないことを確認する。
        /// </summary>
        [UnityTest]
        public IEnumerator LoadAssetAsync_CanceledTokenAfterDelivery_KeepsLoadedAsset()
        {
            Task<TextAsset> load = Load(CancellationToken.None);
            yield return WaitUntil(() => _provider.PendingCount == 1, "ロードの開始");
            _provider.CompleteAll(_asset);
            yield return WaitUntil(() => load.IsCompleted, "ロードの終了");

            Task<TextAsset> canceledLoad = Load(new CancellationToken(true));
            yield return WaitUntil(() => canceledLoad.IsCompleted, "キャンセルしたロードの終了");

            Assert.That(canceledLoad.IsCanceled, Is.True);
            Assert.That(load.Result, Is.SameAs(_asset));
            Assert.That(_provider.ReleaseCount, Is.Zero);
        }

        private const string KEY = "KillChord.Tests.ManualAsset";
        private const string LOCATOR_ID = "KillChord.Tests.ManualLocator";
        private const int MAX_WAIT_FRAME = 600;
        private const double MIN_WAIT_SECONDS = 30d;

        private TestContext _context;
        private TextAsset _asset;
        private ManualProvider _provider;
        private ResourceLocationMap _locator;
        private ManualSynchronizationContext _synchronizationContext;

        /// <summary>
        ///     await の続きを <see cref="_synchronizationContext"/> で受け取るように、ロードを始める。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> ロードのタスク。 </returns>
        private Task<TextAsset> Load(CancellationToken cancellationToken)
        {
            Task<TextAsset> load = null;
            _synchronizationContext.Run(() => load = KEY.LoadAssetAsync<TextAsset>(_context, cancellationToken));
            return load;
        }

        /// <summary>
        ///     条件を満たすまでフレームを進める。上限を超えたら失敗にする。
        /// </summary>
        /// <param name="condition"> 待つ条件です。 </param>
        /// <param name="description"> 失敗したときに表示する、待っている内容です。 </param>
        private IEnumerator WaitUntil(Func<bool> condition, string description)
        {
            return WaitUntil(condition, () => description);
        }

        /// <summary>
        ///     条件を満たすまでフレームを進める。
        ///     編集中のフレームは一瞬で進み、ファイルの読み込みが追いつかないことがあるため、フレーム数と時間の両方が上限を超えたら失敗にする。
        /// </summary>
        /// <param name="condition"> 待つ条件です。 </param>
        /// <param name="describe"> 失敗したときに表示する、待っている内容を作る処理です。 </param>
        private IEnumerator WaitUntil(Func<bool> condition, Func<string> describe)
        {
            double startTime = EditorApplication.timeSinceStartup;
            for (int i = 0; i < MAX_WAIT_FRAME || EditorApplication.timeSinceStartup - startTime < MIN_WAIT_SECONDS; i++)
            {
                _synchronizationContext.ExecutePending();
                if (condition())
                {
                    yield break;
                }

                // Addressables は MonoBehaviour の Update で処理を進める。編集中は自動では呼ばれないため、毎回要求する。
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }

            Assert.Fail(
                $"{MAX_WAIT_FRAME}フレームかつ{MIN_WAIT_SECONDS}秒待っても条件を満たしませんでした。待っていたもの: {describe()}");
        }

        /// <summary>
        ///     ロード元のコンテキストとして渡すオブジェクト。
        /// </summary>
        private sealed class TestContext : ScriptableObject
        {
        }

        /// <summary>
        ///     await の続きをためておき、テストから指示したときに実行する同期コンテキスト。
        /// </summary>
        private sealed class ManualSynchronizationContext : SynchronizationContext
        {
            /// <summary>
            ///     この同期コンテキストを現在のものにして処理を実行し、終わったら元に戻す。
            /// </summary>
            /// <param name="action"> 実行する処理です。 </param>
            public void Run(Action action)
            {
                SynchronizationContext previous = Current;
                SetSynchronizationContext(this);
                try
                {
                    action();
                }
                finally
                {
                    SetSynchronizationContext(previous);
                }
            }

            /// <summary>
            ///     たまっている続きを、すべて実行する。
            /// </summary>
            public void ExecutePending()
            {
                while (_pendingActions.TryDequeue(out Action action))
                {
                    Run(action);
                }
            }

            /// <inheritdoc/>
            public override void Post(SendOrPostCallback callback, object state)
            {
                _pendingActions.Enqueue(() => callback(state));
            }

            private readonly ConcurrentQueue<Action> _pendingActions = new();
        }

        /// <summary>
        ///     テストから指示するまでロードを完了させない Provider。
        /// </summary>
        private sealed class ManualProvider : ResourceProviderBase
        {
            /// <summary>
            ///     インスタンスごとに別の識別子。
            ///     ResourceManager は Provider を識別子ごとに覚え、登録を外しても忘れないため、共有すると前のテストの Provider が使われる。
            /// </summary>
            public override string ProviderId { get; } = $"{nameof(ManualProvider)}-{Guid.NewGuid():N}";

            /// <summary> ロードを始めた回数。 </summary>
            public int ProvideCount { get; private set; }

            /// <summary> 解放された回数。 </summary>
            public int ReleaseCount { get; private set; }

            /// <summary> 完了を待っているロードの数。 </summary>
            public int PendingCount => _pendingHandles.Count;

            /// <summary>
            ///     待っているロードを、指定したアセットですべて完了させる。
            /// </summary>
            /// <param name="asset"> ロード結果にするアセットです。 </param>
            public void CompleteAll(TextAsset asset)
            {
                ProvideHandle[] handles = _pendingHandles.ToArray();
                _pendingHandles.Clear();
                foreach (ProvideHandle handle in handles)
                {
                    handle.Complete(asset, true, null);
                }
            }

            /// <inheritdoc/>
            public override void Provide(ProvideHandle provideHandle)
            {
                ProvideCount++;
                _pendingHandles.Add(provideHandle);
            }

            /// <inheritdoc/>
            public override void Release(IResourceLocation location, object obj)
            {
                ReleaseCount++;
            }

            private readonly List<ProvideHandle> _pendingHandles = new();
        }
    }
}
