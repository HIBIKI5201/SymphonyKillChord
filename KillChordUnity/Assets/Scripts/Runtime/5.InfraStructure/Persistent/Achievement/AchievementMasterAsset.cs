using KillChord.Runtime.Domain.Persistent.Achievement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.Persistent.Achievement
{
    /// <summary>
    ///     すべての実績のマスターデータを保持するScriptableObject。
    /// </summary>
    [CreateAssetMenu(fileName = "AchievementMasterAsset", menuName = "KillChord/Persistent/AchievementMasterAsset")]
    public sealed class AchievementMasterAsset : ScriptableObject
    {
        /// <summary>
        ///     実績の定義の一覧を、入力された順に作る。
        /// </summary>
        /// <returns> 実績の定義の一覧。 </returns>
        public IReadOnlyList<AchievementDefinition> CreateDefinitions()
        {
            AchievementDefinition[] definitions = new AchievementDefinition[_entries.Length];
            for (int i = 0; i < _entries.Length; i++)
            {
                definitions[i] = _entries[i].CreateDefinition();
            }

            return definitions;
        }

        [SerializeField, Tooltip("実績の一覧。並び順はそのまま実績画面の並び順になる。")]
        private AchievementMasterEntry[] _entries = Array.Empty<AchievementMasterEntry>();
    }
}
