using KillChord.Runtime.Adaptor.InGame.Enemy;
using System;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Enemy
{
    /// <summary>
    ///     砲弾を生成するクラス。
    /// </summary>
    [AddComponentMenu("KillChord/View/Enemy/ShellSpawner")]
    public class ShellSpawner : MonoBehaviour, IShellSpawner
    {
        /// <summary>
        ///     初期化処理。
        /// </summary>
        /// <param name="shellPool"></param>
        public void Initialize(IShellPool shellPool)
        {
            if (shellPool == null)
            {
                throw new ArgumentNullException(nameof(shellPool), "砲弾Object PoolがNULLです。");
            }
            _shellPool = shellPool;
        }
        /// <summary>
        ///     砲弾を生成する。
        /// </summary>
        /// <param name="enemyBattleState"> 砲弾を撃つ敵の戦闘状態。 </param>
        /// <param name="shotIndex"> この砲弾が使う着弾タイミングの番号。範囲外の場合は既定タイミング。 </param>
        public void SpawnShell(EnemyBattleState enemyBattleState, int shotIndex)
        {
            if (_shellPool == null)
            {
                throw new InvalidOperationException("砲弾Object PoolがNULLです。");
            }
            IShellLifeCycle shell = _shellPool.GetShell();
            shell.Activate(enemyBattleState, shotIndex);
        }

        private IShellPool _shellPool;
    }
}
