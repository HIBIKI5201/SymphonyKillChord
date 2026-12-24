using System.Collections.Generic;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     ユニット（部隊）1種類分の内容。マスタデータから作り、戦闘中は変わらない。
    /// </summary>
    public readonly struct UnitSpec
    {
        /// <summary>
        ///     ユニットの内容を作成する。
        /// </summary>
        /// <param name="id"> ユニットのID。 </param>
        /// <param name="name"> カードに表示する名前。 </param>
        /// <param name="cost"> 出すときに使う兵力。 </param>
        /// <param name="members"> 含まれるミニオン。 </param>
        public UnitSpec(string id, string name, UnitCostValue cost, IReadOnlyList<UnitMemberSpec> members)
        {
            Id = id;
            Name = name;
            Cost = cost;
            Members = members;
        }

        /// <summary> ユニットのID。 </summary>
        public string Id { get; }

        /// <summary> カードに表示する名前。 </summary>
        public string Name { get; }

        /// <summary> 出すときに使う兵力。 </summary>
        public UnitCostValue Cost { get; }

        /// <summary> 含まれるミニオン。 </summary>
        public IReadOnlyList<UnitMemberSpec> Members { get; }
    }
}
