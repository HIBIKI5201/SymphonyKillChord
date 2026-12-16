using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Enemy;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     砲兵が撃つ砲弾のコントローラー。
    /// </summary>
    public class ShellController : IDisposable
    {
        /// <summary>
        ///     砲弾の制御に必要なエンティティ・表示・予約・攻撃者などを指定して生成する。
        /// </summary>
        public ShellController(ShellEntity entity, IShellView viewModel, ShellReservationUseCase reservationUsecase, IAttacker attacker, IDefender defender, ShellAttackUseCase attackUsecase)
        {
            _entity = entity;
            _viewModel = viewModel;
            _reservationUsecase = reservationUsecase;
            _attacker = attacker;
            _defender = defender;
            _attackUsecase = attackUsecase;

        }

        /// <summary>
        ///     有効化処理。
        /// </summary>
        /// <param name="enemyBattleState"> 砲弾を撃つ敵の戦闘状態。 </param>
        /// <param name="shotIndex">
        ///     EnemyBattleState.ShellDetonateSpecs のうち、この砲弾が使う着弾タイミングの番号。
        ///     範囲外の場合は砲弾の既定タイミングを使う。
        /// </param>
        public void Activate(EnemyBattleState enemyBattleState, int shotIndex)
        {
            _attacker = enemyBattleState.Attacker;
            _defender = enemyBattleState.Target;
            _entity.Reset(enemyBattleState.CurrentAttack);
            _reservationUsecase.OnReservedTimingReached += HandleReservedTimingReached;
            _reservationUsecase.OnAreaWarning += HandleAreaWarning;
            _reservationUsecase.OnAreaWarningSecond += HandleAreaWarningSecond;
            if (shotIndex >= 0 && shotIndex < enemyBattleState.ShellDetonateSpecs.Count)
            {
                _reservationUsecase.ReserveDetonate(enemyBattleState.ShellDetonateSpecs[shotIndex]);
            }
            else
            {
                _reservationUsecase.ReserveDetonate();
            }
        }

        /// <summary>
        ///     無効化処理。
        /// </summary>
        public void Deactivate()
        {
            _reservationUsecase.Cancel();
            _reservationUsecase.OnReservedTimingReached -= HandleReservedTimingReached;
            _reservationUsecase.OnAreaWarning -= HandleAreaWarning;
            _reservationUsecase.OnAreaWarningSecond -= HandleAreaWarningSecond;
            _attacker = null;
            _defender = null;
        }

        /// <summary>
        ///     予約イベントの購読を解除して破棄する。
        /// </summary>
        public void Dispose()
        {
            // 破棄する前に購読を解除する。
            _reservationUsecase.OnReservedTimingReached -= HandleReservedTimingReached;
            _reservationUsecase.OnAreaWarning -= HandleAreaWarning;
            _reservationUsecase.OnAreaWarningSecond -= HandleAreaWarningSecond;
            _reservationUsecase.Dispose();
        }

        /// <summary>
        ///     爆発時プレイヤーに命中したか確認する。
        /// </summary>
        /// <returns></returns>
        private bool FindDamageTarget()
        {
            bool rst = _viewModel.FindDamageTarget();
            return rst;
        }

        /// <summary>
        ///     ダメージを与える処理。
        /// </summary>
        private void DealDamage()
        {
            _attackUsecase.ExecuteAttack(_entity.AttackDefinition, _attacker, _defender);
        }

        /// <summary>
        ///     予約タイミングが到達した時の処理。
        /// </summary>
        private void HandleReservedTimingReached()
        {
            if (FindDamageTarget())
            {
                DealDamage();
            }
            else
            {
                _attackUsecase.JudgeMissedAttack(_attacker, _viewModel.TargetExitTime);
            }
            _viewModel.Detonate();
        }

        /// <summary>
        ///     着弾予告（デカールの変化開始）タイミングが到達した時の処理。
        /// </summary>
        private void HandleAreaWarning()
        {
            _viewModel.PlayAreaWarning();
        }

        /// <summary>
        ///     着弾予告SE（２段階目）のタイミングが到達した時の処理。
        /// </summary>
        private void HandleAreaWarningSecond()
        {
            _viewModel.PlayAreaWarningSecond();
        }


        private readonly ShellEntity _entity;
        private readonly ShellReservationUseCase _reservationUsecase;
        private readonly IShellView _viewModel;
        private IAttacker _attacker;
        private IDefender _defender;
        private readonly ShellAttackUseCase _attackUsecase;
    }
}
