using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Target;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Utility.Collections;
using KillChord.Runtime.View.InGame.Camera;
using KillChord.Runtime.View.Persistent.Input;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using KillChord.Runtime.View.InGame.Camera.Calculation;

namespace KillChord.Runtime.Composition.InGame.Camera
{
    /// <summary>
    ///     カメラシステムに関するクラスの生成と依存関係の解決を行う初期化クラス。
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrderConst.INITIALIZATION)]
    [AddComponentMenu("KillChord/Initializer/Camera/CameraSystemInitializer")]
    public sealed class CameraSystemInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(CameraSystemInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 600;

        /// <summary>
        ///     他モジュールへ結合してカメラシステムを初期化する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (_config == null || _cameraSystem == null)
            {
                Debug.LogError($"[{nameof(CameraSystemInitializer)}] カメラ初期化参照が不足しています。", this);
                return false;
            }

            TargetSystemModuleContainer targetContainer = ServiceLookup.GetOrNull<TargetSystemModuleContainer>();
            if (targetContainer == null)
            {
                Debug.LogError($"[{nameof(CameraSystemInitializer)}] {nameof(TargetSystemModuleContainer)} が見つかりません。", this);
                return false;
            }

            Initialize(targetContainer.TargetSystemViewModel, targetContainer.TargetSystemController);

#if UNITY_ANDROID || UNITY_IOS
            MobileInput mobileInput = FindAnyObjectByType<MobileInput>();
            PlayerInputView playerInputView = ServiceLookup.GetOrNull<PlayerInputView>();
            if (mobileInput != null && playerInputView != null)
            {
                mobileInput.Initialize(playerInputView);
            }
            else
            {
                Debug.LogWarning($"[{nameof(CameraSystemInitializer)}] {nameof(MobileInput)} または {nameof(PlayerInputView)} が見つからないため、タッチ操作を使えません。", this);
            }
#else
            Cursor.lockState = CursorLockMode.Locked;
#endif
            return true;
        }

        /// <summary>
        ///     カメラシステムを構成する各クラスを生成し、依存関係を解決して初期化する。
        /// </summary>
        /// <param name="targetingSystem"> カメラが参照するターゲット選択機能。</param>
        /// <param name="targetSystemController">
        ///     ロックオン入力を通すターゲットシステムのコントローラー。ロックオンの成立をミッションなどへ通知する。
        ///     null の場合は <paramref name="targetingSystem"/> を直接呼ぶ。
        /// </param>
        public void Initialize(ITargetSystemViewModel targetingSystem, TargetSystemController targetSystemController = null)
        {
            if (_config == null)
            {
                Debug.LogError($"[{nameof(CameraSystemInitializer)}] {nameof(_config)} がアサインされていません。");
                return;
            }

            if (_cameraSystem == null)
            {
                Debug.LogError($"[{nameof(CameraSystemInitializer)}] {nameof(_cameraSystem)} がアサインされていません。");
                return;
            }

            CameraLockOnRotationCalculator lockOnRotationCalculator = new(_config);
            CameraFreeLookRotationCalculator freeLookRotationCalculator = new(_config);
            CameraLookAtRotationCalculator lookAtRotationCalculator = new(_config);
            CameraFollowCalculator followCalculator = new(_config);
            CameraLockOnRangeChecker lockOnRangeChecker = new(_config);
            CameraAutoLockOnReleaseTracker autoLockOnReleaseTracker = new(_config, new CameraLockOnBreakTracker(_config));
            CameraLookInputOverrideTracker lookInputOverrideTracker = new(_config);
            CameraShakeCalculator shakeCalculator = new();
            CameraFovPunchCalculator fovPunchCalculator = new();

            PlayerModuleContainer playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();
            if (playerModuleContainer == null || playerModuleContainer.PlayerView == null)
            {
                Debug.LogError($"[{nameof(CameraSystemInitializer)}] {nameof(PlayerModuleContainer)} が見つかりません。");
                return;
            }

            _cameraSystem.Initialize(
                (playerPosition, direction, notifyLockOn, allowOutOfView) =>
                {
                    // ターゲットの切り替えはコントローラーを通す。ミッションの LockOn 行動はロックオン入力の通知（OnLockOnInputPerformed）で数える。
                    if (targetSystemController != null)
                    {
                        targetSystemController.ChangeTarget(playerPosition, direction, notifyLockOn, allowOutOfView);
                        return;
                    }

                    targetingSystem.ChangeTarget(playerPosition, direction, notifyLockOn, allowOutOfView);
                },
                () => targetingSystem.ClearTarget(),
                () =>
                {
                    bool hasTarget = targetingSystem.TryGetCurrentTargetPosition(out Vector3 targetPosition);
                    return (hasTarget, targetPosition);
                },
                (playerPosition, direction) => targetingSystem.UpdateCandidate(playerPosition, direction),
                (playerPosition, direction) => targetingSystem.TrySwitchTarget(playerPosition, direction),
                (playerPosition, direction) => targetingSystem.TrySwitchToNextTarget(playerPosition, direction),
                (screenDirection, worldToViewport) => targetingSystem.TrySwitchTargetInScreenDirection(screenDirection, worldToViewport),
                // 被弾による自動再ターゲットはロックオン成立イベントを発火させない（AoE/継続ダメージでのロックオンSE多重発火防止）。
                targetId => targetingSystem.TrySetCurrentTarget(targetId, notifyLockOn: false),
                followCalculator, lockOnRotationCalculator,
                freeLookRotationCalculator, lookAtRotationCalculator, lockOnRangeChecker, autoLockOnReleaseTracker,
                lookInputOverrideTracker, shakeCalculator, fovPunchCalculator, _config, playerModuleContainer.PlayerView.transform,
                ServiceLookup.GetOrNull<PlayerInputView>(),
                ServiceLookup.GetOrNull<SceneDependencyModuleContainer>()?.MainCamera);

            // ジャスト回避（回避中に敵の攻撃を無効にした瞬間）で画角を一瞬広げる。
            UnsubscribeJustDodge();
            _playerEntity = playerModuleContainer.PlayerEntity;
            if (_playerEntity != null)
            {
                _playerEntity.OnDamageAvoided += HandleDamageAvoided;
            }

            // ロックオン対象はカメラの視界範囲内の敵から選ぶ。
            targetingSystem.SetViewFilter(_cameraSystem.IsWithinLockOnView);

            // ロックオン入力で対象を捉えたことを、コントローラー経由でミッションなどへ通知する。
            // 初期化をやり直したときに二重に数えないよう、前の購読を外してからつなぐ。
            if (_lockOnInputController != null)
            {
                _cameraSystem.OnLockOnInputPerformed -= _lockOnInputController.NotifyLockOnInput;
                _lockOnInputController = null;
            }

            if (targetSystemController != null)
            {
                _lockOnInputController = targetSystemController;
                _cameraSystem.OnLockOnInputPerformed += _lockOnInputController.NotifyLockOnInput;
            }

            // 設定画面のカメラ感度・反転・オートロックオンを反映する。取得できない場合は既定の挙動で続行する。
            if (Partitura.TryGet(out EnvironmentSettingsModuleContainer environmentSettingsContainer))
            {
                _cameraSystem.BindEnvironmentSettings(environmentSettingsContainer.ViewModel);
            }
            else
            {
                Debug.LogWarning($"[{nameof(CameraSystemInitializer)}] 環境設定を取得できないため、カメラ操作の設定なしで続行します。", this);
            }
        }

        /// <summary>
        ///     ロックオン入力とジャスト回避の通知の購読を解除する。
        /// </summary>
        public override void Shutdown()
        {
            UnsubscribeJustDodge();
            if (_lockOnInputController != null && _cameraSystem != null)
            {
                _cameraSystem.OnLockOnInputPerformed -= _lockOnInputController.NotifyLockOnInput;
            }

            _lockOnInputController = null;
            base.Shutdown();
        }

        [SerializeField, Tooltip("カメラシステムの挙動を管理する View コンポーネント。")]
        private CameraSystemView _cameraSystem;

        [SerializeField, Tooltip("カメラシステムのパラメータを定義するコンフィグ。")]
        private CameraConfig _config;

        /// <summary> ロックオン入力を通知する先のコントローラーです。 </summary>
        private TargetSystemController _lockOnInputController;

        /// <summary> ジャスト回避の通知元のプレイヤーです。 </summary>
        private CharacterEntity _playerEntity;

        /// <summary>
        ///     ジャスト回避が成立したときに、カメラの画角演出を再生する。
        /// </summary>
        /// <param name="damage"> 無効化した攻撃のダメージ。 </param>
        private void HandleDamageAvoided(Damage damage)
        {
            _cameraSystem.PlayJustDodgeFovPunch();
        }

        /// <summary>
        ///     ジャスト回避の通知の購読を解除する。
        /// </summary>
        private void UnsubscribeJustDodge()
        {
            if (_playerEntity == null)
            {
                return;
            }

            _playerEntity.OnDamageAvoided -= HandleDamageAvoided;
            _playerEntity = null;
        }
    }
}
