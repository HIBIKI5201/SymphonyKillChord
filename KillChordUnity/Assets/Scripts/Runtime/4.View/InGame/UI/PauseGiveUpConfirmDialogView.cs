using R3;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KillChord.Runtime.View.InGame.UI
{
    /// <summary>
    ///     ポーズ画面で「ステージをあきらめる」を押したときに出す確認ダイアログのView。
    ///     決定・取消をイベントとして通知するだけで、遷移の処理は持たない。
    /// </summary>
    [AddComponentMenu("KillChord/View/UI/PauseGiveUpConfirmDialogView")]
    public sealed class PauseGiveUpConfirmDialogView : MonoBehaviour
    {
        /// <summary> あきらめることが決定された時に発火するイベント。 </summary>
        public event Action OnConfirmed;

        /// <summary> ダイアログが取り消されて閉じた時に発火するイベント。 </summary>
        public event Action OnCancelled;

        /// <summary> ダイアログを開いている間はtrue。 </summary>
        public bool IsOpen => _isOpen;

        /// <summary>
        ///     ポーズ画面のViewModelを購読し、ダイアログの文言を表示へ反映する。
        /// </summary>
        /// <param name="viewModel"> 文言を持つポーズ画面のViewModel。 </param>
        public void Bind(PauseWindowViewModel viewModel)
        {
            Unbind();
            if (viewModel == null)
            {
                throw new ArgumentNullException(nameof(viewModel));
            }

            _subscriptions = new CompositeDisposable();
            SubscribeLabel(viewModel.GiveUpConfirmMessage, _messageText);
            SubscribeLabel(viewModel.GiveUpConfirmLabel, _confirmButtonText);
            SubscribeLabel(viewModel.GiveUpCancelLabel, _cancelButtonText);

            if (_confirmButton != null)
            {
                _confirmButton.onClick.AddListener(HandleConfirmButtonClicked);
            }

            if (_cancelButton != null)
            {
                _cancelButton.onClick.AddListener(Cancel);
            }
        }

        /// <summary>
        ///     既存UI入力モジュールの取消操作を購読し、開いている間はダイアログを取り消す操作として扱う。
        /// </summary>
        /// <param name="inputModule"> 決定・取消を管理する既存UI入力モジュールです。 </param>
        public void BindCancelInput(InputSystemUIInputModule inputModule)
        {
            UnbindCancelInput();
            _cancelAction = inputModule != null ? inputModule.cancel?.action : null;
            if (_cancelAction != null)
            {
                _cancelAction.performed += HandleCancelInputHandler;
            }
        }

        /// <summary>
        ///     購読とボタンの結びつきを解除する。
        /// </summary>
        public void Unbind()
        {
            _subscriptions?.Dispose();
            _subscriptions = null;
            if (_confirmButton != null)
            {
                _confirmButton.onClick.RemoveListener(HandleConfirmButtonClicked);
            }

            if (_cancelButton != null)
            {
                _cancelButton.onClick.RemoveListener(Cancel);
            }
        }

        /// <summary>
        ///     取消操作の購読を解除する。
        /// </summary>
        public void UnbindCancelInput()
        {
            if (_cancelAction != null)
            {
                _cancelAction.performed -= HandleCancelInputHandler;
            }

            _cancelAction = null;
        }

        /// <summary>
        ///     ダイアログを開き、誤操作を防ぐため取消ボタンを選択する。
        /// </summary>
        public void Open()
        {
            _isOpen = true;
            _isCancelPending = false;
            _openedFrame = Time.frameCount;
            gameObject.SetActive(true);
            SelectButton(_cancelButton);
        }

        /// <summary>
        ///     ダイアログを取り消して閉じる。
        /// </summary>
        public void Cancel()
        {
            if (!_isOpen)
            {
                return;
            }

            CloseWithoutNotify();
            OnCancelled?.Invoke();
        }

        /// <summary>
        ///     通知を出さずにダイアログを閉じる。ポーズ解除などで画面ごと閉じる時に使う。
        /// </summary>
        public void CloseWithoutNotify()
        {
            _isOpen = false;
            _isCancelPending = false;
            gameObject.SetActive(false);
        }

        [SerializeField, Tooltip("確認の本文のテキストです。")]
        private TMP_Text _messageText;

        [SerializeField, Tooltip("あきらめることを決定するボタンです。")]
        private Button _confirmButton;

        [SerializeField, Tooltip("決定ボタンの文言のテキストです。")]
        private TMP_Text _confirmButtonText;

        [SerializeField, Tooltip("ダイアログを閉じてポーズ画面へ戻るボタンです。開いた時に選択されます。")]
        private Button _cancelButton;

        [SerializeField, Tooltip("取消ボタンの文言のテキストです。")]
        private TMP_Text _cancelButtonText;

        private CompositeDisposable _subscriptions;
        private InputAction _cancelAction;
        private bool _isOpen;
        private bool _isCancelPending;
        private int _openedFrame = -1;

        /// <summary>
        ///     開いた時と同じ取消操作では閉じないようにし、次のLateUpdateで閉じる。
        /// </summary>
        private void LateUpdate()
        {
            if (!_isCancelPending)
            {
                return;
            }

            _isCancelPending = false;
            Cancel();
        }

        /// <summary> 破棄時に購読を解除します。 </summary>
        private void OnDestroy()
        {
            UnbindCancelInput();
            Unbind();
        }

        /// <summary>
        ///     取消操作を受け取り、開いている間だけ閉じる予約をする。
        /// </summary>
        /// <param name="context"> UI取消操作の通知です。 </param>
        private void HandleCancelInputHandler(InputAction.CallbackContext context)
        {
            if (_isOpen && _openedFrame != Time.frameCount)
            {
                _isCancelPending = true;
            }
        }

        /// <summary>
        ///     決定ボタンのクリックを、あきらめる決定として通知する。
        /// </summary>
        private void HandleConfirmButtonClicked()
        {
            if (!_isOpen)
            {
                return;
            }

            CloseWithoutNotify();
            OnConfirmed?.Invoke();
        }

        /// <summary>
        ///     指定したボタンへEventSystemのフォーカスを移す。
        /// </summary>
        /// <param name="button"> フォーカス対象のボタン。 </param>
        private static void SelectButton(Button button)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || button == null || !button.IsActive() || !button.IsInteractable())
            {
                return;
            }

            eventSystem.SetSelectedGameObject(null);
            eventSystem.SetSelectedGameObject(button.gameObject);
        }

        /// <summary>
        ///     文言の変化をテキストへ反映する。
        /// </summary>
        /// <param name="label"> 文言の通知元。 </param>
        /// <param name="text"> 反映先のテキスト。 </param>
        private void SubscribeLabel(ReadOnlyReactiveProperty<string> label, TMP_Text text)
        {
            if (text == null)
            {
                return;
            }

            label.Subscribe(value => text.text = value).AddTo(_subscriptions);
        }
    }
}
