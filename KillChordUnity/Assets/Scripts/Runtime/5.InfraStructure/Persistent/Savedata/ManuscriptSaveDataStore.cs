using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.Utility.Diagnostics;
using SymphonyFramework.ManuscriptModule;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     Manuscript（SymphonyFramework の保存基盤）でセーブデータを読み書きする <see cref="ISaveDataStore"/> の実装。
    ///     <para>
    ///         Manuscript はプロセスで1つのキャッシュを共有するため、更新の順番待ちもインスタンス間で共有する。
    ///         保存に失敗した場合は、キャッシュのセーブデータを変更前の内容へ戻す。
    ///     </para>
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed partial class ManuscriptSaveDataStore : ISaveDataStore
    {
        /// <summary>
        ///     セーブデータを読み込む。読み込み済みの場合はキャッシュを返す。
        ///     <para>
        ///         まだ読み込んでいない場合は、読み込み直後に旧IDの移行を行う。移行が発生した場合は移行後の内容を保存する。
        ///     </para>
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> セーブデータ。 </returns>
        public async ValueTask<SaveData> LoadAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Manuscript.IsLoaded<SaveData>())
            {
                return Manuscript.Get<SaveData>();
            }

            SaveData saveData = await Manuscript.LoadAsync<SaveData>(cancellationToken);

            if (LegacyDataIdMigration.TryMigrate(saveData))
            {
                // 変更後はキャンセルを受け付けず、保存まで終える。途中で止めると変更だけがキャッシュに残るため。
                await Manuscript.SaveAsync<SaveData>();
                DevLog.Log($"[{nameof(ManuscriptSaveDataStore)}] 旧IDを統一IDへ移行しました。");
            }

            return saveData;
        }

        /// <summary>
        ///     セーブデータを変更して保存する。ほかの更新とは順番に実行する。
        /// </summary>
        /// <param name="update"> セーブデータを変更する処理。保存が必要な場合はtrueを返す。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 保存した場合はtrue。 </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="update"/> がnullの場合。 </exception>
        public async ValueTask<bool> UpdateAsync(
            Func<SaveData, bool> update,
            CancellationToken cancellationToken = default)
        {
            if (update == null)
            {
                throw new ArgumentNullException(nameof(update));
            }

            SemaphoreSlim gate = _updateGate;
            await gate.WaitAsync(cancellationToken);
            try
            {
                SaveData saveData = await LoadAsync(cancellationToken);
                SaveDataSnapshot snapshot = SaveDataSnapshot.Capture(saveData);
                try
                {
                    if (!update(saveData))
                    {
                        return false;
                    }

                    // 変更後はキャンセルを受け付けず、保存まで終える。途中で止めると変更だけがキャッシュに残るため。
                    await Manuscript.SaveAsync<SaveData>();
                    return true;
                }
                catch
                {
                    // Manuscript が返すキャッシュ参照を、変更前の状態へ戻す。
                    snapshot.Restore(saveData);
                    throw;
                }
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>
        ///     保存済みのセーブデータを削除する。実行中の更新が終わるまで待つ。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        public async ValueTask DeleteAsync(CancellationToken cancellationToken = default)
        {
            SemaphoreSlim gate = _updateGate;
            await gate.WaitAsync(cancellationToken);
            try
            {
                await Manuscript.DeleteAsync<SaveData>(cancellationToken);
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>
        ///     更新の順番待ち。Manuscript のキャッシュと同じくプロセスで1つだけ持つ。
        ///     <para> ドメインリロードを無効にしたエディタで、前回のプレイで解放されなかった待ちを持ち越さないよう、プレイ開始時に作り直す。 </para>
        /// </summary>
        private static SemaphoreSlim _updateGate = new(1, 1);

        /// <summary>
        ///     プレイ開始時に更新の順番待ちを作り直す。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetUpdateGate()
        {
            _updateGate = new SemaphoreSlim(1, 1);
        }
    }
}
