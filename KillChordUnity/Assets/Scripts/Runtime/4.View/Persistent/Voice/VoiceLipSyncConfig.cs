using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Voice
{
    /// <summary>
    ///     VoiceのCueと口パクのアニメーションクリップの対応表。中身はエディタの一括ベイクで作る。
    /// </summary>
    [CreateAssetMenu(fileName = "VoiceLipSyncConfig", menuName = "KillChord/View/Voice Lip Sync Config")]
    public sealed class VoiceLipSyncConfig : ScriptableObject
    {
        /// <summary> 見つからなかったことを表す番号。 </summary>
        public const int NOT_FOUND_INDEX = -1;

        /// <summary> 波形ごとの対応一覧。 </summary>
        public IReadOnlyList<VoiceLipSyncEntry> Entries => _entries;

        /// <summary>
        ///     指定したCueの対応があるかを返す。
        /// </summary>
        /// <param name="cueName"> VoiceのCue名。 </param>
        /// <returns> 1つでも対応があればtrue。 </returns>
        public bool HasCue(string cueName)
        {
            foreach (VoiceLipSyncEntry entry in _entries)
            {
                if (string.Equals(entry.CueName, cueName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     鳴っている波形に対応する番号を返す。
        /// </summary>
        /// <param name="cueName"> VoiceのCue名。 </param>
        /// <param name="waveSampleCount"> 鳴っている波形の総サンプル数。まだ取得できない場合は0。 </param>
        /// <returns> Entriesの番号。波形をまだ決められない場合や対応が無い場合は NOT_FOUND_INDEX。 </returns>
        public int FindEntryIndex(string cueName, long waveSampleCount)
        {
            int foundIndex = NOT_FOUND_INDEX;
            int candidateCount = 0;
            long minDifference = long.MaxValue;

            for (int i = 0; i < _entries.Length; i++)
            {
                if (!string.Equals(_entries[i].CueName, cueName, StringComparison.Ordinal))
                {
                    continue;
                }

                // エンコードでサンプル数が少し変わっても選べるよう、最も近い波形を採る。
                candidateCount++;
                long difference = Math.Abs(_entries[i].WaveSampleCount - waveSampleCount);
                if (difference < minDifference)
                {
                    minDifference = difference;
                    foundIndex = i;
                }
            }

            // 候補が複数あるときは、サンプル数が分かるまで決めない。
            return candidateCount > 1 && waveSampleCount <= 0 ? NOT_FOUND_INDEX : foundIndex;
        }

        /// <summary>
        ///     対応一覧を差し替える。エディタの一括ベイクとテストから使う。
        /// </summary>
        /// <param name="entries"> 新しい対応一覧。 </param>
        public void SetEntries(VoiceLipSyncEntry[] entries)
        {
            _entries = entries ?? throw new ArgumentNullException(nameof(entries));
        }

        [SerializeField, Tooltip("波形ごとの対応一覧。手で編集せず、Tools/KillChord/Voice/Bake Lip Sync で作り直す。")]
        private VoiceLipSyncEntry[] _entries = Array.Empty<VoiceLipSyncEntry>();
    }
}
