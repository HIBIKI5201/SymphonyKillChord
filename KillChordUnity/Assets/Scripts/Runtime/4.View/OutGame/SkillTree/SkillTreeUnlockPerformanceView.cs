using KillChord.Runtime.Adaptor.OutGame.SkillTree;
using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.SkillTree
{
    /// <summary>
    ///     複数ノードを一度に解放したときのカメラワークを再生するView。
    ///     解放パス全体が見えるよう一時的にズームし、ツリー以外のUIを隠し、演出後に元のフォーカスへ戻す。
    /// </summary>
    public sealed class SkillTreeUnlockPerformanceView : IDisposable
    {
        /// <summary>
        ///     演出に使う要素を受け取ります。
        /// </summary>
        /// <param name="scheduleRoot"> 復帰処理の予約に使う要素です。 </param>
        /// <param name="viewportView"> ズームとフォーカスを操作するビューポートです。 </param>
        /// <param name="hiddenElementsDuringCameraWork"> カメラワーク中に隠すツリー以外のUI要素です。 </param>
        public SkillTreeUnlockPerformanceView(
            VisualElement scheduleRoot,
            SkillTreeViewportView viewportView,
            IReadOnlyList<VisualElement> hiddenElementsDuringCameraWork)
        {
            _scheduleRoot = scheduleRoot ?? throw new ArgumentNullException(nameof(scheduleRoot));
            _viewportView = viewportView ?? throw new ArgumentNullException(nameof(viewportView));
            _hiddenElements = hiddenElementsDuringCameraWork ?? Array.Empty<VisualElement>();
        }

        /// <summary> カメラワークを再生中かどうかです。 </summary>
        public bool IsPlaying => _restoreItem != null;

        /// <summary>
        ///     解放するノードが2つ以上あるときだけ、解放パス全体を映すカメラワークを再生します。
        /// </summary>
        /// <param name="pendingUnlockCount"> これから解放するノード数です。 </param>
        /// <param name="framingNodeIds"> 画面に収めるノードIDです。 </param>
        /// <param name="selectedNodeId"> 演出後に戻す選択ノードID。未選択の場合は-1です。 </param>
        public void PlayIfNeeded(int pendingUnlockCount, IReadOnlyList<int> framingNodeIds, int selectedNodeId)
        {
            if (_isDisposed || pendingUnlockCount <= 1)
            {
                return;
            }

            _viewportView.FocusOnNodeRange(framingNodeIds);
            SetOtherUiVisible(false);

            long overviewHoldMilliseconds =
                (pendingUnlockCount - 1) * SkillTreeController.UNLOCK_STAGGER_INTERVAL_MILLISECONDS
                + UNLOCK_LAST_NODE_ANIMATION_MILLISECONDS
                + UNLOCK_OVERVIEW_DWELL_MILLISECONDS;
            _restoreItem?.Pause();
            _restoreItem = _scheduleRoot.schedule
                .Execute(() => Restore(selectedNodeId))
                .StartingIn(overviewHoldMilliseconds);
        }

        /// <summary>
        ///     再生中のカメラワークを打ち切り、選択ノードへのフォーカスへすぐ戻します。
        /// </summary>
        /// <param name="selectedNodeId"> 戻す選択ノードID。未選択の場合は-1です。 </param>
        /// <returns> カメラワークを打ち切った場合はtrueです。 </returns>
        public bool TrySkip(int selectedNodeId)
        {
            if (_restoreItem == null)
            {
                return false;
            }

            _restoreItem.Pause();
            Restore(selectedNodeId);
            return true;
        }

        /// <summary>
        ///     画面を閉じるときに、予約済みの復帰を止めて隠したUIを戻します。ズームは戻しません。
        /// </summary>
        public void Cancel()
        {
            _restoreItem?.Pause();
            _restoreItem = null;
            SetOtherUiVisible(true);
        }

        /// <summary>
        ///     予約済みの復帰を止めます。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _restoreItem?.Pause();
            _restoreItem = null;
            _isDisposed = true;
        }

        /// <summary> 連続解放の全体表示演出において、最後のノード演出(ポップ・接続線・不透明度)の再生時間の目安(ミリ秒)。 </summary>
        private const long UNLOCK_LAST_NODE_ANIMATION_MILLISECONDS = 350L;

        /// <summary> 連続解放の全体表示演出を、最後のノード演出終了後も見せ続ける時間(ミリ秒)。 </summary>
        private const long UNLOCK_OVERVIEW_DWELL_MILLISECONDS = 500L;

        private readonly VisualElement _scheduleRoot;
        private readonly SkillTreeViewportView _viewportView;
        private readonly IReadOnlyList<VisualElement> _hiddenElements;
        private IVisualElementScheduledItem _restoreItem;
        private bool _isDisposed;

        /// <summary>
        ///     カメラワークを終え、選択ノードへのフォーカス(未選択の場合はズーム解除)へ戻します。
        /// </summary>
        /// <param name="selectedNodeId"> 戻す選択ノードID。未選択の場合は-1です。 </param>
        private void Restore(int selectedNodeId)
        {
            _restoreItem = null;
            SetOtherUiVisible(true);
            if (selectedNodeId != -1)
            {
                _viewportView.FocusOnNode(selectedNodeId);
            }
            else
            {
                _viewportView.ClearFocusZoom();
            }
        }

        /// <summary>
        ///     カメラワーク中に隠すUIを、非表示または元の表示に切り替えます。
        /// </summary>
        /// <param name="isVisible"> 表示する場合はtrueです。 </param>
        private void SetOtherUiVisible(bool isVisible)
        {
            DisplayStyle displayStyle = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            for (int i = 0; i < _hiddenElements.Count; i++)
            {
                if (_hiddenElements[i] != null)
                {
                    _hiddenElements[i].style.display = displayStyle;
                }
            }
        }
    }
}
