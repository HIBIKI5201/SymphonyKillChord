using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Stage;
using System.Collections.Generic;

namespace KillChord.Runtime.Composition.InGame.Enemy
{
    /// <summary>
    ///     敵モジュールの公開物を保持するContainerです。
    /// </summary>
    public sealed class EnemyModuleContainer
    {
        /// <summary>
        ///     Containerを生成します。
        /// </summary>
        /// <param name="enemyWaveSpawnerState"> 敵ウェーブ状態です。 </param>
        public EnemyModuleContainer(EnemyWaveSpawnerState enemyWaveSpawnerState)
        {
            EnemyWaveSpawnerState = enemyWaveSpawnerState;
        }

        /// <summary> 敵ウェーブ状態です。 </summary>
        public EnemyWaveSpawnerState EnemyWaveSpawnerState { get; }

        /// <summary> 敵ウェーブ制御です。 </summary>
        public EnemyWaveSpawnerController EnemyWaveSpawnerController { get; private set; }

        /// <summary> 互換用のステージ演出定義カタログです。 </summary>
        public IReadOnlyDictionary<int, IStageEffectDefinition> StageEffectCatalog { get; private set; }

        /// <summary> 敵AIを管理するクラスです。 </summary>
        public EnemyAIControllerRegistry EnemyBattleAIRegistry { get; private set; }

        /// <summary> 敵の無敵状態を管理するクラスです。 </summary>
        public EnemyInvincibilityRegistry EnemyInvincibilityRegistry { get; private set; }

        /// <summary>
        ///     他モジュールへ公開する敵ウェーブ制御を設定します。
        /// </summary>
        /// <param name="enemyWaveSpawnerController"> 公開する敵ウェーブ制御です。 </param>
        public void SetEnemyWaveSpawnerController(EnemyWaveSpawnerController enemyWaveSpawnerController)
        {
            EnemyWaveSpawnerController = enemyWaveSpawnerController;
        }

        /// <summary>
        ///     公開済みの敵ウェーブ制御を解除します。
        /// </summary>
        public void ClearEnemyWaveSpawnerController()
        {
            EnemyWaveSpawnerController = null;
        }

        /// <summary>
        ///     他モジュールへ公開する互換用のステージ演出定義カタログを設定します。
        /// </summary>
        /// <param name="stageEffectCatalog"> 公開するステージ演出定義カタログです。 </param>
        public void SetStageEffectCatalog(IReadOnlyDictionary<int, IStageEffectDefinition> stageEffectCatalog)
        {
            StageEffectCatalog = stageEffectCatalog;
        }

        /// <summary>
        ///     他モジュールへ公開する敵AI管理クラスを設定します。
        /// </summary>
        /// <param name="enemyBattleAIRegistry"> 公開する敵AI管理クラスです。 </param>
        public void SetEnemyBattleAIRegistry(EnemyAIControllerRegistry enemyBattleAIRegistry)
        {
            EnemyBattleAIRegistry = enemyBattleAIRegistry;
        }

        /// <summary>
        ///     他モジュールへ公開する敵の無敵状態管理クラスを設定します。
        /// </summary>
        /// <param name="enemyInvincibilityRegistry"> 公開する敵の無敵状態管理クラスです。 </param>
        public void SetEnemyInvincibilityRegistry(EnemyInvincibilityRegistry enemyInvincibilityRegistry)
        {
            EnemyInvincibilityRegistry = enemyInvincibilityRegistry;
        }
    }
}
