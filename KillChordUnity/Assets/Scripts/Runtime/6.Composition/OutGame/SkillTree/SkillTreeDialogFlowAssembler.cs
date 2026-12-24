using KillChord.Runtime.Adaptor.OutGame.SkillTree;
using KillChord.Runtime.InfraStructure.OutGame.SkillTree;
using KillChord.Runtime.View.OutGame.SkillTree;
using KillChord.Runtime.View.Persistent.Load;
using SymphonyFramework.PartituraModule;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.OutGame.SkillTree
{
    /// <summary>
    ///     スキル解放・解放確認・リセット・プレビューの各ダイアログ操作と、解放演出の再生を組み立てるクラス。
    /// </summary>
    internal sealed class SkillTreeDialogFlowAssembler
    {
        /// <summary> 保存失敗を伝える通知のUICommonエントリです。 </summary>
        private const string SAVE_FAILED_NOTIFICATION_ENTRY = "ui.notification.save_failed";

        private SkillTreeController _skillTreeController;
        private UnlockConfirmDialogView _unlockConfirmDialogView;
        private SkillTreeResetDialogView _skillTreeResetDialogView;
        private PreviewVideoScreenView _previewVideoScreenView;
        private SkillDetailScreenView _skillDetailScreenView;
        private SkillTreeViewportView _skillTreeViewportView;
        private SkillTreeUnlockPerformanceView _unlockPerformanceView;
        private SkillTreeInteractionAssembler _interactionAssembler;
        private CancellationToken _destroyCancellationToken;
        private CancellationTokenSource _cts;
        private bool _skipUnlockConfirmation;
        private bool _isBound;

        /// <summary>
        ///     処理に必要な依存を束ねます。
        /// </summary>
        /// <param name="skillTreeController"> スキルツリーコントローラーです。 </param>
        /// <param name="unlockConfirmDialogView"> 解放確認ダイアログViewです。 </param>
        /// <param name="skillTreeResetDialogView"> スキルツリーリセットダイアログViewです。 </param>
        /// <param name="previewVideoScreenView"> プレビュー動画画面Viewです。 </param>
        /// <param name="skillDetailScreenView"> スキル詳細画面Viewです。 </param>
        /// <param name="skillTreeViewportView"> スキルツリーのビューポートViewです。 </param>
        /// <param name="unlockPerformanceView"> 解放演出Viewです。 </param>
        /// <param name="interactionAssembler"> 開閉状態とフォーカススコープを共有するインタラクション組み立てクラスです。 </param>
        /// <param name="destroyCancellationToken"> 呼び出し元コンポーネントの破棄に連動するキャンセルトークンです。 </param>
        public void Bind(
            SkillTreeController skillTreeController,
            UnlockConfirmDialogView unlockConfirmDialogView,
            SkillTreeResetDialogView skillTreeResetDialogView,
            PreviewVideoScreenView previewVideoScreenView,
            SkillDetailScreenView skillDetailScreenView,
            SkillTreeViewportView skillTreeViewportView,
            SkillTreeUnlockPerformanceView unlockPerformanceView,
            SkillTreeInteractionAssembler interactionAssembler,
            CancellationToken destroyCancellationToken)
        {
            _skillTreeController = skillTreeController;
            _unlockConfirmDialogView = unlockConfirmDialogView;
            _skillTreeResetDialogView = skillTreeResetDialogView;
            _previewVideoScreenView = previewVideoScreenView;
            _skillDetailScreenView = skillDetailScreenView;
            _skillTreeViewportView = skillTreeViewportView;
            _unlockPerformanceView = unlockPerformanceView;
            _interactionAssembler = interactionAssembler;
            _destroyCancellationToken = destroyCancellationToken;
            _isBound = true;
        }

        /// <summary>
        ///     束ねた依存を解放します。
        /// </summary>
        public void Unbind()
        {
            _skillTreeController = null;
            _unlockConfirmDialogView = null;
            _skillTreeResetDialogView = null;
            _previewVideoScreenView = null;
            _skillDetailScreenView = null;
            _skillTreeViewportView = null;
            _unlockPerformanceView = null;
            _interactionAssembler = null;
            _cts = null;
            _skipUnlockConfirmation = false;
            _isBound = false;
        }

        /// <summary>
        ///     リセット処理などで用いるキャンセルトークンソースを設定します。
        /// </summary>
        /// <param name="cts"> 呼び出し元が管理するキャンセルトークンソースです。 </param>
        public void SetCancellationTokenSource(CancellationTokenSource cts)
        {
            _cts = cts;
        }

        /// <summary>
        ///     スキルを解放する時の処理です。
        /// </summary>
        public void HandleSkillUnlocked()
        {
            PlayUnlockCameraWorkIfNeeded();
            _skillTreeController.OnSkillUnlocked();
        }

        /// <summary>
        ///     スキル解放の確認ダイアログを表示する時の処理です。
        /// </summary>
        public void HandleSkillUnlockConfirmationRequested()
        {
            if (_skipUnlockConfirmation)
            {
                PlayUnlockCameraWorkIfNeeded();
                _skillTreeController.OnSkillUnlocked();
                return;
            }

            _unlockConfirmDialogView.Show(_skillTreeController.GetUnlockConfirmation());
            _interactionAssembler.SetUnlockConfirmOpen(true);
            _interactionAssembler.DialogNavigationScope.Activate(_unlockConfirmDialogView.DialogRoot);
        }

        /// <summary>
        ///     解放確認ダイアログで解放が確定された時の処理です。
        /// </summary>
        public void HandleSkillUnlockConfirmed()
        {
            if (_unlockConfirmDialogView.IsSkipConfirmationChecked)
            {
                _skipUnlockConfirmation = true;
            }

            PlayUnlockCameraWorkIfNeeded();
            _skillTreeController.OnSkillUnlocked();
            _unlockConfirmDialogView.Hide();
            _interactionAssembler.SetUnlockConfirmOpen(false);
            _interactionAssembler.DialogNavigationScope.Deactivate();

            // 解放が確定すると解放ボタンが無効化されパネル内に操作できる要素が
            // 無くなるため、情報パネル自体を閉じてスキルツリー側へフォーカスを戻す。
            _interactionAssembler.HandleSkillDetailClosed(0);
        }

        /// <summary>
        ///     コントローラーのキャンセル操作で解放確認ダイアログが閉じられた時の処理です。
        /// </summary>
        public void HandleUnlockConfirmDialogCancelledHandler()
        {
            _interactionAssembler.SetUnlockConfirmOpen(false);
            _interactionAssembler.DialogNavigationScope.Deactivate();
        }

        /// <summary>
        ///     スキルツリーリセットの確認ダイアログを表示する。
        /// </summary>
        public void HandleSkillTreeResetRequested()
        {
            int refundPoints = _skillTreeController.GetResetRefundPoints();
            _skillTreeResetDialogView.Show(refundPoints);
            _interactionAssembler.DialogNavigationScope.Activate(_skillTreeResetDialogView.DialogRoot);
        }

        /// <summary>
        ///     スキルツリーリセットを確定して保存する。
        /// </summary>
        public async void HandleSkillTreeResetConfirmed()
        {
            try
            {
                // 実行中は二重に押されないよう、ダイアログの操作を止める。
                SkillTreeResetDialogView dialogView = _skillTreeResetDialogView;
                SkillTreeController controller = _skillTreeController;
                if (dialogView == null || controller == null || _cts == null)
                {
                    return;
                }

                dialogView.SetInteractionEnabled(false);
                bool isSucceeded;
                // リセットを行い、ダイアログがそのままであれば操作を戻す。
                try
                {
                    isSucceeded = await controller.ResetSkillTreeAsync(_cts.Token);
                }
                finally
                {
                    if (_isBound && ReferenceEquals(dialogView, _skillTreeResetDialogView))
                    {
                        dialogView.SetInteractionEnabled(true);
                    }
                }

                // 成功した場合は、ダイアログと詳細を閉じて初期表示に戻す。
                if (!_isBound || !isSucceeded || !ReferenceEquals(dialogView, _skillTreeResetDialogView))
                {
                    return;
                }

                dialogView.Hide();
                _interactionAssembler.SetSkillDetailOpen(false);
                _interactionAssembler.SetUnlockConfirmOpen(false);
                _unlockConfirmDialogView?.Hide();
                _interactionAssembler.DialogNavigationScope.Deactivate();
                _interactionAssembler.SkillDetailNavigationScope.Deactivate();
                _skillDetailScreenView?.HideImmediately();
                dialogView.SetResetButtonVisible(true);
                _skillTreeViewportView?.ClearFocusZoom();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        /// <summary>
        ///     スキルツリーリセットをキャンセルする。
        /// </summary>
        public void HandleSkillTreeResetCancelled()
        {
            _skillTreeResetDialogView.Hide();
            _interactionAssembler.DialogNavigationScope.Deactivate();
        }

        /// <summary>
        ///     プレビュー動画再生ボタン押下時の処理です。
        /// </summary>
        public void HandlePreviewButtonClicked()
        {
            _skillTreeController.OnPreviewButtonClicked();
        }

        /// <summary>
        ///     プレビュー動画画面を閉じるボタン押下時の処理です。
        /// </summary>
        public void HandlePreviewClosed()
        {
            _previewVideoScreenView.Hide();
        }

        /// <summary>
        ///     スキル解放データの保存に失敗したことを、中央の通知でプレイヤーへ伝えます。
        /// </summary>
        public async void HandleUnlockSaveFailed()
        {
            try
            {
                // 通知を表示できない場合は、コントローラー側のログだけに任せる。
                if (!Partitura.TryGet(out EventNotificationView notificationView)
                    || notificationView == null
                    || notificationView.IsVisible
                    || !notificationView.isActiveAndEnabled)
                {
                    return;
                }

                try
                {
                    await notificationView.ShowAsync(SAVE_FAILED_NOTIFICATION_ENTRY, _destroyCancellationToken);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
            catch (OperationCanceledException)
            {
                // 中断は正常系として扱う。
            }
            catch (Exception unexpectedException)
            {
                Debug.LogException(unexpectedException);
            }
        }

        /// <summary>
        ///     複数ノードを一度に解放する場合、解放パス全体が見えるカメラワークを再生します。
        /// </summary>
        public void PlayUnlockCameraWorkIfNeeded()
        {
            IReadOnlyList<int> pendingUnlockNodeIds = _skillTreeController.GetPendingUnlockNodeIds();
            if (pendingUnlockNodeIds.Count <= 1 || _unlockPerformanceView == null)
            {
                return;
            }

            _unlockPerformanceView.PlayIfNeeded(
                pendingUnlockNodeIds.Count,
                _skillTreeController.GetUnlockCameraFramingNodeIds(),
                _skillTreeController.SelectedNodeId);
        }

        /// <summary>
        ///     連続解放演出の再生中であれば、入力を合図にノード演出とカメラワークを即座に完了させます。
        /// </summary>
        /// <returns> 何らかの演出をスキップした場合はtrue。 </returns>
        public bool TrySkipUnlockPerformance()
        {
            bool skippedNodeAnimation = _skillTreeController.SkipUnlockAnimation();
            bool skippedCameraWork = _unlockPerformanceView != null
                && _unlockPerformanceView.TrySkip(_skillTreeController.SelectedNodeId);

            return skippedNodeAnimation || skippedCameraWork;
        }
    }
}
