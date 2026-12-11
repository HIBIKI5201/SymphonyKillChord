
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
        public void Activate(EnemyBattleState enemyBattleState);
    }
}
