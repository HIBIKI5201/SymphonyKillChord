using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.Persistent.Savedata
{
    /// <summary>
    ///     セーブデータの読み込み・更新・削除を行う窓口。
    ///     <para>
    ///         更新は1件ずつ順番に行い、変更と保存をひとまとまりで反映する。
    ///         保存に失敗した場合は、変更前の内容へ戻してから例外を投げる。
    ///     </para>
    /// </summary>
    public interface ISaveDataStore
    {
        /// <summary>
        ///     セーブデータを読み込む。読み込み済みの場合はその内容を返す。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> セーブデータ。 </returns>
        ValueTask<SaveData> LoadAsync(CancellationToken cancellationToken = default);

        /// <summary>
        ///     セーブデータを変更して保存する。
        ///     <para>
        ///         ほかの更新とは重ならないよう順番に実行する。
        ///         <paramref name="update"/> がfalseを返した場合は保存しない（変更はしない前提）。
        ///         <paramref name="update"/> または保存が失敗した場合は、変更前の内容へ戻して例外を投げる。
        ///     </para>
        /// </summary>
        /// <param name="update"> セーブデータを変更する処理。保存が必要な場合はtrueを返す。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 保存した場合はtrue。 </returns>
        ValueTask<bool> UpdateAsync(Func<SaveData, bool> update, CancellationToken cancellationToken = default);

        /// <summary>
        ///     保存済みのセーブデータを削除する。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        ValueTask DeleteAsync(CancellationToken cancellationToken = default);
    }
}
