using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Composition.InGame.Enemy;
using KillChord.Runtime.View.InGame.Character;
using KillChord.Runtime.View.InGame.Enemy;
using System;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Enemy.Boss
{
    /// <summary>
    ///     ボスモジュールの公開物を保持するContainerです。
    /// </summary>
    public sealed class BossModuleContainer
    {
        /// <summary>
        ///     Containerを生成します。
        /// </summary>
        /// <param name="bossObject"> ボスのGameObjectです。 </param>
        /// <param name="lifeCycle"> ボスのライフサイクルです。 </param>
        /// <param name="wasInitiallyActive"> シーンロード時点で有効化されていたかどうかです。 </param>
        /// <param name="initializeBoss"> ボスを初期化する処理です。成功した場合はtrueを返します。 </param>
        public BossModuleContainer(
            GameObject bossObject,
            BossLifeCycle lifeCycle,
            bool wasInitiallyActive,
            Func<TargetSystemController, EnemyPools, DamageNumberPoolView, ReusableParticleSystemView, bool> initializeBoss)
        {
            BossObject = bossObject;
            LifeCycle = lifeCycle;
            WasInitiallyActive = wasInitiallyActive;
            _initializeBoss = initializeBoss;
        }

        /// <summary> ボスのGameObjectです。 </summary>
        public GameObject BossObject { get; }

        /// <summary> ボスのライフサイクルです。 </summary>
        public BossLifeCycle LifeCycle { get; }

        /// <summary> シーンロード時点で有効化されていたかどうかです。 </summary>
        public bool WasInitiallyActive { get; }

        /// <summary>
        ///     ボスを初期化します。
        /// </summary>
        /// <param name="targetingSystem"> ターゲット制御です。 </param>
        /// <param name="enemyPools"> 敵プールです。 </param>
        /// <param name="damageNumberPoolView"> ダメージ数値プールViewです。 </param>
        /// <param name="damageEffectView"> ダメージエフェクトViewです。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public bool InitializeBoss(
            TargetSystemController targetingSystem,
            EnemyPools enemyPools,
            DamageNumberPoolView damageNumberPoolView,
            ReusableParticleSystemView damageEffectView)
        {
            if (_initializeBoss == null)
            {
                return false;
            }

            return _initializeBoss.Invoke(targetingSystem, enemyPools, damageNumberPoolView, damageEffectView);
        }

        private readonly Func<TargetSystemController, EnemyPools, DamageNumberPoolView, ReusableParticleSystemView, bool> _initializeBoss;
    }
}
