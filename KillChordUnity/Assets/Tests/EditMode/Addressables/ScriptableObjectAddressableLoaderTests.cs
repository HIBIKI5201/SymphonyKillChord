using KillChord.Runtime.InfraStructure.Addressables;
using NUnit.Framework;
using System;
using System.Collections;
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
    ///     <para> 完了のタイミングをテストから決められるよう、専用の Provider でロードする。 </para>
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
            yield return WaitUntil(() => initialization.IsDone);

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
            Task<TextAsset> load = KEY.LoadAssetAsync<TextAsset>(_context, cancellation.Token);
            yield return WaitUntil(() => _provider.PendingCount == 1);

            cancellation.Cancel();
            yield return WaitUntil(() => load.IsCompleted);

            Assert.That(load.IsCanceled, Is.True, "ロードの完了を待たずにキャンセルになる。");
            Assert.That(_provider.PendingCount, Is.EqualTo(1), "ロード自体はまだ終わっていない。");
            Assert.That(_provider.ReleaseCount, Is.Zero, "ロード中のハンドルは解放しない。");

            _provider.CompleteAll(_asset);
            yield return WaitUntil(() => _provider.ReleaseCount > 0);

            Assert.That(_provider.ReleaseCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     同じハンドルを待つ片方がキャンセルしても、もう片方は使え、明示的に解放するまで残ることを確認する。
        /// </summary>
        [UnityTest]
        public IEnumerator LoadAssetAsync_OneOfSharedLoadsCanceled_KeepsHandleForOther()
        {
            using CancellationTokenSource cancellation = new();
            Task<TextAsset> canceledLoad = KEY.LoadAssetAsync<TextAsset>(_context, cancellation.Token);
            Task<TextAsset> remainingLoad = KEY.LoadAssetAsync<TextAsset>(_context, CancellationToken.None);
            yield return WaitUntil(() => _provider.PendingCount == 1);

            cancellation.Cancel();
            yield return WaitUntil(() => canceledLoad.IsCompleted);
            _provider.CompleteAll(_asset);
            yield return WaitUntil(() => remainingLoad.IsCompleted);

            Assert.That(canceledLoad.IsCanceled, Is.True);
            Assert.That(remainingLoad.Result, Is.SameAs(_asset));
            Assert.That(_provider.ProvideCount, Is.EqualTo(1), "同じ組のロードは1つのハンドルを共有する。");
            Assert.That(_provider.ReleaseCount, Is.Zero, "使用中の共有ハンドルを解放しない。");

            KEY.ReleaseLoadedAsset(_context);
            yield return WaitUntil(() => _provider.ReleaseCount > 0);

            Assert.That(_provider.ReleaseCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     受け取り済みのアセットは、後から同じ組をキャンセル済みのトークンで要求しても解放されないことを確認する。
        /// </summary>
        [UnityTest]
        public IEnumerator LoadAssetAsync_CanceledTokenAfterDelivery_KeepsLoadedAsset()
        {
            Task<TextAsset> load = KEY.LoadAssetAsync<TextAsset>(_context, CancellationToken.None);
            yield return WaitUntil(() => _provider.PendingCount == 1);
            _provider.CompleteAll(_asset);
            yield return WaitUntil(() => load.IsCompleted);

            Task<TextAsset> canceledLoad = KEY.LoadAssetAsync<TextAsset>(_context, new CancellationToken(true));
            yield return WaitUntil(() => canceledLoad.IsCompleted);

            Assert.That(canceledLoad.IsCanceled, Is.True);
            Assert.That(load.Result, Is.SameAs(_asset));
            Assert.That(_provider.ReleaseCount, Is.Zero);
        }

        private const string KEY = "KillChord.Tests.ManualAsset";
        private const string LOCATOR_ID = "KillChord.Tests.ManualLocator";
        private const int MAX_WAIT_FRAME = 600;

        private TestContext _context;
        private TextAsset _asset;
        private ManualProvider _provider;
        private ResourceLocationMap _locator;

        /// <summary>
        ///     条件を満たすまでフレームを進める。上限を超えたら失敗にする。
        /// </summary>
        /// <param name="condition"> 待つ条件です。 </param>
        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            for (int i = 0; i < MAX_WAIT_FRAME; i++)
            {
                if (condition())
                {
                    yield break;
                }

                // Addressables は MonoBehaviour の Update で処理を進める。編集中は自動では呼ばれないため、毎回要求する。
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }

            Assert.Fail($"{MAX_WAIT_FRAME}フレーム待っても条件を満たしませんでした。");
        }

        /// <summary>
        ///     ロード元のコンテキストとして渡すオブジェクト。
        /// </summary>
        private sealed class TestContext : ScriptableObject
        {
        }

        /// <summary>
        ///     テストから指示するまでロードを完了させない Provider。
        /// </summary>
        private sealed class ManualProvider : ResourceProviderBase
        {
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
