using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Adaptor.InGame.UI;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.View.InGame.Enemy;
using KillChord.Runtime.View.InGame.Enemy.AIFacade;
using KillChord.Runtime.View.InGame.Target;
using KillChord.Runtime.View.InGame.UI;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Enemy
{
    /// <summary>
    ///     EnemyLifeCycleの初期化で使うサービス・UseCase・Controller・Presenterの生成と結線を担う。
    /// </summary>
    public sealed class EnemyWiringAssembler
    {
        /// <summary>
        ///     敵の戦闘AI・HP表示・被弾判定に必要な依存関係を生成し、結線した結果を返す。
        /// </summary>
        /// <param name="enemyEntity"> 敵のCharacterEntityです。 </param>
        /// <param name="targetEntity"> 攻撃対象のCharacterEntityです。 </param>
        /// <param name="targetTransform"> 敵ロックオン時の中心となるTransformです。 </param>
        /// <param name="targetCollider"> 被弾判定に使用するColliderです。 </param>
        /// <param name="spec"> 敵の移動仕様です。 </param>
        /// <param name="attackMusicSpec"> 敵の攻撃音楽仕様です。 </param>
        /// <param name="postAttackBehaviorSpec"> 攻撃後行動の仕様です。 </param>
        /// <param name="attackDefinition"> 敵が使用する攻撃定義です。 </param>
        /// <param name="useDiscoverySystem"> 発見システムを使うかどうかです。 </param>
        /// <param name="shellDetonateSpecs"> 砲弾起爆の音楽同期仕様です。 </param>
        /// <param name="musicActionScheduler"> 音楽同期予約のスケジューラです。 </param>
        /// <param name="justDodgeJudge"> ジャスト回避の判定です。プレイヤー不在の場面ではnullです。 </param>
        /// <param name="shellSpawner"> 砲弾を生成するスポナーです。砲兵でない場合はnullです。 </param>
        /// <param name="attackControllerGenerator"> 敵種別に応じた攻撃コントローラの生成器です。 </param>
        /// <param name="raycastView"> 攻撃の射線判定と警告表示のビューです。 </param>
        /// <param name="attackPositionSearchView"> 攻撃位置を探索するビューです。 </param>
        /// <param name="obstacleSearchView"> 周囲の障害物を検索するビューです。 </param>
        /// <param name="enemyStateFacade"> Behavior Graphから状態を参照する窓口です。 </param>
        /// <param name="battleAiRegistry"> 戦闘AIの登録先レジストリです。 </param>
        /// <param name="healthView"> 敵のHP表示のビューです。 </param>
        /// <returns> 結線済みのAIController・BattleState等をまとめた結果です。 </returns>
        public (
            EnemyAIController AiController,
            EnemyBattleState BattleState,
            EnemyAttackReservationUseCase AttackReservationUsecase,
            EnemyHealthHudPresenter HealthHudPresenter,
            TransformTargetable Targetable,
            IHealthHudViewModel ViewModel) Build(
            CharacterEntity enemyEntity,
            CharacterEntity targetEntity,
            Transform targetTransform,
            Collider targetCollider,
            EnemyMoveSpec spec,
            EnemyAttackMusicSpec attackMusicSpec,
            EnemyPostAttackBehaviorSpec postAttackBehaviorSpec,
            AttackDefinition attackDefinition,
            bool useDiscoverySystem,
            MusicSyncSpec[] shellDetonateSpecs,
            IMusicActionScheduler musicActionScheduler,
            JustDodgeJudge justDodgeJudge,
            ShellSpawner shellSpawner,
            IEnemyAttackControllerGenerator attackControllerGenerator,
            EnemyRaycastDetectView raycastView,
            NearestAttackPositionSearchView attackPositionSearchView,
            NearbyObstacleSearchView obstacleSearchView,
            EnemyStateFacade enemyStateFacade,
            EnemyAIControllerRegistry battleAiRegistry,
            EnemyHealthView healthView)
        {
            // 敵射線判定
            EnemyRaycastDetectController raycastController = new EnemyRaycastDetectController(raycastView);
            EnemyRaycastDetectService raycastDetectService = new EnemyRaycastDetectService(raycastController);

            // 攻撃位置探索
            NearestAttackPositionSearchController attackPositionSearchController = new NearestAttackPositionSearchController(attackPositionSearchView);
            NearestAttackPositionSearchService attackPositionSearchService = new NearestAttackPositionSearchService(attackPositionSearchController);

            // 障害物探索
            ObstacleSearchController obstacleSearchController = new ObstacleSearchController(obstacleSearchView);
            ObstacleSearchService obstacleSearchService = new ObstacleSearchService(obstacleSearchController);

            // UseCase
            EnemyMoveUseCase useCase = new EnemyMoveUseCase(spec, raycastDetectService, attackPositionSearchService);
            EnemyAttackReservationUseCase attackReservationUsecase = new EnemyAttackReservationUseCase(attackMusicSpec, musicActionScheduler);
            EnemyAttackUseCase attackUsecase = new EnemyAttackUseCase(raycastDetectService, justDodgeJudge);
            EnemyPostAttackBehaviorUseCase postAttackBehaviorUsecase = new EnemyPostAttackBehaviorUseCase(postAttackBehaviorSpec);

            EnemyBattleState battleState = new EnemyBattleState(enemyEntity, targetEntity, attackDefinition, useDiscoverySystem, shellDetonateSpecs);

            // AttackController生成用コンテキスト
            EnemyAttackControllerContext attackControllerContext = new EnemyAttackControllerContext(attackUsecase, null, battleState, shellSpawner);

            // Controller
            IEnemyAttackController attackController = attackControllerGenerator.Generate(attackControllerContext);
            EnemyAIController aiController = new EnemyAIController(
                useCase, attackReservationUsecase, battleState, enemyStateFacade, attackController, postAttackBehaviorUsecase, obstacleSearchService, battleAiRegistry);

            IHealthHudViewModel viewModel = new HealthHudViewModel(enemyEntity.CurrentHealth.Value, enemyEntity.MaxHealth.Value);
            // HP Presenter
            EnemyHealthHudPresenter healthHudPresenter = new EnemyHealthHudPresenter(enemyEntity, enemyEntity.Id, viewModel, healthView);

            TransformTargetable targetable = new TransformTargetable(
                enemyEntity.Id,
                targetTransform,
                targetCollider,
                () => enemyEntity.CurrentHealth.Value);

            return (aiController, battleState, attackReservationUsecase, healthHudPresenter, targetable, viewModel);
        }
    }
}
