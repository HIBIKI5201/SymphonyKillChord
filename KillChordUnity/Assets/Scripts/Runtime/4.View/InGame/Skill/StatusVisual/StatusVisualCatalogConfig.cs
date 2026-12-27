using KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual;
using System;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     スキルの効果が続いている間の表示の種類と、プレハブの対応だけを保持するConfig。
    /// </summary>
    [CreateAssetMenu(
        fileName = "StatusVisualCatalogConfig",
        menuName = "KillChord/View/Skill/Status Visual Catalog")]
    public sealed class StatusVisualCatalogConfig : ScriptableObject
    {
        /// <summary>
        ///     指定した種類のプレハブを取得する。
        /// </summary>
        /// <param name="type"> 表示の種類。 </param>
        /// <param name="prefab"> 取得したプレハブ。 </param>
        /// <returns> プレハブが設定されている場合はtrue。 </returns>
        public bool TryGetPrefab(StatusVisualType type, out StatusVisualInstance prefab)
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Type == type)
                {
                    prefab = _entries[i].Prefab;
                    return prefab != null;
                }
            }

            prefab = null;
            return false;
        }

        [SerializeField, Tooltip("表示の種類とプレハブの対応表です。")]
        private StatusVisualEntry[] _entries = Array.Empty<StatusVisualEntry>();

        /// <summary>
        ///     表示1種類分の対応を保持するクラス。
        /// </summary>
        [Serializable]
        private sealed class StatusVisualEntry
        {
            /// <summary> 表示の種類。 </summary>
            public StatusVisualType Type => _type;

            /// <summary> 表示のプレハブ。 </summary>
            public StatusVisualInstance Prefab => _prefab;

            [SerializeField, Tooltip("表示の種類です。")]
            private StatusVisualType _type;

            [SerializeField, Tooltip("表示のプレハブです。")]
            private StatusVisualInstance _prefab;
        }
    }
}
