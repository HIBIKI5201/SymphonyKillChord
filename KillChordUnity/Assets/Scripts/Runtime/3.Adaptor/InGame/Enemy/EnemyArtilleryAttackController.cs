namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     砲兵の攻撃コントローラー。
    /// </summary>
    public class EnemyArtilleryAttackController : IEnemyAttackController
    {
        /// <summary>
        ///     砲弾の生成処理と戦闘状態を指定して生成する。
        /// </summary>
        public EnemyArtilleryAttackController(IShellSpawner shellSpawner, EnemyBattleState enemyBattleState)
        {
            _shellSpawner = shellSpawner;
            _enemyBattleState = enemyBattleState;
        }

        /// <summary>
        ///     攻撃を実行する。
        /// </summary>
        public void ExecuteAttack()
        {
            // 着弾タイミングの指定が無い敵は、砲弾側の既定タイミングで1発だけ撃つ。
            int shotCount = _enemyBattleState.ShellDetonateSpecs.Count;
            if (shotCount == 0)
            {
                _shellSpawner.SpawnShell(_enemyBattleState, DEFAULT_SHOT_INDEX);
                return;
            }

            for (int i = 0; i < shotCount; i++)
            {
                _shellSpawner.SpawnShell(_enemyBattleState, i);
            }
        }

        /// <summary> 既定タイミングで撃つときに渡す砲弾番号。 </summary>
        private const int DEFAULT_SHOT_INDEX = -1;

        private IShellSpawner _shellSpawner;
        private EnemyBattleState _enemyBattleState;
    }
}
