using Cysharp.Threading.Tasks;
using KillChord.Runtime.Domain.Persistent.Savedata;
using SymphonyFramework.ManuscriptModule;
using System;
using System.Threading;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     Manuscript のキャッシュにあるセーブデータを、保存用の型を見せずに <see cref="SaveData"/> で読み書きする窓口。
    /// </summary>
    public static class SaveDataManuscript
    {
        /// <summary>
        ///     保存済みのセーブデータがあるか確認する。
        /// </summary>
        /// <returns> 保存済みのデータがある場合はtrue。 </returns>
        public static bool Exists()
        {
            return Manuscript.Exists<SaveDataContent>();
        }

        /// <summary>
        ///     セーブデータを読み込み済みか確認する。
        /// </summary>
        /// <returns> 読み込み済みの場合はtrue。 </returns>
        public static bool IsLoaded()
        {
            return Manuscript.IsLoaded<SaveDataContent>();
        }

        /// <summary>
        ///     読み込み済みのセーブデータを取得する。
        /// </summary>
        /// <returns> セーブデータ。 </returns>
        /// <exception cref="InvalidOperationException"> まだ読み込んでいない場合。 </exception>
        public static SaveData Get()
        {
            return Manuscript.Get<SaveDataContent>().Data;
        }

        /// <summary>
        ///     セーブデータを読み込む。保存済みのデータが無い場合は既定値になる。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> セーブデータ。 </returns>
        public static async UniTask<SaveData> LoadAsync(CancellationToken cancellationToken = default)
        {
            SaveDataContent content = await Manuscript.LoadAsync<SaveDataContent>(cancellationToken);
            return content.Data;
        }

        /// <summary>
        ///     キャッシュにあるセーブデータを保存する。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        public static async UniTask SaveAsync(CancellationToken cancellationToken = default)
        {
            await Manuscript.SaveAsync<SaveDataContent>(cancellationToken);
        }

        /// <summary>
        ///     保存済みのセーブデータを削除し、キャッシュを既定値へ戻す。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        public static async UniTask DeleteAsync(CancellationToken cancellationToken = default)
        {
            await Manuscript.DeleteAsync<SaveDataContent>(cancellationToken);
        }
    }
}
