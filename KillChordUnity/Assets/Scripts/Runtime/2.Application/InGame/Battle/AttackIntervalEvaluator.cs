using KillChord.Runtime.Domain.InGame.Battle;
using System;

namespace KillChord.Runtime.Application.InGame.Battle
{
    /// <summary>
    ///     攻撃時の硬直時間を計測及び管理するクラス。攻撃の開始から指定時間が経過するまで、攻撃中フラグを立てる。
    /// </summary>
    public class AttackIntervalEvaluator
    {
        /// <summary>
        ///     攻撃の硬直状態を管理するEntityを受け取って初期化する。
        /// </summary>
        /// <param name="attackIntervalEntity"> 攻撃中かどうかを保持するEntity。 </param>
        public AttackIntervalEvaluator(AttackIntervalEntity attackIntervalEntity)
        {
            _attackIntervalEntity = attackIntervalEntity
                ?? throw new ArgumentNullException(nameof(attackIntervalEntity));
        }

        /// <summary> 現在攻撃中かどうかを表すプロパティ。 </summary>
        public bool IsAttacking => _attackIntervalEntity.IsAttacking;

        /// <summary>
        ///     攻撃の硬直を開始する。硬直中に呼んだ場合は、今回の長さで計り直す。
        /// </summary>
        /// <param name="duration"> 今回の攻撃の硬直時間。攻撃ごとに拍数から求めた秒数を渡す。 </param>
        public void StartInterval(AttackInterval duration)
        {
            _remainingSeconds = duration.Value;
            _attackIntervalEntity.UpdateAttackState(true);
        }

        /// <summary>
        ///     経過時間を進め、硬直時間が過ぎたら攻撃中フラグを下ろす。
        /// </summary>
        /// <param name="deltaTime"> 経過時間（秒）。 </param>
        public void Tick(double deltaTime)
        {
            if (!_attackIntervalEntity.IsAttacking)
            {
                return;
            }

            _remainingSeconds -= deltaTime;
            if (_remainingSeconds <= 0d)
            {
                _attackIntervalEntity.UpdateAttackState(false);
            }
        }

        private readonly AttackIntervalEntity _attackIntervalEntity;
        private double _remainingSeconds;
    }
}
