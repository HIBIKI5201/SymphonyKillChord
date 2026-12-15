
using KillChord.Runtime.Domain.InGame.Battle;

namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     砲弾のライフサイクルを管理するインターフェース。
    /// </summary>
    public interface IShellLifeCycle
    {
        /// <summary>
        ///     有効化処理。
        /// </summary>
        /// <param name="enemyBattleState"> 砲弾を撃つ敵の戦闘状態です。 </param>
        /// <param name="shotIndex">
        ///     EnemyBattleState.ShellDetonateSpecs のうち、この砲弾が使う着弾タイミングの番号です。
        ///     範囲外の場合は砲弾側の既定タイミングを使います。
        /// </param>
        public void Activate(EnemyBattleState enemyBattleState, int shotIndex);
    }
}
