using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     テスト用に、ファイルへ書かずにメモリ上でセーブデータを扱う <see cref="ISaveDataStore"/>。
    ///     <para> 更新は本物と同じく順番に実行し、保存の失敗と失敗時の巻き戻しを再現できる。 </para>
    /// </summary>
    public sealed class InMemorySaveDataStore : ISaveDataStore
    {
        /// <summary>
        ///     空のセーブデータで初期化します。
        /// </summary>
        public InMemorySaveDataStore()
        {
            _saveData = new SaveData();
        }

        /// <summary> メモリ上のセーブデータ。 </summary>
        public SaveData Current => _saveData;

        /// <summary> 保存に成功した回数。 </summary>
        public int SaveCount => _saveCount;

        /// <summary>
        ///     次の1回の保存を失敗させます。
        /// </summary>
        public void FailNextSave()
        {
            _isNextSaveFailing = true;
        }

        /// <summary>
        ///     セーブデータを返します。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> メモリ上のセーブデータ。 </returns>
        public ValueTask<SaveData> LoadAsync(CancellationToken cancellationToken = default)
        {
            return new ValueTask<SaveData>(_saveData);
        }

        /// <summary>
        ///     セーブデータを変更して保存します。失敗した場合は変更前の内容へ戻します。
        /// </summary>
        /// <param name="update"> セーブデータを変更する処理。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 保存した場合はtrue。 </returns>
        public async ValueTask<bool> UpdateAsync(
            Func<SaveData, bool> update,
            CancellationToken cancellationToken = default)
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                // 同時に呼ばれた更新が実際に重なる機会を作る。
                await Task.Yield();
                string beforeJson = JsonUtility.ToJson(_saveData);
                try
                {
                    if (!update(_saveData))
                    {
                        return false;
                    }

                    if (_isNextSaveFailing)
                    {
                        _isNextSaveFailing = false;
                        throw new IOException("テスト用の保存失敗です。");
                    }

                    _saveCount++;
                    return true;
                }
                catch
                {
                    JsonUtility.FromJsonOverwrite(beforeJson, _saveData);
                    throw;
                }
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>
        ///     セーブデータを空に戻します。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        public ValueTask DeleteAsync(CancellationToken cancellationToken = default)
        {
            _saveData = new SaveData();
            return default;
        }

        private readonly SemaphoreSlim _gate = new(1, 1);
        private SaveData _saveData;
        private int _saveCount;
        private bool _isNextSaveFailing;
    }
}
