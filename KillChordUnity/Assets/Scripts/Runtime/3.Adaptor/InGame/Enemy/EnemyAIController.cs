using KillChord.Runtime.Adaptor.InGame.Enemy.EnemyAIFacadeInterface;
using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Utility.Diagnostics;
using KillChord.Runtime.Utility.Persistent;
using System;
using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     敵の動きを制御するコントローラークラス。
    /// </summary>
    public class EnemyAIController : IEnemyAIController, IDisposable
    {
        /// <summary>
        ///     敵 AI が使うユースケースと状態を指定して生成する。
        /// </summary>
        public EnemyAIController(
            EnemyMoveUseCase enemyMoveUsecase,
            EnemyAttackReservationUseCase enemyAttackReservationUsecase,
            EnemyBattleState enemyBattleState,
            IEnemyStateFacade stateFacade,
            IEnemyAttackController attackController,
            EnemyPostAttackBehaviorUseCase postAttackBehaviorUsecase,
            ObstacleSearchService obstacleSearchService,
            EnemyAIControllerRegistry registry
            )
        {
            _enemyMoveUsecase = enemyMoveUsecase;
            _enemyAttackReservationUsecase = enemyAttackReservationUsecase;
            _enemyBattleState = enemyBattleState;
            _stateFacade = stateFacade;
            _attackController = attackController;
            _postAttackBehaviorUsecase = postAttackBehaviorUsecase;
            _obstacleSearchService = obstacleSearchService;
            _registry = registry;
            _isActive = false;
        }

        /// <summary>
        ///     有効化処理。
        /// </summary>
        public void Activate()
        {
            if (_isActive) return;
            _enemyAttackReservationUsecase.OnReservedTimingReached += HandleReservedTimingReached;
            _enemyAttackReservationUsecase.On2BeatBefore += Handle2BeatBefore;
            _enemyAttackReservationUsecase.On1BeatBefore += Handle1BeatBefore;
            _isActive = true;
        }

        /// <summary>
        ///     無効化処理。
        /// </summary>
        public void Deactivate()
        {
            if (!_isActive) return;
            _enemyAttackReservationUsecase.OnReservedTimingReached -= HandleReservedTimingReached;
            _enemyAttackReservationUsecase.On2BeatBefore -= Handle2BeatBefore;
            _enemyAttackReservationUsecase.On1BeatBefore -= Handle1BeatBefore;
            _enemyAttackReservationUsecase.Deactivate();
            _isActive = false;
        }
        /// <summary>
        ///     戦闘系行動に関するAIを有効にする。
        /// </summary>
        public void StartBattleAI()
        {
            _enemyBattleState.StartBattleAI();
        }

        /// <summary>
        ///     戦闘系行動に関するAIを無効にする。
        /// </summary>
        public void StopBattleAI()
        {
            CancelAttack();
            _enemyBattleState.StopBattleAI();
        }

        // Debug用のイベント。
        /// <summary> 攻撃を予約時に発火するイベント </summary>
        public event Action OnAttackReserved;
        /// <summary> 攻撃を実行時に発火するイベント </summary>
        public event Action OnAttack;
        /// <summary> 予約中の攻撃がキャンセルされた時に発火するイベント </summary>
        public event Action OnAttackCanceled;
        /// <summary>   攻撃の2拍前に発火するイベント   </summary>
        public event Action On2BeatBefore;
        /// <summary>   攻撃の1拍前に発火するイベント </summary>
        public event Action On1BeatBefore;

        /// <summary> 敵が攻撃中か。 </summary>
        public bool IsAttacking => _enemyAttackReservationUsecase.HasReservation;
        /// <summary>
        ///     予約中の攻撃の予兆（攻撃ライン・予兆音）が始まり、射程外でも最後まで攻撃するか。
        /// </summary>
        public bool IsAttackCommitted => _enemyAttackReservationUsecase.HasWarningStarted;
        /// <summary> 直近に取得した自身の位置。 </summary>
        public Vector3 CurrentPosition => _lastKnownPosition;
        /// <summary> 敵の基本移動速度。 </summary>
        public float MoveSpeed => _enemyMoveUsecase.MoveSpeed;

        /// <summary>
        ///     攻撃予約や移動先を変更せず、横移動中の現在位置を記録する。
        /// </summary>
        /// <param name="position"> 現在の自身の位置。 </param>
        public void RecordPosition(Vector3 position)
        {
            _lastKnownPosition = position;
        }

        /// <summary>
        ///     位置情報より行動意思を取得する。
        /// </summary>
        /// <param name="enemyPosition"></param>
        /// <param name="targetPosition"></param>
        /// <returns></returns>
        public EnemyMoveInstruction GetMoveInstruction(Vector3 enemyPosition, Vector3 targetPosition)
        {
            _lastKnownPosition = enemyPosition;
            _lastTargetPosition = targetPosition;

            // 攻撃後の行動選択で移動先が上書きされている場合、そちらを優先する
            if (_enemyBattleState.OverrideDestination.HasValue)
            {
                Vector3 overrideDestination = _enemyBattleState.OverrideDestination.Value;
                if (Vector3.Distance(enemyPosition, overrideDestination) > _postAttackBehaviorUsecase.ArrivalThreshold)
                {
                    return new EnemyMoveInstruction(true, overrideDestination, _enemyMoveUsecase.MoveSpeed);
                }
                _enemyBattleState.ClearOverrideDestination();
            }

            EnemyMoveDecision moveDecision = _enemyMoveUsecase.Evaluate(enemyPosition, targetPosition);
            if (moveDecision.IsMoveRequired)
            {
                if (_enemyBattleState.IsInAttackRange)
                {
                    DevLog.Log("[EnemyAIController] 攻撃範囲を出た");
                    _enemyBattleState.ExitRange();
                    // 予兆の前（攻撃準備中）に射程外へ出た場合だけ、予約中の攻撃をキャンセルする。
                    // 予兆が出た後は、射程外でも攻撃を最後まで行う。
                    if (!IsAttackCommitted)
                    {
                        CancelAttack();
                    }
                }
            }
            else
            {
                if (!_enemyBattleState.IsInAttackRange)
                {
                    DevLog.Log("[EnemyAIController] 攻撃範囲に入った");
                    _enemyBattleState.EnterRange();
                }
            }
            return new EnemyMoveInstruction(
            moveDecision.IsMoveRequired,
            moveDecision.Destination,
            moveDecision.Speed);
        }

        /// <summary>
        ///     攻撃を予約する。
        /// </summary>
        public void ReserveAttack()
        {
            if (!_enemyAttackReservationUsecase.HasReservation)
            {
                DevLog.Log("[EnemyAIController] Encounter予約開始");
                if (_enemyBattleState.IsFirstAttack)
                {
                    // 初回攻撃
                    _enemyAttackReservationUsecase.ReserveEncounter();
                }
                else
                {
                    // 2回目以降の攻撃
                    _enemyAttackReservationUsecase.ReserveBattle();
                }
                OnAttackReserved?.Invoke();
            }
        }

        /// <summary>
        ///     プレイヤーが敵の攻撃範囲内か取得する。
        /// </summary>
        /// <param name="enemyPosition"></param>
        /// <param name="targetPosition"></param>
        /// <returns></returns>
        public bool IsPlayerInAttackRange(Vector3 enemyPosition, Vector3 targetPosition)
        {
            return _enemyMoveUsecase.IsPlayerInAttackRange(enemyPosition, targetPosition);
        }

        /// <summary>
        ///     進行中の攻撃をキャンセルする。
        /// </summary>
        public void CancelAttack()
        {
            if (_enemyAttackReservationUsecase.HasReservation)
            {
                _enemyAttackReservationUsecase.Cancel();
                // キャンセルされた予約表示(構えアニメ・予約エフェクト)をView側で解除させる。
                OnAttackCanceled?.Invoke();
            }
        }

        /// <summary>
        ///     イベントの購読を解除し、攻撃予約を破棄する。
        /// </summary>
        public void Dispose()
        {
            _enemyAttackReservationUsecase.OnReservedTimingReached -= HandleReservedTimingReached;
            _enemyAttackReservationUsecase.Dispose();
        }

        /// <summary>
        ///     予約タイミングが到達した時に実行される処理。
        /// </summary>
        private void HandleReservedTimingReached()
        {
            _attackController.ExecuteAttack();
            _enemyBattleState.AttackExcuted();
            ChoosePostAttackBehavior();
            OnAttack?.Invoke();
        }

        /// <summary>
        ///     攻撃の2拍前に到達した時に実行される処理。
        /// </summary>

        /// <summary>
        ///     攻撃の2拍前になったことを通知する。
        /// </summary>
        private void Handle2BeatBefore()
        {
            DevLog.Log("[EnemyAIController] 攻撃の2拍前");
            On2BeatBefore?.Invoke();
        }

        /// <summary>
        ///     攻撃の1拍前に到達した時に実行される処理。
        /// </summary>
        private void Handle1BeatBefore()
        {
            DevLog.Log("[EnemyAIController] 攻撃の1拍前");
            On1BeatBefore?.Invoke();
        }

        /// <summary>
        ///     攻撃後の行動を選択し、必要であれば移動先を上書きする。
        ///     射程外なら接近、射線が障害物に遮られたなら迂回を優先し、それ以外は再攻撃/合流/障害物接近を抽選する。
        /// </summary>
        private void ChoosePostAttackBehavior()
        {
            // 接近と迂回は通常の移動判断が行うため、移動先を上書きしない。
            if (_lastTargetPosition.HasValue
                && _enemyMoveUsecase.ShouldPrioritizeChase(_lastKnownPosition, _lastTargetPosition.Value))
            {
                _enemyBattleState.ClearOverrideDestination();
                return;
            }

            Vector3? allyPosition = _registry != null && _registry.TryFindNearestOtherActive(this, _lastKnownPosition, out EnemyAIController nearestAlly)
                ? nearestAlly.CurrentPosition
                : (Vector3?)null;

            Vector3? obstaclePosition = _obstacleSearchService.TryFindNearestObstaclePosition(_lastKnownPosition, out Vector3 nearestObstacle)
                ? nearestObstacle
                : (Vector3?)null;

            if (_postAttackBehaviorUsecase.TryDecideOverrideDestination(_lastKnownPosition, allyPosition, obstaclePosition, out Vector3 overrideDestination))
            {
                _enemyBattleState.SetOverrideDestination(overrideDestination);
            }
        }

        private readonly EnemyMoveUseCase _enemyMoveUsecase;
        private readonly EnemyAttackReservationUseCase _enemyAttackReservationUsecase;
        private readonly EnemyBattleState _enemyBattleState;
        private readonly IEnemyStateFacade _stateFacade;
        private readonly EnemyPostAttackBehaviorUseCase _postAttackBehaviorUsecase;
        private readonly ObstacleSearchService _obstacleSearchService;
        private readonly EnemyAIControllerRegistry _registry;
        private IEnemyAttackController _attackController;
        private bool _isActive;
        private Vector3 _lastKnownPosition;
        private Vector3? _lastTargetPosition;
    }
}
