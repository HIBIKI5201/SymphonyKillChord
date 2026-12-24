using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Domain;
using UnityEngine;

namespace KillChord.Training.Capstone.Infrastructure
{
    /// <summary>
    ///     ユニットの一覧のマスタデータ。
    /// </summary>
    [CreateAssetMenu(
        fileName = nameof(UnitCatalogAsset),
        menuName = "KillChord/Training/Capstone/" + nameof(UnitCatalogAsset))]
    public sealed class UnitCatalogAsset : ScriptableObject
    {
        /// <summary>
        ///     Domain 層のユニットの一覧に変換する。
        /// </summary>
        /// <returns> ユニットの一覧。 </returns>
        public IReadOnlyList<UnitSpec> ToSpecs()
        {
            UnitSpec[] specs = new UnitSpec[_units.Length];
            for (int i = 0; i < _units.Length; i++)
            {
                specs[i] = _units[i].ToSpec();
            }

            return specs;
        }

        [SerializeField, Tooltip("ユニットの一覧。カードを並べる順に入れる。")]
        private UnitEntry[] _units = Array.Empty<UnitEntry>();

        /// <summary>
        ///     ユニット1種類分の入力欄。
        /// </summary>
        [Serializable]
        private sealed class UnitEntry
        {
            /// <summary>
            ///     Domain 層のユニットに変換する。
            /// </summary>
            /// <returns> ユニットの内容。 </returns>
            public UnitSpec ToSpec()
            {
                UnitMemberSpec[] members = new UnitMemberSpec[_members.Length];
                for (int i = 0; i < _members.Length; i++)
                {
                    members[i] = _members[i].ToSpec();
                }

                return new UnitSpec(_id, _displayName, new UnitCostValue(_cost), members);
            }

            [SerializeField, Tooltip("ユニットのID。カードにも同じ文字を設定する。")]
            private string _id = string.Empty;

            [SerializeField, Tooltip("カードに表示する名前。")]
            private string _displayName = string.Empty;

            [SerializeField, Min(0), Tooltip("出すときに使う兵力。")]
            private int _cost;

            [SerializeField, Tooltip("含まれるミニオン。")]
            private MemberEntry[] _members = Array.Empty<MemberEntry>();
        }

        /// <summary>
        ///     ユニットに含まれるミニオンの入力欄。
        /// </summary>
        [Serializable]
        private sealed class MemberEntry
        {
            /// <summary>
            ///     Domain 層の値に変換する。
            /// </summary>
            /// <returns> ミニオンの種類と人数。 </returns>
            public UnitMemberSpec ToSpec()
            {
                return new UnitMemberSpec(_kind, _count);
            }

            [SerializeField, Tooltip("ミニオンの種類。")]
            private CharacterKind _kind;

            [SerializeField, Min(0), Tooltip("人数。")]
            private int _count;
        }
    }
}
