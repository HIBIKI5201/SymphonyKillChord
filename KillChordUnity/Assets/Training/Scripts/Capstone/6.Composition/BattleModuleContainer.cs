using System;
using KillChord.Training.Capstone.Application;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     戦闘の処理をほかの Initializer へ見せる、読み取り専用の入れ物。
    ///     <para> Initializer 自身や Domain の状態は公開しない。 </para>
    /// </summary>
    public sealed class BattleModuleContainer
    {
        /// <summary>
        ///     公開するものを受け取る。以後は変更できない。
        /// </summary>
        /// <param name="queryService"> 戦闘の状態の取得。 </param>
        /// <param name="tickSystem"> 戦闘を進めるクラス。 </param>
        /// <param name="startBattleUseCase"> 戦闘を始める処理。 </param>
        /// <param name="spawnUnitUseCase"> ユニットを出す処理。 </param>
        /// <param name="updatePositionUseCase"> 位置を反映する処理。 </param>
        public BattleModuleContainer(
            BattleQueryService queryService,
            BattleTickSystem tickSystem,
            StartBattleUseCase startBattleUseCase,
            SpawnUnitUseCase spawnUnitUseCase,
            UpdateCharacterPositionUseCase updatePositionUseCase)
        {
            QueryService = queryService ?? throw new ArgumentNullException(nameof(queryService));
            TickSystem = tickSystem ?? throw new ArgumentNullException(nameof(tickSystem));
            StartBattleUseCase = startBattleUseCase ?? throw new ArgumentNullException(nameof(startBattleUseCase));
            SpawnUnitUseCase = spawnUnitUseCase ?? throw new ArgumentNullException(nameof(spawnUnitUseCase));
            UpdatePositionUseCase = updatePositionUseCase
                ?? throw new ArgumentNullException(nameof(updatePositionUseCase));
        }

        /// <summary> 戦闘の状態の取得。 </summary>
        public BattleQueryService QueryService { get; }

        /// <summary> 戦闘を進めるクラス。 </summary>
        public BattleTickSystem TickSystem { get; }

        /// <summary> 戦闘を始める処理。 </summary>
        public StartBattleUseCase StartBattleUseCase { get; }

        /// <summary> ユニットを出す処理。 </summary>
        public SpawnUnitUseCase SpawnUnitUseCase { get; }

        /// <summary> 位置を反映する処理。 </summary>
        public UpdateCharacterPositionUseCase UpdatePositionUseCase { get; }
    }
}
