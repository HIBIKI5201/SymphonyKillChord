using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Player;
using KillChord.Runtime.Adaptor.InGame.StageSelect;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.Persistent.Environment;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using KillChord.Runtime.View.InGame.Mission;
using KillChord.Runtime.View.Persistent.Input;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KillChord.Runtime.Composition.InGame.Mission
{
    /// <summary>
    ///     チュートリアルの攻撃・スキルフィードバック表示と、目標ステップの説明ポップアップの構築・解体を担うクラスです。
    /// </summary>
    internal sealed class MissionPopupAndFeedbackAssembler
    {
        /// <summary>
        ///     コンストラクタです。
        /// </summary>
        /// <param name="owner"> ログの出力元として扱うオブジェクトです。 </param>
        /// <param name="missionStepPopupView"> 目標ステップの説明ポップアップを表示するビューです。未設定の場合はポップアップ機能を使用しません。 </param>
        /// <param name="tutorialAttackFeedbackView"> チュートリアルの色指定攻撃の成功・失敗を表示するビューです。未設定でもミッション進行は継続します。 </param>
        /// <param name="popupInputSuppressionDuration"> 説明ポップアップ表示直後にプレイヤー入力を無効化する秒数です。 </param>
        public MissionPopupAndFeedbackAssembler(
            Object owner,
            MissionStepPopupView missionStepPopupView,
            TutorialAttackFeedbackView tutorialAttackFeedbackView,
            float popupInputSuppressionDuration)
        {
            _owner = owner;
            _missionStepPopupView = missionStepPopupView;
            _tutorialAttackFeedbackView = tutorialAttackFeedbackView;
            _popupInputSuppressionDuration = popupInputSuppressionDuration;
        }

        /// <summary>
        ///     色指定攻撃とスキル課題の表示を成立通知へ結合します。表示参照不足は進行を妨げません。
        /// </summary>
        /// <param name="playerModuleContainer"> 攻撃Signalを保持するプレイヤーContainerです。 </param>
        /// <param name="attackActionClassifier"> 攻撃を拍子の攻撃とJust攻撃に分ける判定です。 </param>
        public void InitializeTutorialFeedback(
            PlayerModuleContainer playerModuleContainer,
            IAttackActionClassifier attackActionClassifier)
        {
            if (_tutorialAttackFeedbackView == null
                || playerModuleContainer.PlayerAttackSignal == null
                || !Partitura.TryGet(out SelectedBattleStageState selectedBattleStageState))
            {
                Debug.LogWarning($"[{nameof(MissionPopupAndFeedbackAssembler)}] 色指定攻撃の表示参照を取得できないため、フィードバック表示を省略します。", _owner);
                return;
            }

            _tutorialAttackFeedbackPresenter = new TutorialAttackFeedbackPresenter(
                playerModuleContainer.PlayerAttackSignal,
                () => Partitura.TryGet(out MissionRuntimeService mission) ? mission : null,
                selectedBattleStageState,
                _tutorialAttackFeedbackView,
                attackActionClassifier);
            _tutorialSkillFeedbackPresenter = new TutorialSkillFeedbackPresenter(
                () => Partitura.TryGet(out MissionRuntimeService mission) ? mission : null,
                selectedBattleStageState,
                _tutorialAttackFeedbackView);
        }

        /// <summary>
        ///     再初期化・終了・破棄時に攻撃・スキル購読と表示中のフィードバックを解放します。
        /// </summary>
        public void DisposeTutorialFeedback()
        {
            _tutorialSkillFeedbackPresenter?.Dispose();
            _tutorialSkillFeedbackPresenter = null;
            _tutorialAttackFeedbackPresenter?.Dispose();
            _tutorialAttackFeedbackPresenter = null;
            if (_tutorialAttackFeedbackView != null)
            {
                _tutorialAttackFeedbackView.ClearFeedback();
            }
        }

        /// <summary>
        ///     説明ポップアップのControllerを作り、閉じる入力を結びます。
        /// </summary>
        /// <param name="missionRuntimeService"> ミッション実行サービスです。 </param>
        /// <param name="missionEventController"> ミッションイベントのControllerです。 </param>
        /// <param name="clearCondition"> クリア条件です。 </param>
        /// <param name="inputSuppressionState"> ポップアップ表示直後のプレイヤー入力抑制状態です。 </param>
        /// <returns> ポップアップのビューが設定されており、Controllerを作った場合はtrue。 </returns>
        public bool TryCreatePopupController(
            MissionRuntimeService missionRuntimeService,
            MissionEventController missionEventController,
            ObjectiveSequenceClearCondition clearCondition,
            PlayerInputSuppressionState inputSuppressionState)
        {
            if (_missionStepPopupView == null)
            {
                return false;
            }

            BindPopupEnvironmentSettings();
            _popupController = new MissionStepPopupController(
                missionRuntimeService,
                missionEventController,
                clearCondition,
                CreatePopupView(),
                inputSuppressionState,
                _popupInputSuppressionDuration);
            BindPopupConfirmInputs();
            return true;
        }

        /// <summary>
        ///     説明ポップアップのControllerと、画面タップ入力を破棄します。
        /// </summary>
        public void DisposePopup()
        {
            UnbindPopupConfirmInputs();
            _popupController?.Dispose();
            _popupController = null;
            _mobileTapPopupConfirmInput?.Dispose();
            _mobileTapPopupConfirmInput = null;
        }

        /// <summary>
        ///     説明ポップアップの決定ボタンの案内を、環境設定のボタン配置に合わせます。
        ///     環境設定を取得できない場合は、入力と同じく既定の日本式で表示します。
        /// </summary>
        private void BindPopupEnvironmentSettings()
        {
            _missionStepPopupView.BindEnvironmentSettings(
                Partitura.TryGet(out EnvironmentSettingsModuleContainer environmentSettingsContainer)
                    ? environmentSettingsContainer.ViewModel
                    : null);
        }

        /// <summary>
        ///     説明ポップアップのViewを生成します。
        ///     スマートフォンでは、表示中に画面のタップを受け付けるデコレータで包みます。
        /// </summary>
        /// <returns> ポップアップ表示に使用するViewです。 </returns>
        private IMissionStepPopupView CreatePopupView()
        {
#if UNITY_ANDROID || UNITY_IOS
            // スマホ用UIが無効な環境では、従来どおりポップアップのみを表示する。
            MobileInput mobileInput = Object.FindAnyObjectByType<MobileInput>();
            if (mobileInput != null
                && mobileInput.gameObject.activeInHierarchy)
            {
                _mobileTapPopupConfirmInput = MobileTapPopupConfirmInput.Create();
                return new MobileTapPopupViewDecorator(_missionStepPopupView, _mobileTapPopupConfirmInput);
            }
#endif
            return _missionStepPopupView;
        }

        /// <summary>
        ///     説明ポップアップを閉じる入力(PCのUI決定ボタン、スマホの画面タップ)をControllerへ結びます。
        /// </summary>
        private void BindPopupConfirmInputs()
        {
            if (Partitura.TryGet(out PlayerInputView playerInputView)
                && playerInputView.TryGetComponent(out PlayerInput playerInput))
            {
                _popupSubmitInput = new PopupSubmitInput(playerInput);
                _popupSubmitInput.OnSubmitted += _popupController.HandleSubmitInput;
            }
            else
            {
                Debug.LogWarning(
                    $"[{nameof(MissionPopupAndFeedbackAssembler)}] PlayerInputを取得できないため、決定ボタンで説明ポップアップを閉じられません。",
                    _owner);
            }

            if (_mobileTapPopupConfirmInput != null)
            {
                _mobileTapPopupConfirmInput.OnTapped += _popupController.HandleScreenTap;
            }
        }

        /// <summary>
        ///     説明ポップアップを閉じる入力の購読を解除します。
        /// </summary>
        private void UnbindPopupConfirmInputs()
        {
            if (_popupSubmitInput != null)
            {
                _popupSubmitInput.OnSubmitted -= _popupController.HandleSubmitInput;
                _popupSubmitInput.Dispose();
                _popupSubmitInput = null;
            }

            if (_mobileTapPopupConfirmInput != null && _popupController != null)
            {
                _mobileTapPopupConfirmInput.OnTapped -= _popupController.HandleScreenTap;
            }
        }

        private readonly Object _owner;
        private readonly MissionStepPopupView _missionStepPopupView;
        private readonly TutorialAttackFeedbackView _tutorialAttackFeedbackView;
        private readonly float _popupInputSuppressionDuration;

        private TutorialAttackFeedbackPresenter _tutorialAttackFeedbackPresenter;
        private TutorialSkillFeedbackPresenter _tutorialSkillFeedbackPresenter;
        private MissionStepPopupController _popupController;
        private MobileTapPopupConfirmInput _mobileTapPopupConfirmInput;
        private PopupSubmitInput _popupSubmitInput;
    }
}
