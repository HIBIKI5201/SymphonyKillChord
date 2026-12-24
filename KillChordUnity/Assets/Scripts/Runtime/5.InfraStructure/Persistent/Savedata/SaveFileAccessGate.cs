using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     同じセーブファイルへの読み書きが重ならないよう、ファイルごとに順番に実行する。
    ///     後から頼まれた書き込みが先に終わっていた場合、古い内容の書き込みは行わない。
    /// </summary>
    [NoAutoStaticsCleanup]
    public static partial class SaveFileAccessGate
    {
        /// <summary>
        ///     一時ファイルへ書いてから、1つ前のファイルを予備に残して置き換える。
        /// </summary>
        /// <param name="filePath"> 保存先のパス。 </param>
        /// <param name="backupPath"> 1つ前のファイルを残すパス。 </param>
        /// <param name="bytes"> 保存する内容。 </param>
        /// <param name="token"> キャンセルトークン。一時ファイルを書き終えた後は、置き換えまで中断しない。 </param>
        /// <returns> 書き込んだ場合はtrue。より新しい内容が保存済みで、書き込まなかった場合はfalse。 </returns>
        public static async Task<bool> WriteAsync(
            string filePath,
            string backupPath,
            byte[] bytes,
            CancellationToken token)
        {
            Gate gate = GetGate(filePath);
            // 待つ前に番号を取り、頼まれた順番を残す。
            long ticket = Interlocked.Increment(ref gate.LastIssuedTicket);
            await gate.Semaphore.WaitAsync(token);
            try
            {
                if (ticket < gate.LastCompletedTicket)
                {
                    return false;
                }

                string tempPath = filePath + TEMP_SUFFIX;
                await File.WriteAllBytesAsync(tempPath, bytes, token);

                // 削除してから移動すると、その間に異常終了した場合セーブデータが失われる。
                // 既存ファイルがある場合は原子的に置換し、置き換える前のファイルを予備として残す。
                if (File.Exists(filePath))
                {
                    File.Replace(tempPath, filePath, backupPath);
                }
                else
                {
                    File.Move(tempPath, filePath);
                }

                gate.LastCompletedTicket = ticket;
                return true;
            }
            finally
            {
                gate.Semaphore.Release();
            }
        }

        /// <summary>
        ///     書き込みと重ならないようにファイルを読む。
        /// </summary>
        /// <param name="filePath"> 対象のセーブファイルのパス。 </param>
        /// <param name="readAsync"> 順番が来たら実行する読み込み処理。 </param>
        /// <param name="token"> キャンセルトークン。 </param>
        /// <typeparam name="T"> 読み込み結果の型。 </typeparam>
        /// <returns> 読み込み結果。 </returns>
        public static async Task<T> ReadAsync<T>(string filePath, Func<Task<T>> readAsync, CancellationToken token)
        {
            Gate gate = GetGate(filePath);
            await gate.Semaphore.WaitAsync(token);
            try
            {
                return await readAsync();
            }
            finally
            {
                gate.Semaphore.Release();
            }
        }

        /// <summary>
        ///     書き込みと重ならないようにファイルを削除する。削除より前に頼まれた書き込みは、後から実行されても行わない。
        /// </summary>
        /// <param name="filePath"> 対象のセーブファイルのパス。 </param>
        /// <param name="delete"> 順番が来たら実行する削除処理。 </param>
        /// <param name="token"> キャンセルトークン。 </param>
        public static async Task DeleteAsync(string filePath, Action delete, CancellationToken token)
        {
            Gate gate = GetGate(filePath);
            long ticket = Interlocked.Increment(ref gate.LastIssuedTicket);
            await gate.Semaphore.WaitAsync(token);
            try
            {
                // 削除より後に頼まれた保存が済んでいれば、その内容を消さない。
                if (ticket < gate.LastCompletedTicket)
                {
                    return;
                }

                delete();
                gate.LastCompletedTicket = ticket;
            }
            finally
            {
                gate.Semaphore.Release();
            }
        }

        private const string TEMP_SUFFIX = ".tmp";

        /// <summary> ファイルのパスごとの排他。ローダーが複数作られても同じ排他を使うため、静的に持つ。 </summary>
        private static readonly Dictionary<string, Gate> GATES = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        ///     指定したファイルの排他を取得する。無ければ作る。
        /// </summary>
        /// <param name="filePath"> 対象のセーブファイルのパス。 </param>
        /// <returns> ファイルごとの排他。 </returns>
        private static Gate GetGate(string filePath)
        {
            lock (GATES)
            {
                if (!GATES.TryGetValue(filePath, out Gate gate))
                {
                    gate = new Gate();
                    GATES.Add(filePath, gate);
                }

                return gate;
            }
        }

        /// <summary>
        ///     1つのファイルの排他と、書き込みの順番。
        /// </summary>
        private sealed class Gate
        {
            /// <summary> 同時に1つだけ実行するための排他。 </summary>
            public readonly SemaphoreSlim Semaphore = new(1, 1);

            /// <summary> 最後に渡した順番の番号。 </summary>
            public long LastIssuedTicket;

            /// <summary> 最後に終えた書き込みか削除の番号。排他の中でだけ読み書きする。 </summary>
            public long LastCompletedTicket;
        }
    }
}
