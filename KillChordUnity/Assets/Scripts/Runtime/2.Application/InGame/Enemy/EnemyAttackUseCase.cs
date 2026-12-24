using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Utility.Diagnostics;
using UnityEngine;

namespace KillChord.Runtime.Application.InGame.Enemy
{
    /// <summary>
    ///     敵の攻撃を実行するユースケースクラス。
    /// </summary>
    public class EnemyAttackUseCase
    {
        /// <summary>
        ///     敵の攻撃を実行するユースケースクラスのインスタンスを生成する。
        /// </summary>
        /// <param name="raycastDectector"></param>
        /// <param name="justDodgeJudge"> 攻撃が外れたときのジャスト回避の判定。nullなら判定しない。 </param>
        public EnemyAttackUseCase(EnemyRaycastDetectService raycastDectector, JustDodgeJudge justDodgeJudge = null)
        {
            _raycastDetector = raycastDectector;
            _justDodgeJudge = justDodgeJudge;
        }

        /// <summary>
        ///     攻撃を実行する。
        /// </summary>
        /// <param name="attackDefinition"></param>
        /// <param name="attacker"></param>
        /// <param name="defender"></param>
        /// <returns></returns>
        public void ExecuteAttack(
            AttackDefinition attackDefinition,
            IAttacker attacker,
            IDefender defender
            )
        {
            if (attackDefinition == null)
            {
                Debug.LogError($"[{nameof(EnemyAttackUseCase)}] attackDefinition is null");
                return;
            }

            DevLog.Log($"[EnemyAttackUseCase] ExecuteAttack 開始 Attack={attackDefinition?.AttackName}");

            if (_raycastDetector.IsTargetHitByRaycast)
            {
                AttackResult result = AttackExecutor.Execute(
                    attackDefinition, attacker, defender, false, attacker.BaseDamage);
                DevLog.Log($"[EnemyAttackUseCase] ExecuteAttack 完了 Damage={result.FinalDamage.Value}");
            }
            else
            {
                // 回避で範囲の外へ出て外れた場合も、ジャスト回避の対象にする。
                _justDodgeJudge?.TryNotifyJustDodge(attacker.BaseDamage, _raycastDetector.TargetExitTime);
            }
        }
        private readonly EnemyRaycastDetectService _raycastDetector;
        private readonly JustDodgeJudge _justDodgeJudge;
    }
}
