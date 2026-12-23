using KillChord.Runtime.Adaptor.Persistent.Input;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace KillChord.Runtime.View.Persistent.Input
{
    /// <summary>
    ///     入力イベントを受け取り、InputContextを生成して外部に通知するクラス。
    /// </summary>
    [RequireComponent(typeof(PlayerInput), typeof(EventSystem), typeof(InputSystemUIInputModule))]
    [AddComponentMenu("KillChord/View/Input/PlayerInputView")]
    public class PlayerInputView : MonoBehaviour
    {
        /// <summary>
        ///     入力通知に使用する時刻の取得元を設定する。
        /// </summary>
        public void Initialize(InputTimestampProvider timestampProvider)
        {
            _timestampProvider = timestampProvider;
        }

        // イベント群。
        /// <summary> オプション入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnOptionInput;

        /// <summary> 決定入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnSubmitInput;
        /// <summary> キャンセル入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnCancelInput;

        /// <summary> 回避入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnDodgeInput;
        /// <summary> モバイル仮想スティックの方向付き回避入力を通知するイベント。 </summary>
        public event Action<InputContext<Vector2>> OnMobileDodgeFlickInput;
        /// <summary> 攻撃入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnAttackInput;
        /// <summary> 移動入力を通知するイベント。 </summary>
        public event Action<InputContext<Vector2>> OnMoveInput;
        /// <summary> マウスによる視点入力を通知するイベント。 </summary>
        public event Action<InputContext<Vector2>> OnLookMouseInput;
        /// <summary> ゲームパッドによる視点入力を通知するイベント。 </summary>
        public event Action<InputContext<Vector2>> OnLookGamepadInput;
        /// <summary> ロックオン入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnLockOnInput;
        /// <summary> ロックオン対象切り替え入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnLockOnSelectInput;
        /// <summary> モバイルの視点入力を通知するイベント。 </summary>
        public event Action<InputContext<Vector2>> OnMobileLookInput;

        /// <summary> モバイルのロックオン対象切り替え入力を通知するイベント。 </summary>
        public event Action<float> OnMobileLockOnSelectInput;

        /// <summary> シナリオのテキスト送り入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnScenarioAdvanceInput;
        /// <summary> シナリオの早送り入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnScenarioFastForwardInput;
        /// <summary> シナリオの一時停止入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnScenarioPauseInput;
        /// <summary> シナリオのスキップ入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnScenarioSkipInput;
        /// <summary> シナリオのオート送り入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnScenarioAutoInput;
        /// <summary> シナリオの UI 非表示入力を通知するイベント。 </summary>
        public event Action<InputContext<float>> OnScenarioHideUIInput;

        /// <summary>
        ///     オプション入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnOption(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.Option, context, time);
            OnOptionInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     決定入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnSubmit(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.Submit, context, time);
            OnSubmitInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     キャンセル入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnCancel(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.Cancel, context, time);
            OnCancelInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     回避入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnDodge(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.Dodge, context, time);
            OnDodgeInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     攻撃入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnAttack(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.Attack, context, time);
            OnAttackInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     移動入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnMove(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<Vector2> inputContext = new InputContext<Vector2>(
                InputActionKind.Move, context, time);
            OnMoveInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     視点入力を受け取り、入力デバイスに応じてマウスまたはゲームパッドの視点入力として通知する。
        /// </summary>
        public void OnLook(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<Vector2> inputContext = new InputContext<Vector2>(
                InputActionKind.Look, context, time);

            if (context.control?.device is Gamepad)
            {
                OnLookGamepadInput?.Invoke(inputContext);
            }
            else
            {
                OnLookMouseInput?.Invoke(inputContext);
            }
        }

        /// <summary>
        ///     ロックオン入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnLockOn(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();

            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.LockOn, context, time);
            OnLockOnInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     ロックオン対象切り替え入力を通知する。
        /// </summary>
        /// <param name="context"> Input System のコールバックコンテキスト。 </param>
        public void OnLockOnSelect(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.LockOnSelect, context, time);
            OnLockOnSelectInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     シナリオのテキスト送り入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnScenarioAdvance(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.ScenarioAdvance, context, time);
            OnScenarioAdvanceInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     シナリオの早送り入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnScenarioFastForward(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.ScenarioFastForward, context, time);
            OnScenarioFastForwardInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     シナリオの一時停止入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnScenarioPause(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.ScenarioPause, context, time);
            OnScenarioPauseInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     シナリオのスキップ入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnScenarioSkip(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.ScenarioSkip, context, time);
            OnScenarioSkipInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     シナリオのオート送り入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnScenarioAuto(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.ScenarioAuto, context, time);
            OnScenarioAutoInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     シナリオの UI 非表示入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnScenarioHideUI(InputAction.CallbackContext context)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                InputActionKind.ScenarioHideUI, context, time);
            OnScenarioHideUIInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     モバイルの画面ボタンの入力を受け取り、対応する入力として通知する。
        /// </summary>
        public void OnMobileButton(InputActionKind actionId, InputActionPhase phase, float value)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            Action<InputContext<float>> action = actionId switch
            {
                InputActionKind.Option => OnOptionInput,
                InputActionKind.Submit => OnSubmitInput,
                InputActionKind.Cancel => OnCancelInput,
                InputActionKind.Dodge => OnDodgeInput,
                InputActionKind.Attack => OnAttackInput,
                _ => null
            };

            if (action == null)
            {
                Debug.LogError($"[{nameof(PlayerInputView)}] Unsupported actionId: {actionId}");
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<float> inputContext = new InputContext<float>(
                actionId, value, phase, time);
            action?.Invoke(inputContext);
        }

        /// <summary>
        ///     モバイルの移動入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnMobileMove(InputActionPhase phase, Vector2 value)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<Vector2> inputContext = new InputContext<Vector2>(
                InputActionKind.Move, value, phase, time);
            OnMoveInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     モバイルの視点入力を受け取り、入力が有効なら通知する。
        /// </summary>
        public void OnMobileLook(InputActionPhase phase, Vector2 value)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<Vector2> inputContext = new InputContext<Vector2>(
                InputActionKind.Look, value, phase, time);
            OnMobileLookInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     モバイル仮想スティックの方向付き回避入力を通知する。
        /// </summary>
        /// <param name="direction"> 仮想スティック上のフリック方向。 </param>
        public void OnMobileDodgeFlick(in Vector2 direction)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            float time = _timestampProvider.GetCurrentTimestamp();
            InputContext<Vector2> inputContext = new InputContext<Vector2>(
                InputActionKind.Dodge,
                direction,
                InputActionPhase.Started,
                time);
            OnMobileDodgeFlickInput?.Invoke(inputContext);
        }

        /// <summary>
        ///     モバイルのロックオン対象切り替え入力を通知する。
        /// </summary>
        /// <param name="direction"> 左右方向を表す入力値。 </param>
        public void OnMobileLockOnSelect(float direction)
        {
            if (!IsInputNotifiable)
            {
                return;
            }

            OnMobileLockOnSelectInput?.Invoke(direction);
        }

        /// <summary> 設定済みのUI入力モジュールを利用できるかどうか。 </summary>
        public bool HasUIInputModule => _uiInputModule != null;

        /// <summary>
        ///     通知を先に禁止してUI入力を停止し、再開時はUI入力を有効にしてから通知を許可する。
        /// </summary>
        public void SetInputEnabled(bool isEnabled)
        {
            if (_isInputEnabled == isEnabled)
            {
                return;
            }

            _isInputEnabled = false;
            if (_uiInputModule != null)
            {
                _uiInputModule.enabled = isEnabled;
            }

            _isInputEnabled = isEnabled;
        }

        private const string OPTION_ACTION_NAME = "Option";
        private const string SUBMIT_ACTION_NAME = "Submit";
        private const string CANCEL_ACTION_NAME = "Cancel";
        private const string DODGE_ACTION_NAME = "Dodge";
        private const string ATTACK_ACTION_NAME = "Attack";
        private const string MOVE_ACTION_NAME = "Move";
        private const string LOOK_ACTION_NAME = "Look";
        private const string LOCK_ON_ACTION_NAME = "LockOn";
        private const string LOCK_ON_SELECT_ACTION_NAME = "LockOnSelect";
        private const string SCENARIO_ADVANCE_ACTION_NAME = "Advance";
        private const string SCENARIO_FAST_FORWARD_ACTION_NAME = "FastForward";
        private const string SCENARIO_PAUSE_ACTION_NAME = "Pause";
        private const string SCENARIO_SKIP_ACTION_NAME = "Skip";
        private const string SCENARIO_AUTO_ACTION_NAME = "Auto";
        private const string SCENARIO_HIDE_UI_ACTION_NAME = "HideUI";

        /// <summary> 入力を通知できるかどうか。時刻の取得元が渡される前（起動直後）の入力は、受け取る側の準備もできていないため通知しない。 </summary>
        private bool IsInputNotifiable => _isInputEnabled && _timestampProvider != null;

        private bool _isInputEnabled = true;
        private InputSystemUIInputModule _uiInputModule;
        private PlayerInput _playerInput;
        private InputTimestampProvider _timestampProvider;

        private InputAction _optionAction;

        private InputAction _submitAction;
        private InputAction _cancelAction;

        private InputAction _dodgeAction;
        private InputAction _attackAction;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _lockOnAction;
        private InputAction _lockOnSelectAction;

        private InputAction _scenarioAdvanceAction;
        private InputAction _scenarioFastForwardAction;
        private InputAction _scenarioPauseAction;
        private InputAction _scenarioSkipAction;
        private InputAction _scenarioAutoAction;
        private InputAction _scenarioHideUIAction;

        /// <summary>
        ///     入力とUI入力モジュール、および通知対象アクションを取得する。
        /// </summary>
        private void Awake()
        {
            if (TryGetComponent(out _playerInput))
            {
                _playerInput.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
                if (_playerInput.uiInputModule == null)
                {
                    _playerInput.uiInputModule = GetComponent<InputSystemUIInputModule>();
                }
            }
            else
            {
                Debug.LogError($"[{nameof(PlayerInputView)}] PlayerInputコンポーネントが見つかりませんでした。");
                return;
            }

            _uiInputModule = _playerInput.uiInputModule;
            CacheActions();
        }

        /// <summary>
        ///     各入力アクションにコールバックを登録する。
        /// </summary>
        private void OnEnable()
        {
            RegisterAction(_optionAction, OnOption);
            RegisterAction(_submitAction, OnSubmit);
            RegisterAction(_cancelAction, OnCancel);
            RegisterAction(_dodgeAction, OnDodge);
            RegisterAction(_attackAction, OnAttack);
            RegisterAction(_moveAction, OnMove);
            RegisterAction(_lookAction, OnLook);
            RegisterAction(_lockOnAction, OnLockOn);
            RegisterAction(_lockOnSelectAction, OnLockOnSelect);
            RegisterAction(_scenarioAdvanceAction, OnScenarioAdvance);
            RegisterAction(_scenarioFastForwardAction, OnScenarioFastForward);
            RegisterAction(_scenarioPauseAction, OnScenarioPause);
            RegisterAction(_scenarioSkipAction, OnScenarioSkip);
            RegisterAction(_scenarioAutoAction, OnScenarioAuto);
            RegisterAction(_scenarioHideUIAction, OnScenarioHideUI);
        }

        /// <summary>
        ///     各入力アクションからコールバックを解除する。
        /// </summary>
        private void OnDisable()
        {
            UnregisterAction(_optionAction, OnOption);
            UnregisterAction(_submitAction, OnSubmit);
            UnregisterAction(_cancelAction, OnCancel);
            UnregisterAction(_dodgeAction, OnDodge);
            UnregisterAction(_attackAction, OnAttack);
            UnregisterAction(_moveAction, OnMove);
            UnregisterAction(_lookAction, OnLook);
            UnregisterAction(_lockOnAction, OnLockOn);
            UnregisterAction(_lockOnSelectAction, OnLockOnSelect);
            UnregisterAction(_scenarioAdvanceAction, OnScenarioAdvance);
            UnregisterAction(_scenarioFastForwardAction, OnScenarioFastForward);
            UnregisterAction(_scenarioPauseAction, OnScenarioPause);
            UnregisterAction(_scenarioSkipAction, OnScenarioSkip);
            UnregisterAction(_scenarioAutoAction, OnScenarioAuto);
            UnregisterAction(_scenarioHideUIAction, OnScenarioHideUI);
        }

        /// <summary>
        ///     Actionをキャッシュして、後でイベントの登録と解除を行いやすくする。
        /// </summary>
        private void CacheActions()
        {
            InputActionAsset actions = _playerInput.actions;

            _optionAction = actions.FindAction($"{InputMapNames.COMMON}/{OPTION_ACTION_NAME}", true);
            _submitAction = actions.FindAction($"{InputMapNames.OUT_GAME}/{SUBMIT_ACTION_NAME}", true);
            _cancelAction = actions.FindAction($"{InputMapNames.OUT_GAME}/{CANCEL_ACTION_NAME}", true);
            _dodgeAction = actions.FindAction($"{InputMapNames.IN_GAME}/{DODGE_ACTION_NAME}", true);
            _attackAction = actions.FindAction($"{InputMapNames.IN_GAME}/{ATTACK_ACTION_NAME}", true);
            _moveAction = actions.FindAction($"{InputMapNames.IN_GAME}/{MOVE_ACTION_NAME}", true);
            _lookAction = actions.FindAction($"{InputMapNames.IN_GAME}/{LOOK_ACTION_NAME}", true);
            _lockOnAction = actions.FindAction($"{InputMapNames.IN_GAME}/{LOCK_ON_ACTION_NAME}", true);
            _lockOnSelectAction = actions.FindAction($"{InputMapNames.IN_GAME}/{LOCK_ON_SELECT_ACTION_NAME}", true);
            _scenarioAdvanceAction = actions.FindAction($"{InputMapNames.SCENARIO}/{SCENARIO_ADVANCE_ACTION_NAME}", true);
            _scenarioFastForwardAction = actions.FindAction($"{InputMapNames.SCENARIO}/{SCENARIO_FAST_FORWARD_ACTION_NAME}", true);
            _scenarioPauseAction = actions.FindAction($"{InputMapNames.SCENARIO}/{SCENARIO_PAUSE_ACTION_NAME}", true);
            _scenarioSkipAction = actions.FindAction($"{InputMapNames.SCENARIO}/{SCENARIO_SKIP_ACTION_NAME}", true);
            _scenarioAutoAction = actions.FindAction($"{InputMapNames.SCENARIO}/{SCENARIO_AUTO_ACTION_NAME}", true);
            _scenarioHideUIAction = actions.FindAction($"{InputMapNames.SCENARIO}/{SCENARIO_HIDE_UI_ACTION_NAME}", true);
        }

        /// <summary>
        ///     メソッドをInputactionに登録するためのヘルパーメソッド。
        /// </summary>
        /// <param name="action"></param>
        /// <param name="callback"></param>
        private static void RegisterAction(InputAction action, Action<InputAction.CallbackContext> callback)
        {
            action.started += callback;
            action.performed += callback;
            action.canceled += callback;
        }

        /// <summary>
        ///     メソッドをInputActionから解除するためのヘルパーメソッド。
        /// </summary>
        /// <param name="action"></param>
        /// <param name="callback"></param>
        private static void UnregisterAction(InputAction action, Action<InputAction.CallbackContext> callback)
        {
            action.started -= callback;
            action.performed -= callback;
            action.canceled -= callback;
        }
    }
}
