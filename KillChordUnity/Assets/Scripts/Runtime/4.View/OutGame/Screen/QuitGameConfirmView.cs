using KillChord.Runtime.View.OutGame.Common;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.Persistent.Localization;
using System;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.Screen
{
    /// <summary>
    ///     設定メニューの「ゲーム終了」ボタンと、その確認ダイアログを扱うView。
    ///     終了の決定は <see cref="OutGameUIEvent.OnQuitGameRequested"/> で通知し、終了の処理は持たない。
    /// </summary>
    public sealed class QuitGameConfirmView : IDisposable
    {
        /// <summary>
        ///     ボタンとダイアログの要素を取得して初期化する。
        /// </summary>
        /// <param name="rootElement"> 設定画面のルート要素。 </param>
        /// <param name="outGameUIEvent"> 終了要求を通知するアウトゲームのUIイベント。 </param>
        /// <param name="isQuitSupported"> この端末でゲームを終了できる場合は true。false の場合はボタンを隠す。 </param>
        public QuitGameConfirmView(VisualElement rootElement, OutGameUIEvent outGameUIEvent, bool isQuitSupported)
        {
            if (rootElement == null)
            {
                throw new ArgumentNullException(nameof(rootElement));
            }

            _outGameUIEvent = outGameUIEvent
                ?? throw new ArgumentNullException(nameof(outGameUIEvent));
            _quitGameButton = Require<Button>(rootElement, QUIT_GAME_BUTTON_NAME);
            _dialog = Require<VisualElement>(rootElement, QUIT_GAME_DIALOG_NAME);
            _confirmButton = Require<Button>(rootElement, CONFIRM_QUIT_GAME_BUTTON_NAME);
            _cancelButton = Require<Button>(rootElement, CANCEL_QUIT_GAME_BUTTON_NAME);
            Label message = Require<Label>(rootElement, QUIT_GAME_MESSAGE_NAME);

            _quitGameButton.style.display = isQuitSupported ? DisplayStyle.Flex : DisplayStyle.None;
            _quitGameButton.Add(new PowerIconElement());
            _quitGameButton.AddToClassList(BTN_SCALE_FEEDBACK_CLASS_NAME);

            // MakeNavigable() で他のボタンと同じフォーカス枠を出し、
            // RegisterActivation() でクリックとコントローラーの決定操作を1つの処理へまとめる。
            _quitGameButton.MakeNavigable();
            _confirmButton.MakeNavigable();
            _cancelButton.MakeNavigable();
            _quitGameButtonActivation = _quitGameButton.RegisterActivation(ShowDialog);
            _confirmButtonActivation = _confirmButton.RegisterActivation(RequestQuitGame);
            _cancelButtonActivation = _cancelButton.RegisterActivation(HideDialog);

            _localizedTexts = new[]
            {
                new LocalizedElementText(
                    UI_COMMON_TABLE, "ui.setting.quit_game_message", text => message.text = text, "ゲームを終了しますか？"),
                new LocalizedElementText(
                    UI_COMMON_TABLE, "ui.setting.confirm_quit_game", text => _confirmButton.text = text, "終了する"),
                new LocalizedElementText(
                    UI_COMMON_TABLE, "ui.setting.cancel_quit_game", text => _cancelButton.text = text, "キャンセル"),
            };

            ResetDialog();
        }

        /// <summary> 確認ダイアログを表示している間は true。 </summary>
        public bool IsDialogVisible => _isDialogVisible;

        /// <summary>
        ///     確認ダイアログを閉じ、ゲーム終了ボタンへフォーカスを戻す。
        /// </summary>
        public void HideDialog()
        {
            if (!_isDialogVisible)
            {
                return;
            }

            _isDialogVisible = false;
            _dialogNavigationScope.Deactivate();
            _dialog.style.display = DisplayStyle.None;
            _quitGameButton.Focus();
        }

        /// <summary>
        ///     確認ダイアログを閉じた初期状態へ戻す。
        /// </summary>
        public void ResetDialog()
        {
            _isDialogVisible = false;
            _dialogNavigationScope.Deactivate();
            _dialog.style.display = DisplayStyle.None;
            _confirmButton.SetEnabled(true);
            _cancelButton.SetEnabled(true);
        }

        /// <summary>
        ///     登録したコールバックとローカライズの購読を解除する。
        /// </summary>
        public void Dispose()
        {
            _quitGameButtonActivation?.Dispose();
            _confirmButtonActivation?.Dispose();
            _cancelButtonActivation?.Dispose();
            _dialogNavigationScope.Deactivate();
            foreach (LocalizedElementText localizedText in _localizedTexts)
            {
                localizedText.Dispose();
            }
        }

        private const string QUIT_GAME_BUTTON_NAME = "QuitGameButton";
        private const string QUIT_GAME_DIALOG_NAME = "QuitGameDialog";
        private const string QUIT_GAME_MESSAGE_NAME = "QuitGameMessage";
        private const string CONFIRM_QUIT_GAME_BUTTON_NAME = "ConfirmQuitGameButton";
        private const string CANCEL_QUIT_GAME_BUTTON_NAME = "CancelQuitGameButton";
        private const string BTN_SCALE_FEEDBACK_CLASS_NAME = "btn-scale-feedback";
        private const string UI_COMMON_TABLE = "UICommon";

        /// <summary> 確認ダイアログ表示中、フォーカスをダイアログ内へ閉じ込める。 </summary>
        private readonly ModalNavigationScope _dialogNavigationScope = new();

        private readonly OutGameUIEvent _outGameUIEvent;
        private readonly Button _quitGameButton;
        private readonly VisualElement _dialog;
        private readonly Button _confirmButton;
        private readonly Button _cancelButton;
        private readonly IDisposable _quitGameButtonActivation;
        private readonly IDisposable _confirmButtonActivation;
        private readonly IDisposable _cancelButtonActivation;
        private readonly LocalizedElementText[] _localizedTexts;
        private bool _isDialogVisible;

        /// <summary>
        ///     ゲーム終了の確認ダイアログを表示する。
        /// </summary>
        private void ShowDialog()
        {
            _isDialogVisible = true;
            _dialog.style.display = DisplayStyle.Flex;
            _confirmButton.SetEnabled(true);
            _cancelButton.SetEnabled(true);

            // 背面の設定項目へフォーカスが抜けないようにする。
            _dialogNavigationScope.Activate(_dialog);

            // 誤操作で終了しないよう、取消ボタンを既定のフォーカス先にする。
            _cancelButton.FocusDeferred();
        }

        /// <summary>
        ///     ゲームの終了を要求する。
        /// </summary>
        private void RequestQuitGame()
        {
            if (!_isDialogVisible)
            {
                return;
            }

            _confirmButton.SetEnabled(false);
            _cancelButton.SetEnabled(false);
            _outGameUIEvent.OnQuitGameRequested?.Invoke();
        }

        /// <summary>
        ///     必須UI要素を取得する。
        /// </summary>
        private static T Require<T>(VisualElement rootElement, string elementName)
            where T : VisualElement
        {
            return rootElement.Q<T>(elementName)
                ?? throw new InvalidOperationException(
                    $"[{nameof(QuitGameConfirmView)}] {elementName} が見つかりませんでした。");
        }
    }
}
