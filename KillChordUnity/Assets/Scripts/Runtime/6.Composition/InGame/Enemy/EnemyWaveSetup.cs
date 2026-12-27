using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using KillChord.Runtime.Domain.InGame.Stage;
using KillChord.Runtime.InfraStructure.InGame.Enemy;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Composition.InGame.Enemy
{
    /// <summary>
    ///     今回のステージの敵Waveを決め、Waveから分かる準備（ボスの有無・プールの事前生成）を行う静的クラスです。
    /// </summary>
    public static class EnemyWaveSetup
    {
        /// <summary>
        ///     ステージの敵Waveと演出の一覧を作ります。差し替えがあれば、Waveだけを差し替えます。
        /// </summary>
        /// <param name="repository"> 敵Wave定義のリポジトリです。 </param>
        /// <param name="enemyWaveDefinitionId"> ステージの敵Wave定義のIDです。 </param>
        /// <param name="enemyWavesOverride"> 敵Waveの差し替えです。差し替えない場合はnullです。 </param>
        /// <param name="enemyWaves"> 今回のプレイで使う敵Waveです。 </param>
        /// <param name="stageEffectCatalog"> ステージの演出の一覧です。 </param>
        /// <returns> ステージの定義が見つかった場合はtrue。 </returns>
        public static bool TryCreateEnemyWaves(
            EnemyWaveDefinitionRepository repository,
            EnemyWaveDefinitionId enemyWaveDefinitionId,
            IEnemyWavesOverride enemyWavesOverride,
            out EnemyWaves enemyWaves,
            out IReadOnlyDictionary<int, IStageEffectDefinition> stageEffectCatalog)
        {
            stageEffectCatalog = null;
            if (!repository.TryCreateEnemyWaves(enemyWaveDefinitionId, out enemyWaves)
                || !repository.TryCreateStageEffectCatalog(enemyWaveDefinitionId, out stageEffectCatalog))
            {
                return false;
            }

            // 差し替えがあれば、ステージのWaveの代わりに使う。演出の一覧はステージのものを使う。
            EnemyWaves overriddenWaves = enemyWavesOverride?.CreateEnemyWaves();
            if (overriddenWaves != null)
            {
                enemyWaves = overriddenWaves;
            }

            return true;
        }

        /// <summary>
        ///     敵Waveにボスの敵定義があるかを調べます。
        /// </summary>
        /// <param name="enemyWaves"> 調べる敵Waveです。 </param>
        /// <param name="enemyDefinitionRepository"> 個別の敵定義のリポジトリです。 </param>
        /// <returns> ボスがいる場合はtrue。 </returns>
        public static bool ContainsBoss(EnemyWaves enemyWaves, EnemyDefinitionRepository enemyDefinitionRepository)
        {
            IReadOnlyList<EnemyDefinitionId> enemyDefinitionIds = enemyWaves.GetAllEnemyDefinitionIds();
            for (int i = 0; i < enemyDefinitionIds.Count; i++)
            {
                if (enemyDefinitionRepository.TryGetDefinition(enemyDefinitionIds[i], out EnemyDefinitionAsset definition)
                    && definition.EnemyType == EnemyType.Boss)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     敵Waveに登場する敵定義を対象に、敵プールと砲弾プールを事前生成します。
        ///     <para> 敵は1回のWaveで出る最大数まで作り、Waveの開始時に生成が起きないようにします。 </para>
        /// </summary>
        /// <param name="enemyWaves"> 対象の敵Waveです。 </param>
        /// <param name="enemyDefinitionRepository"> 個別の敵定義のリポジトリです。 </param>
        /// <param name="enemyPools"> 事前生成する敵プールです。 </param>
        public static void PrewarmPools(
            EnemyWaves enemyWaves,
            EnemyDefinitionRepository enemyDefinitionRepository,
            EnemyPools enemyPools)
        {
            if (enemyWaves == null || enemyDefinitionRepository == null || enemyPools == null)
            {
                return;
            }

            int shellCount = 0;
            IReadOnlyList<EnemyDefinitionId> enemyDefinitionIds = enemyWaves.GetAllEnemyDefinitionIds();
            for (int i = 0; i < enemyDefinitionIds.Count; i++)
            {
                EnemyDefinitionId id = enemyDefinitionIds[i];
                if (!enemyDefinitionRepository.TryGetDefinition(id, out EnemyDefinitionAsset definition))
                {
                    continue;
                }

                // プールの上限を超えた分は返却時に破棄されるため、上限までにとどめる。
                int maxPoolSize = Math.Max(definition.DefaultPoolSize, definition.MaxPoolSize);
                int prewarmCount = Math.Min(
                    Math.Max(definition.DefaultPoolSize, enemyWaves.GetMaxSpawnCountPerWave(id)),
                    maxPoolSize);
                enemyPools.PrewarmEnemy(id, prewarmCount);

                if (definition.EnemyType == EnemyType.Artillery)
                {
                    // 砲兵は1回の攻撃で、着弾タイミングの数だけ砲弾を撃つ。
                    int shellCountPerAttack = Math.Max(1, definition.ShellDetonateMusicSpecs.Count);
                    shellCount += prewarmCount * shellCountPerAttack;
                }
            }

            // 砲弾はすべての砲兵が1回ずつ攻撃する分を用意する。
            enemyPools.PrewarmShells(shellCount);
        }

        /// <summary>
        ///     敵Waveの開始・全滅通知を結合するMissionの目標シーケンスを取得します。
        /// </summary>
        /// <param name="missionRuntimeService"> Missionのランタイムサービスです。 </param>
        /// <param name="objectiveSequence"> Missionの目標シーケンスです。 </param>
        /// <returns> Missionの目標シーケンスを取得できた場合はtrueです。 </returns>
        public static bool TryResolveMissionWaveSequence(
            out MissionRuntimeService missionRuntimeService,
            out ObjectiveSequenceClearCondition objectiveSequence)
        {
            MissionModuleContainer missionModuleContainer =
                ServiceLookup.GetOrNull<MissionModuleContainer>();
            missionRuntimeService = missionModuleContainer?.MissionRuntimeService;
            objectiveSequence = missionRuntimeService?.MissionDefinition.ClearCondition;
            return objectiveSequence != null;
        }
    }
}
