using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Utility.Diagnostics;
using UnityEngine;

namespace KillChord.Runtime.Application.InGame.Enemy.Boss
{
    /// <summary>
    ///     敵の3方向攻撃のUsecaseクラス。
    /// </summary>
    public class EnemyTripleShotAttackUseCase
    {
        /// <summary>
        ///     コンストラクター。
        /// </summary>
        /// <param name="raycastDectector"></param>
        /// <param name="justDodgeJudge"> 攻撃が外れたときのジャスト回避の判定。nullなら判定しない。 </param>
        public EnemyTripleShotAttackUseCase(EnemyRaycastDetectService raycastDectector, JustDodgeJudge justDodgeJudge = null)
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
                Debug.LogError($"[{nameof(EnemyTripleShotAttackUseCase)}] attackDefinition is null");
                return;
            }

            DevLog.Log($"[EnemyTripleShotAttackUseCase] ExecuteAttack 開始 Attack={attackDefinition?.AttackName}");

            if (_raycastDetector.IsTargetHitByRaycast)
            {
                AttackResult result = AttackExecutor.Execute(
                    attackDefinition, attacker, defender, false, attacker.BaseDamage);
                DevLog.Log($"[EnemyTripleShotAttackUseCase] ExecuteAttack 完了 Damage={result.FinalDamage.Value}");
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
