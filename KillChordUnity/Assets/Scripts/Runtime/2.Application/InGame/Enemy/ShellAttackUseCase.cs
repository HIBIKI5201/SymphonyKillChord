using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Utility.Diagnostics;
using UnityEngine;

namespace KillChord.Runtime.Application.InGame.Enemy
{
    /// <summary>
    ///     砲弾の攻撃処理を行う。
    /// </summary>
    public class ShellAttackUseCase
    {
        /// <summary>
        ///     砲弾の攻撃処理を生成する。
        /// </summary>
        /// <param name="justDodgeJudge"> 攻撃が外れたときのジャスト回避の判定。nullなら判定しない。 </param>
        public ShellAttackUseCase(JustDodgeJudge justDodgeJudge = null)
        {
            _justDodgeJudge = justDodgeJudge;
        }

        /// <summary>
        ///     砲弾の攻撃処理を行う。
        /// </summary>
        /// <param name="attackDefinition"></param>
        /// <param name="attacker"></param>
        /// <param name="defender"></param>
        public void ExecuteAttack(AttackDefinition attackDefinition, IAttacker attacker, IDefender defender)
        {
            AttackResult attackResult = AttackExecutor.Execute(
                attackDefinition, attacker, defender, false, attacker.BaseDamage);
            DevLog.Log($"[ShellAttackUseCase] ExecuteAttack 完了 Damage={attackResult.FinalDamage.Value}");
        }

        /// <summary>
        ///     爆発が当たらなかったときに、回避で範囲の外へ出ていればジャスト回避にする。
        /// </summary>
        /// <param name="attacker"> 砲弾を撃った敵。 </param>
        /// <param name="targetExitTime"> 目標が爆発範囲を出た時刻（秒）。範囲に入っていなかった場合はnull。 </param>
        public void JudgeMissedAttack(IAttacker attacker, float? targetExitTime)
        {
            _justDodgeJudge?.TryNotifyJustDodge(attacker.BaseDamage, targetExitTime);
        }

        private readonly JustDodgeJudge _justDodgeJudge;
    }
}
