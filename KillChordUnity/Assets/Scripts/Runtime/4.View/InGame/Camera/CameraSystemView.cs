using KillChord.Runtime.Adaptor.Persistent.Environment;
using KillChord.Runtime.Adaptor.Persistent.Input;
using KillChord.Runtime.Utility.Collections;
using KillChord.Runtime.Utility.InGame;
using KillChord.Runtime.Utility.Persistent;
using KillChord.Runtime.View.Persistent.Input;
using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using KillChord.Runtime.View.InGame.Camera.Calculation;

namespace KillChord.Runtime.View.InGame.Camera
{
    /// <summary>
    ///     カメラシステムの挙動を管理するViewクラス。
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrderConst.CAMERA_FOLLOW)]
    [AddComponentMenu("KillChord/View/Camera/CameraSystemView")]
    public sealed class CameraSystemView : MonoBehaviour
    {
        /// <summary> ロックオン入力で対象を捉えたとき（手動ロックの開始と、次の敵への切り替え）に発火します。解除では発火しません。 </summary>
        public event Action OnLockOnInputPerformed;

        /// <summary> 初回カメラ更新が完了している場合はtrueです。 </summary>
        public bool HasCompletedInitialUpdate => _hasCompletedInitialUpdate;

        /// <summary> カメラの Transform。 </summary>
        public Transform CameraTransform => _cameraT;

        /// <summary>
        ///     依存オブジェクトを受け取り、カメラシステム View を初期化する。
        /// </summary>
        /// <param name="changeTargetAction">
        ///     ターゲット切り替え処理。第3引数はロックオン成立を通知するかどうか、第4引数は視界範囲内に敵がいないとき視界範囲外の敵も選ぶかどうか。
        /// </param>
        /// <param name="clearTargetAction"> ターゲット解除処理。</param>
        /// <param name="getCurrentTargetPositionFunc"> 現在ターゲット位置の取得処理。</param>
        /// <param name="updateCandidateAction"> 候補ターゲット更新処理。</param>
        /// <param name="trySwitchTargetFunc"> 別ターゲットへの切り替え処理。</param>
        /// <param name="trySwitchToNextTargetFunc"> 現在ターゲットを除いた次のターゲットへの切り替え処理。</param>
        /// <param name="trySwitchTargetInScreenDirectionFunc">
        ///     画面上の方向と、ワールド座標をビューポート座標へ変換する処理を受け取り、その方向の敵へ切り替える処理。
        /// </param>
        /// <param name="trySetTargetByIdFunc"> 指定IDのターゲットを現在ターゲットへ設定する処理。</param>
        /// <param name="followCalculator"> 追従移動計算クラス。</param>
        /// <param name="lockOnRotationCalculator"> ロックオン回転計算クラス。</param>
        /// <param name="freeLookRotationCalculator"> フリールック回転計算クラス。</param>
        /// <param name="lookAtRotationCalculator"> カメラ回転計算クラス。</param>
        /// <param name="lockOnRangeChecker"> 自動ロックオン対象の視野内判定クラス。</param>
        /// <param name="autoLockOnReleaseTracker"> オートロックオンの解除条件の判定クラス。</param>
        /// <param name="lookInputOverrideTracker"> 視点入力中にロックオンによる回転を止めるかの判定クラス。</param>
        /// <param name="shakeCalculator"> カメラシェイクの揺れ量計算クラス。</param>
        /// <param name="fovPunchCalculator"> ジャスト回避の画角演出の計算クラス。</param>
        /// <param name="viewSettings"> View が利用するカメラ設定値。</param>
        /// <param name="playerT"> プレイヤーの Transform。</param>
        /// <param name="playerInputView"> プレイヤー入力の View クラス。</param>
        public void Initialize(
            Action<Vector3, Vector3, bool, bool> changeTargetAction,
            Action clearTargetAction,
            Func<(bool HasTarget, Vector3 TargetPosition)> getCurrentTargetPositionFunc,
            Action<Vector3, Vector3> updateCandidateAction,
            Func<Vector3, Vector3, bool> trySwitchTargetFunc,
            Func<Vector3, Vector3, bool> trySwitchToNextTargetFunc,
            Func<Vector2, Func<Vector3, Vector3>, bool> trySwitchTargetInScreenDirectionFunc,
            Func<Guid, bool> trySetTargetByIdFunc,
            CameraFollowCalculator followCalculator,
            CameraLockOnRotationCalculator lockOnRotationCalculator,
            CameraFreeLookRotationCalculator freeLookRotationCalculator,
            CameraLookAtRotationCalculator lookAtRotationCalculator,
            CameraLockOnRangeChecker lockOnRangeChecker,
            CameraAutoLockOnReleaseTracker autoLockOnReleaseTracker,
            CameraLookInputOverrideTracker lookInputOverrideTracker,
            CameraShakeCalculator shakeCalculator,
            CameraFovPunchCalculator fovPunchCalculator,
            CameraConfig viewSettings,
            Transform playerT,
            PlayerInputView playerInputView)
        {
            // 受け取った処理と計算クラスを保持する。
            _changeTargetAction = changeTargetAction;
            _clearTargetAction = clearTargetAction;
            _getCurrentTargetPositionFunc = getCurrentTargetPositionFunc;
            _updateCandidateAction = updateCandidateAction;
            _trySwitchTargetFunc = trySwitchTargetFunc;
            _trySwitchToNextTargetFunc = trySwitchToNextTargetFunc;
            _trySwitchTargetInScreenDirectionFunc = trySwitchTargetInScreenDirectionFunc;
            _trySetTargetByIdFunc = trySetTargetByIdFunc;
            _followCalculator = followCalculator;
            _lockOnRotationCalculator = lockOnRotationCalculator;
            _freeLookRotationCalculator = freeLookRotationCalculator;
            _lookAtRotationCalculator = lookAtRotationCalculator;
            _lockOnRangeChecker = lockOnRangeChecker;
            _autoLockOnReleaseTracker = autoLockOnReleaseTracker;
            _lookInputOverrideTracker = lookInputOverrideTracker;
            _shakeCalculator = shakeCalculator;
            _fovPunchCalculator = fovPunchCalculator;
            _viewSettings = viewSettings;
            _playerT = playerT;
            _inputView = playerInputView;
            // カメラの参照と初期状態を設定する。
            _camera = _cameraT != null
                ? _cameraT.GetComponent<UnityEngine.Camera>() ?? UnityEngine.Camera.main
                : UnityEngine.Camera.main;
            _worldToViewportFunc = WorldToViewportPoint;
            // 画角はCinemachineCameraのレンズ設定がメインカメラへ反映されるため、そちらを元の値として控える。
            if (_virtualCamera == null && _cameraT != null && _cameraT.TryGetComponent(out _virtualCamera))
            {
                _baseFieldOfView = _virtualCamera.Lens.FieldOfView;
            }
            _currentDistance = viewSettings.Distance;
            _cameraBoneRotation = Quaternion.Euler(viewSettings.LookDownAngle, _cameraBoneRotation.eulerAngles.y, 0f);
            _hasCompletedInitialUpdate = false;

            // プラットフォームに応じた視点操作の入力を購読する。
#if UNITY_ANDROID || UNITY_IOS
            _inputView.OnMobileLookInput += LookHandlerMobile;
            _inputView.OnMobileLockOnSelectInput += LockOnSelectHandlerMobile;
#else
            _inputView.OnLookMouseInput += LookHandlerMouse;
            _inputView.OnLookGamepadInput += LookHandlerGamepad;
            _inputView.OnLockOnSelectInput += LockOnSelectHandler;
#endif
            // 共通の入力とゲーム内イベントを購読する。
            _inputView.OnMoveInput += MoveHandler;
            _inputView.OnLockOnInput += LockOnHandler;
            _inputView.OnAttackInput += OnAttack;
            EventBus<EOnTakeDamage>.Register(OnTakeDamage);
            EventBus<EOnEnemyDefeated>.Register(EnemyDefeatedHandler);
            EventBus<EOnPlayerAttackExecuted>.Register(PlayerAttackExecutedHandler);
            EventBus<EOnPlayerTakeDamage>.Register(PlayerTakeDamageHandler);
            EventBus<EOnSkillExecuted>.Register(SkillExecutedHandler);

            // 毎フレームの更新で個別にnull判定しないよう、必須の依存はここで1度だけ検証する。
            _hasRequiredDependencies = ValidateRequiredDependencies();
        }

        /// <summary>
        ///     カメラ更新に必須の処理・計算クラス・Transformが揃っているかを検証する。
        ///     欠けている場合は1度だけエラーを出し、更新を行わない。
        /// </summary>
        /// <returns> すべて揃っている場合はtrue。 </returns>
        private bool ValidateRequiredDependencies()
        {
            if (_changeTargetAction != null && _clearTargetAction != null && _getCurrentTargetPositionFunc != null
                && _updateCandidateAction != null && _trySetTargetByIdFunc != null && _followCalculator != null
                && _lockOnRotationCalculator != null && _freeLookRotationCalculator != null
                && _lookAtRotationCalculator != null && _lockOnRangeChecker != null && _autoLockOnReleaseTracker != null
                && _lookInputOverrideTracker != null
                && _viewSettings != null && _playerT != null && _cameraT != null)
            {
                return true;
            }

            Debug.LogError($"[{nameof(CameraSystemView)}] カメラ更新に必要な依存が不足しているため、カメラを更新しません。", this);
            return false;
        }

        /// <summary>
        ///     現在のプレイヤー位置・カメラ前方方向を基に、カメラの状態を即時更新する。
        /// </summary>
        /// <returns> 更新が成功したかどうかを示す値。 </returns>
        public bool RefreshImmediate()
        {
            if (_playerT == null || _cameraT == null || _viewSettings == null)
            {
                return false;
            }

            Tick(0f);
            return _hasCompletedInitialUpdate;
        }

        /// <summary>
        ///     ジャスト回避の瞬間に画角を一瞬広げる。被弾など優先度の高いシェイク中は再生しない。
        /// </summary>
        public void PlayJustDodgeFovPunch()
        {
            if (_fovPunchCalculator == null || _viewSettings == null)
            {
                return;
            }

            _fovPunchCalculator.TryPlay(
                _viewSettings.JustDodgeFovPunchAngle,
                _viewSettings.JustDodgeFovPunchDuration,
                _viewSettings.JustDodgeFovPunchPriority,
                _shakeCalculator?.ActivePriority ?? int.MinValue);
        }

        /// <summary>
        ///     カメラの向きを指定した前方へ向け直し、ロックオンや入力状態を初期化する。
        ///     プレイヤーをスタート地点へ戻す際などに、カメラの向きも合わせて戻すために使用する。
        /// </summary>
        /// <param name="forward"> カメラを向けたい前方(ワールド空間)。プレイヤーのスタート時の前方などを指定する。</param>
        public void ResetOrientation(Vector3 forward)
        {
            // ロックオン中の場合は解除する。
            if (IsLockOn())
            {
                ClearLockOn();
            }

            ClearInputState();

            // 水平成分からヨーを求め、ピッチは既定の見下ろし角へ戻す。
            float lookDownAngle = _viewSettings != null ? _viewSettings.LookDownAngle : 0f;
            Vector3 flatForward = forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude > float.Epsilon)
            {
                float yaw = Quaternion.LookRotation(flatForward.normalized, Vector3.up).eulerAngles.y;
                _cameraBoneRotation = Quaternion.Euler(lookDownAngle, yaw, 0f);
            }
            else
            {
                _cameraBoneRotation = Quaternion.Euler(lookDownAngle, 0f, 0f);
            }

            _cameraRotation = Quaternion.identity;

            if (_viewSettings != null)
            {
                _currentDistance = _viewSettings.Distance;
            }

            // 反映を即時に行い、カメラ位置・回転を更新する。
            RefreshImmediate();
        }

        /// <summary> カメラ距離の補間速度。 </summary>
        private const float DISTANCE_LERP_SPEED = 4f;

        /// <summary> 障害物衝突時のカメラ最小距離。 </summary>
        private const float MIN_CAMERA_DISTANCE = 0.1f;

        /// <summary>
        ///     強い視点操作でロックオン対象を切り替えるかどうか。スマホだけ有効にする。
        ///     PC・コントローラーには切り替えボタンがあるため、強い視点操作は従来どおり解除だけにする。
        /// </summary>
        private static readonly bool IS_STRONG_LOOK_SWITCH_ENABLED =
#if UNITY_ANDROID || UNITY_IOS
            true;
#else
            false;
#endif

        [SerializeField, Tooltip("カメラの Transform")]
        private Transform _cameraT;

        [SerializeField, Tooltip("カメラ更新タイミングの設定")]
        private UpdateModeEnum _updateMode;

        [SerializeField, Tooltip("カメラの感度")]
        private int _mouseLookSensitivity = 5;

        [SerializeField, Tooltip("コントローラーのカメラ感度")]
        private int _gamepadLookSensitivity = 20;

        // モバイルのビルドだけで読むため、PC のビルドでは未使用の警告を抑える。
#pragma warning disable CS0414
        [SerializeField, Tooltip("モバイルのカメラ感度")]
        private int _mobileLookSensitivity = 10;
#pragma warning restore CS0414

        [SerializeField, Tooltip("敵を撃破した時のカメラシェイク設定")]
        private CameraShakeConfig _enemyDefeatedShakeConfig;

        [SerializeField, Tooltip("プレイヤーが攻撃を実行した時のカメラシェイク設定")]
        private CameraShakeConfig _playerAttackShakeConfig;

        [SerializeField, Tooltip("プレイヤーが被弾した時のカメラシェイク設定")]
        private CameraShakeConfig _playerDamageShakeConfig;

        [SerializeField, Tooltip("スキルを発動した時のカメラシェイク設定")]
        private CameraShakeConfig _skillExecutedShakeConfig;

#if UNITY_EDITOR
        [Header("Debug (Editor Only)")]
        [SerializeField, Tooltip("（エディタ確認用）攻撃時に自動でカメラが敵をロックオンする挙動の有効/無効。ビルドでは設定画面のオートロックオンに従う。")]
        private bool _enableAttackAutoLockOn = true;
#endif

        private PlayerInputView _inputView;
        private UnityEngine.Camera _camera;
        private Transform _playerT;
        private Vector2 _input;
        private Vector2 _moveInput;
        private float _lookSensitivity = 1f;
        private float _currentDistance;
        private Vector3 _cameraCenterOffset;
        private Quaternion _cameraRotation = Quaternion.identity;
        private Quaternion _cameraBoneRotation = Quaternion.identity;
        private CameraConfig _viewSettings;
        private CameraFollowCalculator _followCalculator;
        private CameraLockOnRotationCalculator _lockOnRotationCalculator;
        private CameraFreeLookRotationCalculator _freeLookRotationCalculator;
        private CameraLookAtRotationCalculator _lookAtRotationCalculator;
        private CameraLockOnRangeChecker _lockOnRangeChecker;
        private CameraAutoLockOnReleaseTracker _autoLockOnReleaseTracker;
        private CameraLookInputOverrideTracker _lookInputOverrideTracker;
        private CameraShakeCalculator _shakeCalculator;
        private CameraFovPunchCalculator _fovPunchCalculator;
        private CinemachineCamera _virtualCamera;
        private float _baseFieldOfView;
        private bool _isFovPunchApplied;
        private Action<Vector3, Vector3, bool, bool> _changeTargetAction;
        private Action<Vector3, Vector3> _updateCandidateAction;
        private Action _clearTargetAction;
        private Func<(bool HasTarget, Vector3 TargetPosition)> _getCurrentTargetPositionFunc;
        private Func<Vector3, Vector3, bool> _trySwitchTargetFunc;
        private Func<Vector3, Vector3, bool> _trySwitchToNextTargetFunc;
        private Func<Vector2, Func<Vector3, Vector3>, bool> _trySwitchTargetInScreenDirectionFunc;
        private Func<Vector3, Vector3> _worldToViewportFunc;
        private Func<Guid, bool> _trySetTargetByIdFunc;
        private CameraLockOnState _lockOnState;
        private bool _hasCompletedInitialUpdate;
        private bool _hasRequiredDependencies;
        private IEnvironmentSettingsViewModel _environmentSettingsViewModel;

        /// <summary>
        ///     攻撃をきっかけとした自動ロックオン（オートフォーカス）が有効かどうか。
        ///     設定画面のオートロックオンに従い、エディタでは <see cref="_enableAttackAutoLockOn"/> でも無効にできる。
        ///     手動ロックオンには影響しない。
        /// </summary>
        private bool IsAttackAutoLockOnEnabled
        {
            get
            {
#if UNITY_EDITOR
                if (!_enableAttackAutoLockOn)
                {
                    return false;
                }
#endif
                return _environmentSettingsViewModel?.IsAutoLockOnEnabled.CurrentValue ?? true;
            }
        }

        /// <summary> 設定画面のカメラ感度による入力倍率。設定を取得できない場合は1倍。 </summary>
        private float SettingSensitivityScale => _environmentSettingsViewModel?.CameraSensitivityScale.CurrentValue ?? 1f;

        /// <summary>
        ///     設定画面のマニュアルロックオン時の追従速度による回転の倍率。
        ///     マニュアルロックオン中以外と、設定を取得できない場合は1倍。
        /// </summary>
        private float SettingLockOnFollowSpeedScale => _lockOnState == CameraLockOnState.LockOnManual
            ? _environmentSettingsViewModel?.ManualLockOnFollowSpeedScale.CurrentValue ?? 1f
            : 1f;

        /// <summary>
        ///     設定画面のカメラ操作の設定を参照する。設定画面での変更は次の入力から反映される。
        /// </summary>
        /// <param name="environmentSettingsViewModel"> 環境設定のViewModel。nullの場合は既定の挙動になる。 </param>
        public void BindEnvironmentSettings(IEnvironmentSettingsViewModel environmentSettingsViewModel)
        {
            _environmentSettingsViewModel = environmentSettingsViewModel;
        }

        /// <summary>
        ///     対象位置がロックオンの視界範囲(カメラ前方かつ有効ビューポート内)にあるかを返す。
        ///     カメラを取得できない場合は、ロックオンできなくならないよう範囲内として扱う。
        /// </summary>
        /// <param name="targetPosition"> 判定する対象のワールド座標。 </param>
        /// <returns> 視界範囲内として扱う場合は true。 </returns>
        public bool IsWithinLockOnView(Vector3 targetPosition)
        {
            if (_camera == null)
            {
                _camera = UnityEngine.Camera.main;
            }

            return _camera == null
                || _lockOnRangeChecker == null
                || _lockOnRangeChecker.IsWithinRange(_camera, targetPosition);
        }

        /// <summary>
        ///     FixedUpdate タイミングでカメラを更新する。
        /// </summary>
        private void FixedUpdate()
        {
            if (_updateMode != UpdateModeEnum.FixedUpdate) { return; }

            Tick(Time.fixedDeltaTime);
        }

        /// <summary>
        ///     Update タイミングでカメラを更新する。
        /// </summary>
        private void Update()
        {
            if (_updateMode != UpdateModeEnum.Update) { return; }

            Tick(Time.deltaTime);
        }

        /// <summary>
        ///     LateUpdate タイミングでカメラを更新する。
        /// </summary>
        private void LateUpdate()
        {
            if (_updateMode != UpdateModeEnum.LateUpdate) { return; }

            Tick(Time.deltaTime);
        }

        /// <summary>
        ///     カメラシェイクを停止し、EventBusと入力イベントの購読解除を行う。
        /// </summary>
        private void OnDestroy()
        {
            // 破棄後もPunchモーションが動き続けないよう停止する。
            _shakeCalculator?.Reset();
            _fovPunchCalculator?.Cancel();

            // EventBusはstaticでシーンをまたいで生存するため、_inputViewの状態に関わらず必ず解除する。
            EventBus<EOnTakeDamage>.Unregister(OnTakeDamage);
            EventBus<EOnEnemyDefeated>.Unregister(EnemyDefeatedHandler);
            EventBus<EOnPlayerAttackExecuted>.Unregister(PlayerAttackExecutedHandler);
            EventBus<EOnPlayerTakeDamage>.Unregister(PlayerTakeDamageHandler);
            EventBus<EOnSkillExecuted>.Unregister(SkillExecutedHandler);

            if (_inputView == null) { return; }

#if UNITY_ANDROID || UNITY_IOS
            _inputView.OnMobileLookInput -= LookHandlerMobile;
            _inputView.OnMobileLockOnSelectInput -= LockOnSelectHandlerMobile;
#else
            _inputView.OnLookMouseInput -= LookHandlerMouse;
            _inputView.OnLookGamepadInput -= LookHandlerGamepad;
            _inputView.OnLockOnSelectInput -= LockOnSelectHandler;
#endif
            _inputView.OnMoveInput -= MoveHandler;
            _inputView.OnLockOnInput -= LockOnHandler;
            _inputView.OnAttackInput -= OnAttack;
        }

        /// <summary>
        ///     視点操作入力を受け取り、入力値を更新する。
        /// </summary>
        /// <param name="context"> 視点操作の入力コンテキスト。</param>
#if UNITY_ANDROID || UNITY_IOS
        private void LookHandlerMobile(InputContext<Vector2> context)
        {
            _input = context.Value * _mobileLookSensitivity;
        }

        /// <summary>
        ///     モバイルのロックオン対象切り替え入力を受け取り、自動・手動ロックオン対象の切り替えを試みる。
        /// </summary>
        /// <param name="direction"> 左右方向を表す入力値。 </param>
        private void LockOnSelectHandlerMobile(float direction)
        {
            TrySelectAdjacentTarget(direction);
        }
#else
        /// <summary>
        ///     マウスの移動量に感度を掛けて視点入力として保持する。
        /// </summary>
        private void LookHandlerMouse(InputContext<Vector2> context)
        {
            _input = context.Value * _mouseLookSensitivity;
        }

        /// <summary>
        ///     ゲームパッドの視点操作入力を受け取り、入力値を更新する。
        /// </summary>
        /// <param name="context"> 視点操作の入力コンテキスト。</param>
        private void LookHandlerGamepad(InputContext<Vector2> context)
        {
            _input = context.Value * _gamepadLookSensitivity;
        }

        /// <summary>
        ///     ロックオン対象切り替え入力を受け取り、自動・手動ロックオン対象の切り替えを試みる。
        /// </summary>
        /// <param name="context"> ロックオン対象切り替えの入力コンテキスト。</param>
        private void LockOnSelectHandler(InputContext<float> context)
        {
            if (context.Phase != InputActionPhase.Started)
            {
                return;
            }

            TrySelectAdjacentTarget(context.Value);
        }
#endif

        /// <summary>
        ///     移動入力を受け取り、入力値を更新する。
        /// </summary>
        /// <param name="context"> 移動操作の入力コンテキスト。</param>
        private void MoveHandler(InputContext<Vector2> context)
        {
            _moveInput = context.Value;
        }

        /// <summary>
        ///     押下が確定したロックオン入力だけを受け取り、ロック状態をトグルする。
        /// </summary>
        /// <param name="context"> ロックオン操作の入力コンテキスト。</param>
        private void LockOnHandler(InputContext<float> context)
        {
            if (context.Phase == InputActionPhase.Performed)
            {
                ToggleLockOnState(_playerT.position, GetCurrentForward());
            }
        }

        /// <summary>
        ///     攻撃入力を受け取り、オートロックオンの発動を試みる。
        /// </summary>
        /// <param name="context"> 攻撃操作の入力コンテキスト。</param>
        private void OnAttack(InputContext<float> context)
        {
            if (context.Phase == InputActionPhase.Started)
            {
                if (!IsAttackAutoLockOnEnabled)
                {
                    return;
                }

                TryActiveAutoLockOn(_playerT.position, GetCurrentForward());
            }
        }

        /// <summary>
        ///     プレイヤーの攻撃命中イベントを受け取り、オートロックオン解除タイマーを延長する。
        /// </summary>
        /// <param name="eventData"> ダメージイベント。 </param>
        private void OnTakeDamage(EOnTakeDamage eventData)
        {
            if (_lockOnState == CameraLockOnState.LockOnManual)
            {
                return;
            }

            if (!IsAttackAutoLockOnEnabled)
            {
                return;
            }

            if (_trySetTargetByIdFunc == null || !_trySetTargetByIdFunc.Invoke(eventData.DefenderId))
            {
                return;
            }

            _lockOnState = CameraLockOnState.LockOnAuto;
            _autoLockOnReleaseTracker.ResetOnHit();
            BeginOutOfViewGraceIfNeeded();
        }

        /// <summary>
        ///     敵の撃破イベントを受け取り、撃破時のカメラシェイクを要求する。
        /// </summary>
        /// <param name="eventData"> 敵撃破イベント。 </param>
        private void EnemyDefeatedHandler(EOnEnemyDefeated eventData)
        {
            RequestShake(_enemyDefeatedShakeConfig);
        }

        /// <summary>
        ///     プレイヤーの攻撃実行イベントを受け取り、攻撃時のカメラシェイクを要求する。
        /// </summary>
        /// <param name="eventData"> プレイヤー攻撃実行イベント。 </param>
        private void PlayerAttackExecutedHandler(EOnPlayerAttackExecuted eventData)
        {
            RequestShake(_playerAttackShakeConfig);
        }

        /// <summary>
        ///     プレイヤーの被弾イベントを受け取り、被弾時のカメラシェイクを要求する。
        /// </summary>
        /// <param name="eventData"> プレイヤー被弾イベント。 </param>
        private void PlayerTakeDamageHandler(EOnPlayerTakeDamage eventData)
        {
            // 被弾の揺れを優先し、画角の演出は打ち切る。
            _fovPunchCalculator?.Cancel();
            RequestShake(_playerDamageShakeConfig);
        }

        /// <summary>
        ///     スキルの発動イベントを受け取り、発動時のカメラシェイクを要求する。
        /// </summary>
        /// <param name="eventData"> スキル発動イベント。 </param>
        private void SkillExecutedHandler(EOnSkillExecuted eventData)
        {
            RequestShake(_skillExecutedShakeConfig);
        }

        /// <summary>
        ///     カメラシェイクの発生を要求する。
        /// </summary>
        /// <param name="config"> 要求するシェイクの設定。 </param>
        private void RequestShake(CameraShakeConfig config)
        {
            if (_shakeCalculator == null)
            {
                return;
            }

            _shakeCalculator.TryRequestShake(config);
        }

        /// <summary>
        ///     カメラの追従・回転を計算し、カメラの Transform を更新する。
        /// </summary>
        /// <param name="deltaTime"> 前フレームからの経過時間。</param>
        private void Tick(float deltaTime)
        {
            // 処理と計算クラスはInitializeで検証済み。破棄され得るTransformだけを毎回確認する。
            if (!_hasRequiredDependencies || _playerT == null || _cameraT == null)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = UnityEngine.Camera.main;
            }

            CameraUpdateFrame frame = BuildFrame(deltaTime);

            UpdateCameraBone(frame);
            _followCalculator.Update(ref _cameraCenterOffset, frame.Context);

            Quaternion boneTargetRotation = _cameraBoneRotation;
            if (frame.IsLockOnRotationActive)
            {
                _lockOnRotationCalculator.TryGetTargetRotation(
                    frame.Context.FollowPosition,
                    frame.TargetPosition,
                    _cameraBoneRotation,
                    out boneTargetRotation);
            }

            Vector3 cameraAnchorPosition = frame.Context.FollowPosition + _cameraCenterOffset + _viewSettings.Offset;
            Vector3 cameraDirection = _cameraBoneRotation * Vector3.back;
            float targetDistance = ResolveDistance(cameraAnchorPosition, cameraDirection, _viewSettings.Distance);
            _currentDistance = Mathf.Lerp(Mathf.Min(_currentDistance, targetDistance), targetDistance, deltaTime * DISTANCE_LERP_SPEED);
            Vector3 position = cameraAnchorPosition + cameraDirection * _currentDistance;
            Vector3 cameraPositionForRotation = frame.IsLockOn
                ? cameraAnchorPosition - _cameraCenterOffset + cameraDirection * _currentDistance
                : position;

            // 視点入力でロックオンの回転を止めている間は、注視点の回転も今の向きのまま止める。
            if (!frame.IsLockOnRotationSuppressed)
            {
                _lookAtRotationCalculator.Update(
                    frame.IsLockOn,
                    ref _cameraRotation,
                    boneTargetRotation,
                    cameraPositionForRotation,
                    frame.Context,
                    frame.TargetPosition,
                    SettingLockOnFollowSpeedScale);
            }

            Quaternion rotation = _cameraBoneRotation * _cameraRotation;

            // シェイクはカメラ計算結果へ後乗せし、揺れが次フレームの計算へ影響しないようにする。
            Vector3 shakeOffset = _shakeCalculator?.PositionOffset ?? Vector3.zero;
            _cameraT.SetPositionAndRotation(position + (rotation * shakeOffset), rotation);
            ApplyFovPunch();
            _hasCompletedInitialUpdate = true;
        }

        /// <summary>
        ///     ジャスト回避の画角演出をカメラへ反映する。演出していない間は画角に触らない。
        /// </summary>
        private void ApplyFovPunch()
        {
            if (_virtualCamera == null || _fovPunchCalculator == null)
            {
                return;
            }

            float offset = _fovPunchCalculator.FovOffset;
            bool isPunching = offset > 0f;
            if (!isPunching && !_isFovPunchApplied)
            {
                return;
            }

            _virtualCamera.Lens.FieldOfView = _baseFieldOfView + offset;
            _isFovPunchApplied = isPunching;
        }

        /// <summary>
        ///     現在のカメラの水平な前方ベクトルを返す。敵の選択に使うため、見下ろし角の影響を除く。
        /// </summary>
        /// <returns> 現在のカメラの水平な前方ベクトル。真下・真上を向いているときは傾いたままの前方。</returns>
        private Vector3 GetCurrentForward()
        {
            Vector3 forward = _cameraBoneRotation * _cameraRotation * Vector3.forward;
            Vector3 flatForward = new(forward.x, 0f, forward.z);
            return flatForward.sqrMagnitude > float.Epsilon ? flatForward.normalized : forward;
        }

        /// <summary>
        ///     攻撃時のオートロックオン発動を試みる。
        /// </summary>
        /// <param name="currentPosition"> プレイヤーの現在位置。</param>
        /// <param name="direction"> 現在のカメラ前方方向。</param>
        private void TryActiveAutoLockOn(in Vector3 currentPosition, in Vector3 direction)
        {
            if (_lockOnState == CameraLockOnState.LockOnManual)
            {
                return;
            }

            _lockOnState = CameraLockOnState.LockOnAuto;
            _autoLockOnReleaseTracker.Reset();

            // 正面に敵がいなければ、見えない所にいる敵へもロックオンしてそちらへ向く。
            _changeTargetAction.Invoke(currentPosition, direction, true, true);
            BeginOutOfViewGraceIfNeeded();
        }

        /// <summary>
        ///     現在のロックオン対象が視野外にいる場合、カメラが向き終わるまで視野外による解除を猶予する。
        /// </summary>
        private void BeginOutOfViewGraceIfNeeded()
        {
            var targetResult = _getCurrentTargetPositionFunc.Invoke();
            if (targetResult.HasTarget && !IsTargetWithinViewport(targetResult.TargetPosition))
            {
                _autoLockOnReleaseTracker.BeginOutOfViewGrace();
            }
        }

        /// <summary>
        ///     未ロックなら手動でロックし、手動ロック中なら解除する。
        ///     自動ロック中は次の敵へ移り、移れる敵がいなければ解除する。
        /// </summary>
        /// <param name="currentPosition"> プレイヤーの現在位置。</param>
        /// <param name="direction"> 現在のカメラ前方方向。</param>
        private void ToggleLockOnState(in Vector3 currentPosition, in Vector3 direction)
        {
            if (!IsLockOn())
            {
                _lockOnState = CameraLockOnState.LockOnManual;
                _autoLockOnReleaseTracker.Reset();
                _changeTargetAction.Invoke(currentPosition, direction, true, false);
                OnLockOnInputPerformed?.Invoke();
                return;
            }

            if (_lockOnState == CameraLockOnState.LockOnAuto
                && _trySwitchToNextTargetFunc != null
                && _trySwitchToNextTargetFunc.Invoke(currentPosition, direction))
            {
                // 左右切り替えと同じく自動ロックのまま、視野外の対象へ移った直後の猶予だけを更新する。
                _autoLockOnReleaseTracker.ExtendViewportGrace();
                OnLockOnInputPerformed?.Invoke();
                return;
            }

            ClearLockOn();
        }

        /// <summary>
        ///     障害物を考慮したカメラ距離を解決する。
        /// </summary>
        /// <param name="cameraAnchorPosition"> カメラ配置の基準位置。</param>
        /// <param name="direction"> カメラ配置方向。</param>
        /// <param name="defaultDistance"> 通常時のカメラ距離。</param>
        /// <returns> 解決したカメラ距離。</returns>
        private float ResolveDistance(in Vector3 cameraAnchorPosition, in Vector3 direction, float defaultDistance)
        {
            if (Physics.SphereCast(cameraAnchorPosition, _viewSettings.CollisionRadius, direction, out RaycastHit hit, defaultDistance, _viewSettings.CollisionMask))
            {
                return Mathf.Max(MIN_CAMERA_DISTANCE, hit.distance);
            }

            return defaultDistance;
        }

        /// <summary>
        ///     ロックオン状態に応じてカメラボーンの回転を更新する。
        /// </summary>
        /// <param name="frame"> 1フレーム分のカメラ状態。</param>
        private void UpdateCameraBone(in CameraUpdateFrame frame)
        {
            if (frame.IsLockOnRotationActive)
            {
                _lockOnRotationCalculator.Update(
                    ref _cameraBoneRotation,
                    frame.Context,
                    frame.TargetPosition,
                    SettingLockOnFollowSpeedScale);
            }
            else if (frame.IsLockOnRotationSuppressed)
            {
                // ロックオン中の視点入力では、ロックオンの回転を止めて入力どおりに回す。
                // 入力が止まって再開を待つ間は、移動入力で回らないよう今の向きを保つ。
                if (_lookInputOverrideTracker.IsLookInputActive(frame.Context))
                {
                    _freeLookRotationCalculator.Update(ref _cameraBoneRotation, frame.Context);
                }
            }
            else
            {
                _freeLookRotationCalculator.Update(ref _cameraBoneRotation, frame.Context);
            }
        }

        /// <summary>
        ///     今フレームの計算状態を構築する。
        /// </summary>
        /// <param name="deltaTime"> 前フレームからの経過時間。</param>
        /// <returns> 1フレーム分の計算状態。</returns>
        private CameraUpdateFrame BuildFrame(float deltaTime)
        {
            Vector2 input = ApplyInvert(_input * (_lookSensitivity * SettingSensitivityScale));
            CameraUpdateContext context = new(_playerT.position, input, _moveInput, deltaTime);

            Vector3 targetPosition = Vector3.zero;
            if (IsLockOn())
            {
                var targetResult = _getCurrentTargetPositionFunc.Invoke();
                if (!targetResult.HasTarget && _lockOnState == CameraLockOnState.LockOnManual)
                {
                    // マニュアルロックオンの対象が倒れたら、視界範囲内の次の敵へ付け替える。
                    // 入力による操作ではないため、ロックオン成立は通知しない（ロックオンSE・ミッションの計上を防ぐ）。
                    _changeTargetAction.Invoke(_playerT.position, GetCurrentForward(), false, false);
                    targetResult = _getCurrentTargetPositionFunc.Invoke();
                }

                if (!targetResult.HasTarget)
                {
                    ClearLockOn();
                }
                else
                {
                    targetPosition = targetResult.TargetPosition;
                    if (_lockOnState == CameraLockOnState.LockOnAuto)
                    {
                        CameraAutoLockOnReleaseReason releaseReason =
                            _autoLockOnReleaseTracker.Update(context, IsTargetWithinViewport(targetPosition));
                        if (releaseReason == CameraAutoLockOnReleaseReason.StrongLook && TrySwitchTargetByStrongLook())
                        {
                            // 強い視点操作の向きにいる敵へ切り替えたので、切り替え先を追う。
                            targetPosition = _getCurrentTargetPositionFunc.Invoke().TargetPosition;
                        }
                        else if (releaseReason != CameraAutoLockOnReleaseReason.None)
                        {
                            // その向きに敵がいない場合も含め、解除条件を満たしたら解除する。
                            ClearLockOn();
                            targetPosition = Vector3.zero;
                        }
                    }
                }
            }

            if (!IsLockOn())
            {
                _updateCandidateAction.Invoke(_playerT.position, GetCurrentForward());
            }

            // ロックオン中に視点入力があれば、ロックオンによるカメラ回転を止める。
            bool isLockOnRotationSuppressed = false;
            if (IsLockOn())
            {
                isLockOnRotationSuppressed = _lookInputOverrideTracker.Update(context);
            }
            else
            {
                _lookInputOverrideTracker.Reset();
            }

            return new CameraUpdateFrame(context, targetPosition, IsLockOn(), isLockOnRotationSuppressed);
        }

        /// <summary>
        ///     ロックオン状態を解除する。
        /// </summary>
        private void ClearLockOn()
        {
            _lockOnState = CameraLockOnState.Free;
            _autoLockOnReleaseTracker.Reset();
            _clearTargetAction.Invoke();
        }

        /// <summary>
        ///     ロックオン対象の左右切り替えを試みる。
        /// </summary>
        /// <param name="direction"> 左右方向を表す入力値。 </param>
        private void TrySelectAdjacentTarget(float direction)
        {
            if (!IsLockOn()
                || _trySwitchTargetFunc == null
                || _playerT == null
                || _cameraT == null)
            {
                return;
            }

            if (Mathf.Approximately(direction, 0f))
            {
                return;
            }

            float selectDirection = Mathf.Sign(direction);

            Vector3 candidateDirection = GetCurrentForward() + (_cameraT.right * selectDirection);
            if (candidateDirection.sqrMagnitude <= float.Epsilon)
            {
                return;
            }

            if (_trySwitchTargetFunc.Invoke(_playerT.position, candidateDirection.normalized)
                && _lockOnState == CameraLockOnState.LockOnAuto)
            {
                // 視野外の対象へ切り替えた直後も追従できるよう、既存の猶予だけを更新する。
                // 自動ロックの非命中タイマーと、手動ロックの継続条件は変えない。
                _autoLockOnReleaseTracker.ExtendViewportGrace();
            }
        }

        /// <summary>
        ///     強い視点操作をした向きにいる敵のうち、画面中心に最も近い敵への切り替えを試みる。
        ///     スマホだけで行う。PC・コントローラーには切り替えボタンがあるため、従来どおり解除する。
        /// </summary>
        /// <returns> 別の敵へ切り替えた場合は true。 </returns>
        private bool TrySwitchTargetByStrongLook()
        {
            if (!IS_STRONG_LOOK_SWITCH_ENABLED || _trySwitchTargetInScreenDirectionFunc == null || _camera == null)
            {
                return false;
            }

            if (!_trySwitchTargetInScreenDirectionFunc.Invoke(_autoLockOnReleaseTracker.LookDirection, _worldToViewportFunc))
            {
                return false;
            }

            // 続けて切り替わらないよう視点操作の蓄積を消し、視野外の対象へ切り替えた直後も追従できるよう猶予を与える。
            _autoLockOnReleaseTracker.ResetOnLookSwitch();
            return true;
        }

        /// <summary>
        ///     ワールド座標をカメラのビューポート座標へ変換する。z はカメラからの奥行き。
        /// </summary>
        /// <param name="worldPosition"> ワールド座標。 </param>
        /// <returns> ビューポート座標。 </returns>
        private Vector3 WorldToViewportPoint(Vector3 worldPosition)
        {
            return _camera.WorldToViewportPoint(worldPosition);
        }

        /// <summary>
        ///     ロックオン対象が有効ビューポート内にあるかを返す。
        ///     カメラを取得できない場合は、視野外による解除を行わないよう範囲内として扱う。
        /// </summary>
        /// <param name="targetPosition"> 現在のロックオン対象座標。 </param>
        /// <returns> 範囲内として扱う場合は true。 </returns>
        private bool IsTargetWithinViewport(in Vector3 targetPosition)
        {
            return _camera == null || _lockOnRangeChecker.IsWithinRange(_camera, targetPosition);
        }

        /// <summary>
        ///     現在ロックオン状態であるかを返す。
        /// </summary>
        /// <returns> ロックオン中の場合は true。</returns>
        private bool IsLockOn()
        {
            return _lockOnState != CameraLockOnState.Free;
        }

        /// <summary>
        ///     カメラ設定と設定画面の反転に基づき、入力の垂直・水平反転を適用する。
        ///     両方で反転している場合は元の向きに戻る。
        /// </summary>
        /// <param name="input"> 反転前の入力値。</param>
        /// <returns> 反転処理後の入力値。</returns>
        private Vector2 ApplyInvert(Vector2 input)
        {
            bool isSettingInvertVertical = _environmentSettingsViewModel?.IsCameraInvertVertical.CurrentValue ?? false;
            bool isSettingInvertHorizontal = _environmentSettingsViewModel?.IsCameraInvertHorizontal.CurrentValue ?? false;

            if (_viewSettings.IsInvertVertical != isSettingInvertVertical)
            {
                input.y = -input.y;
            }

            if (_viewSettings.IsInvertHorizontal != isSettingInvertHorizontal)
            {
                input.x = -input.x;
            }

            return input;
        }

        /// <summary>
        ///     カメラ操作に使用する入力値と、発生中のシェイクを初期化します。
        /// </summary>
        private void ClearInputState()
        {
            _input = Vector2.zero;
            _moveInput = Vector2.zero;

            // 外部制御への切り替えや位置リセットをまたいで揺れが残らないようにする。
            _shakeCalculator?.Reset();
            _fovPunchCalculator?.Cancel();
            ApplyFovPunch();
        }

        /// <summary>
        ///     カメラのロックオン状態を表す enum。
        /// </summary>
        private enum CameraLockOnState : byte
        {
            Free,
            LockOnAuto,
            LockOnManual,
        }
    }
}
