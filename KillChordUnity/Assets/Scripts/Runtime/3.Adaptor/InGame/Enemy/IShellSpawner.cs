namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     砲弾を生成するインタフェース。
    /// </summary>
    public interface IShellSpawner
    {
        /// <summary>
        ///     砲弾を生成する。
        /// </summary>
        /// <param name="enemyBattleState"> 砲弾を撃つ敵の戦闘状態。 </param>
        /// <param name="shotIndex">
        ///     EnemyBattleState.ShellDetonateSpecs のうち、この砲弾が使う着弾タイミングの番号。
        ///     範囲外（負の値など）の場合は砲弾側の既定タイミングを使う。
        /// </param>
        public void SpawnShell(EnemyBattleState enemyBattleState, int shotIndex);
    }
}
