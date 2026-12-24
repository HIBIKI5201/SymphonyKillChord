using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Infrastructure
{
    /// <summary>
    ///     ユニットのマスタデータをアセットから取得する。
    /// </summary>
    public sealed class MasterUnitRepository : IUnitMasterRepository
    {
        /// <summary>
        ///     アセットの内容を読み込む。
        /// </summary>
        /// <param name="catalog"> ユニットの一覧。 </param>
        public MasterUnitRepository(UnitCatalogAsset catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            // 戦闘中にアセットが変わっても影響しないように、最初に写し取る。
            Units = catalog.ToSpecs();
        }

        /// <inheritdoc />
        public IReadOnlyList<UnitSpec> Units { get; }

        /// <inheritdoc />
        public bool TryGet(string unitId, out UnitSpec unit)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                if (Units[i].Id == unitId)
                {
                    unit = Units[i];
                    return true;
                }
            }

            unit = default;
            return false;
        }
    }
}
