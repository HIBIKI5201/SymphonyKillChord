using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityAddressables = UnityEngine.AddressableAssets.Addressables;
using UnityEngine.ResourceManagement.AsyncOperations;
using Unity.Scripting.LifecycleManagement;
using Object = UnityEngine.Object;

namespace KillChord.Runtime.InfraStructure.Addressables
{
    /// <summary>
    ///     ScriptableObject 用 Addressables ロード補助です。
    ///     <para>
    ///         ハンドルは「ロード元のコンテキスト・キー・アセット型」ごとに1つ持ち、同じ組のロードは共有します。
    ///         待機中のキャンセルはすぐに呼び出し元へ伝え、ほかの利用者が使っている共有ハンドルは解放しません。
    ///     </para>
    /// </summary>
    [NoAutoStaticsCleanup]
    public static partial class ScriptableObjectAddressableLoader
    {
        /// <summary>
        ///     Addressables キーから ScriptableObject をロードします。
        /// </summary>
        /// <typeparam name="TAsset"> ロードするアセット型です。 </typeparam>
        /// <param name="key"> Addressables キーです。 </param>
        /// <param name="context"> ロード元のコンテキストです。解放時にも同じものを渡します。 </param>
        /// <param name="cancellationToken"> キャンセルトークンです。待機中でもすぐに中断します。 </param>
        /// <returns> ロード結果です。 </returns>
        /// <exception cref="ArgumentException"> キーが未設定の場合に発生します。 </exception>
        /// <exception cref="OperationCanceledException"> ロードがキャンセルされた場合に発生します。 </exception>
        /// <exception cref="InvalidOperationException"> アセットのロードに失敗した場合に発生します。 </exception>
        public static async Task<TAsset> LoadAssetAsync<TAsset>(
            this string key,
            Object context,
            CancellationToken cancellationToken)
            where TAsset : class
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Addressables キーが未設定です。", nameof(key));
            }

            cancellationToken.ThrowIfCancellationRequested();

            HandleKey handleKey = new(GetContextId(context), key, typeof(TAsset));
            if (!_handleMap.TryGetValue(handleKey, out HandleEntry entry) || !entry.Handle.IsValid())
            {
                entry = new HandleEntry(UnityAddressables.LoadAssetAsync<TAsset>(key));
                _handleMap[handleKey] = entry;
            }

            entry.PendingCount++;
            AsyncOperationHandle<TAsset> handle = entry.Handle.Convert<TAsset>();
            try
            {
                TAsset asset = await WaitWithCancellationAsync(handle.Task, cancellationToken);
                if (handle.Status != AsyncOperationStatus.Succeeded || asset == null)
                {
                    throw new InvalidOperationException(
                        $"{typeof(TAsset).Name} のロードに失敗しました。Key={key}",
                        handle.OperationException);
                }

                entry.PendingCount--;
                entry.HasDelivered = true;
                return asset;
            }
            catch (OperationCanceledException)
            {
                entry.PendingCount--;
                ReleaseIfUnused(handleKey, entry);
                throw;
            }
            catch
            {
                // ロード自体の失敗は共有しているほかの利用者も同じ結果になるため、ハンドルを手放す。
                entry.PendingCount--;
                ReleaseEntry(handleKey, entry);
                throw;
            }
        }

        /// <summary>
        ///     ロード済みアセットを解放します。同じコンテキストとキーでロードした全ての型を解放します。
        /// </summary>
        /// <param name="key"> Addressables キーです。 </param>
        /// <param name="context"> ロード元のコンテキストです。 </param>
        public static void ReleaseLoadedAsset(this string key, Object context)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            EntityId contextId = GetContextId(context);
            List<HandleKey> targetKeys = null;
            foreach (HandleKey handleKey in _handleMap.Keys)
            {
                if (handleKey.ContextId == contextId && string.Equals(handleKey.Key, key, StringComparison.Ordinal))
                {
                    targetKeys ??= new List<HandleKey>();
                    targetKeys.Add(handleKey);
                }
            }

            if (targetKeys == null)
            {
                return;
            }

            for (int i = 0; i < targetKeys.Count; i++)
            {
                ReleaseEntry(targetKeys[i], _handleMap[targetKeys[i]]);
            }
        }

        private static readonly Dictionary<HandleKey, HandleEntry> _handleMap = new();

        /// <summary>
        ///     プレイ開始時に、前回のプレイで残ったハンドルの記録を消します。
        ///     <para> ドメインリロードを無効にしたエディタで、解放済みのハンドルを共有しないようにするため。 </para>
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHandleMap()
        {
            _handleMap.Clear();
        }

        /// <summary>
        ///     タスクの完了を待ちます。キャンセルされた場合は完了を待たずに中断します。
        /// </summary>
        /// <typeparam name="TResult"> 結果の型です。 </typeparam>
        /// <param name="task"> 待つタスクです。 </param>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> タスクの結果です。 </returns>
        private static async Task<TResult> WaitWithCancellationAsync<TResult>(
            Task<TResult> task,
            CancellationToken cancellationToken)
        {
            if (!cancellationToken.CanBeCanceled || task.IsCompleted)
            {
                TResult completedResult = await task;
                cancellationToken.ThrowIfCancellationRequested();
                return completedResult;
            }

            TaskCompletionSource<bool> cancellationSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
            using (cancellationToken.Register(() => cancellationSource.TrySetResult(true)))
            {
                Task finished = await Task.WhenAny(task, cancellationSource.Task);
                if (finished != task)
                {
                    throw new OperationCanceledException(cancellationToken);
                }
            }

            TResult result = await task;
            cancellationToken.ThrowIfCancellationRequested();
            return result;
        }

        /// <summary>
        ///     キャンセルで抜けた後、まだ誰にも渡していないハンドルなら解放します。
        ///     ロード中の場合は、完了してから解放します。
        /// </summary>
        /// <param name="handleKey"> ハンドルの組です。 </param>
        /// <param name="entry"> ハンドルの記録です。 </param>
        private static void ReleaseIfUnused(HandleKey handleKey, HandleEntry entry)
        {
            if (entry.PendingCount > 0 || entry.HasDelivered)
            {
                return;
            }

            if (entry.Handle.IsDone)
            {
                ReleaseEntry(handleKey, entry);
                return;
            }

            entry.Handle.Completed += _ =>
            {
                // 完了までの間にほかの呼び出し元が同じハンドルを待ち始めた場合は、そちらに任せる。
                if (entry.PendingCount > 0 || entry.HasDelivered)
                {
                    return;
                }

                ReleaseEntry(handleKey, entry);
            };
        }

        /// <summary>
        ///     ハンドルを解放し、記録から外します。記録が別のハンドルに差し替わっている場合は記録を残します。
        /// </summary>
        /// <param name="handleKey"> ハンドルの組です。 </param>
        /// <param name="entry"> ハンドルの記録です。 </param>
        private static void ReleaseEntry(HandleKey handleKey, HandleEntry entry)
        {
            if (entry.IsReleased)
            {
                return;
            }

            entry.IsReleased = true;
            if (entry.Handle.IsValid())
            {
                UnityAddressables.Release(entry.Handle);
            }

            if (_handleMap.TryGetValue(handleKey, out HandleEntry registered) && ReferenceEquals(registered, entry))
            {
                _handleMap.Remove(handleKey);
            }
        }

        /// <summary>
        ///     コンテキスト識別子を返します。
        /// </summary>
        /// <param name="context"> ロード元のコンテキストです。 </param>
        /// <returns> コンテキスト識別子です。 </returns>
        private static EntityId GetContextId(Object context)
        {
            return context == null ? EntityId.None : context.GetEntityId();
        }

        /// <summary>
        ///     ハンドルを共有する単位（コンテキスト・キー・アセット型）です。
        /// </summary>
        private readonly struct HandleKey : IEquatable<HandleKey>
        {
            /// <summary>
            ///     共有単位を初期化します。
            /// </summary>
            /// <param name="contextId"> コンテキスト識別子です。 </param>
            /// <param name="key"> Addressables キーです。 </param>
            /// <param name="assetType"> アセット型です。 </param>
            public HandleKey(EntityId contextId, string key, Type assetType)
            {
                ContextId = contextId;
                Key = key;
                AssetType = assetType;
            }

            /// <summary> コンテキスト識別子です。 </summary>
            public EntityId ContextId { get; }

            /// <summary> Addressables キーです。 </summary>
            public string Key { get; }

            /// <summary> アセット型です。 </summary>
            public Type AssetType { get; }

            /// <summary>
            ///     等値比較を行います。
            /// </summary>
            /// <param name="other"> 比較対象です。 </param>
            /// <returns> 等しい場合はtrue。 </returns>
            public bool Equals(HandleKey other)
            {
                return ContextId == other.ContextId
                    && string.Equals(Key, other.Key, StringComparison.Ordinal)
                    && AssetType == other.AssetType;
            }

            /// <summary>
            ///     等値比較を行います。
            /// </summary>
            /// <param name="obj"> 比較対象です。 </param>
            /// <returns> 等しい場合はtrue。 </returns>
            public override bool Equals(object obj)
            {
                return obj is HandleKey other && Equals(other);
            }

            /// <summary>
            ///     ハッシュコードを返します。
            /// </summary>
            /// <returns> ハッシュコードです。 </returns>
            public override int GetHashCode()
            {
                return HashCode.Combine(ContextId, StringComparer.Ordinal.GetHashCode(Key ?? string.Empty), AssetType);
            }
        }

        /// <summary>
        ///     共有中のハンドルと、その利用状況の記録です。
        /// </summary>
        private sealed class HandleEntry
        {
            /// <summary>
            ///     記録を初期化します。
            /// </summary>
            /// <param name="handle"> ロード中またはロード済みのハンドルです。 </param>
            public HandleEntry(AsyncOperationHandle handle)
            {
                Handle = handle;
            }

            /// <summary> ロード中またはロード済みのハンドルです。 </summary>
            public AsyncOperationHandle Handle { get; }

            /// <summary> 完了を待っている呼び出しの数です。 </summary>
            internal int PendingCount { get; set; }

            /// <summary> 一度でも呼び出し元へアセットを渡した場合はtrue。以後は明示的な解放まで持ち続けます。 </summary>
            internal bool HasDelivered { get; set; }

            /// <summary> 解放済みの場合はtrue。 </summary>
            internal bool IsReleased { get; set; }
        }
    }
}
