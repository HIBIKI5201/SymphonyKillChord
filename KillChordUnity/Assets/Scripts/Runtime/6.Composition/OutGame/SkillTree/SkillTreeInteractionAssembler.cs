using KillChord.Runtime.Adaptor.OutGame.SkillTree;
using KillChord.Runtime.Domain.OutGame.SkillTree.ValueObject;
using KillChord.Runtime.InfraStructure.OutGame.SkillTree;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.SkillTree;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.SkillTree
{
    /// <summary>
    ///     スキルツリー画面のUIイベント購読と、ノード選択・ポインタ・キャンセル・フォーカス・画面ライフサイクルの処理を組み立てるクラス。
    /// </summary>
    internal sealed class SkillTreeInteractionAssembler
    {
        /// <summary> スキル詳細パネル用のフォーカス閉じ込めスコープです。 </summary>
        public ModalNavigationScope SkillDetailNavigationScope { get; } = new();

        /// <summary> 解放確認・リセット確認ダイアログ用のフォーカス閉じ込めスコープです。 </summary>
        public ModalNavigationScope DialogNavigationScope { get; } = new();

        /// <summary> スキル詳細パネルが開いているかどうかです。 </summary>
        public bool IsSkillDetailOpen { get; private set; }

        /// <summary> 解放確認ダイアログが開いているかどうかです。 </summary>
        public bool IsUnlockConfirmOpen { get; private set; }

        private OutGameUIEvent _outGameUIEvent;
        private SkillTreeViewportView _skillTreeViewportView;
        private UnlockConfirmDialogView _unlockConfirmDialogView;
        private SkillTreeController _skillTreeController;
        private SkillDetailScreenView _skillDetailScreenView;
        private SkillTreeResetDialogView _skillTreeResetDialogView;
        private SkillTreeUnlockPerformanceView _unlockPerformanceView;
        private SkillTreeNavigationView _navigationView;
        private SkillTreeFocusPresenter _skillTreeFocusPresenter;
        private SkillNodeBindRepository _skillNodeBindRepo;
        private SkillTreeDialogFlowAssembler _dialogFlowAssembler;
        private VisualElement _skillDetailRoot;
        private VisualElement _unlockConfirmBoxRoot;
        private bool _isSubscribed;

        /// <summary>
        ///     処理に必要な依存を束ねます。
        /// </summary>
        /// <param name="outGameUIEvent"> アウトゲームUIイベントです。 </param>
        /// <param name="skillTreeViewportView"> スキルツリーのビューポートViewです。 </param>
        /// <param name="unlockConfirmDialogView"> 解放確認ダイアログViewです。 </param>
        /// <param name="skillTreeController"> スキルツリーコントローラーです。 </param>
        /// <param name="skillDetailScreenView"> スキル詳細画面Viewです。 </param>
        /// <param name="skillTreeResetDialogView"> スキルツリーリセットダイアログViewです。 </param>
        /// <param name="unlockPerformanceView"> 解放演出Viewです。 </param>
        /// <param name="navigationView"> スキルツリーナビゲーションViewです。 </param>
        /// <param name="skillTreeFocusPresenter"> 初期フォーカス対象を計算するPresenterです。 </param>
        /// <param name="skillNodeBindRepo"> スキルノード接続定義リポジトリです。 </param>
        /// <param name="dialogFlowAssembler"> 解放演出のスキップ判定を委ねるダイアログフロー組み立てクラスです。 </param>
        /// <param name="skillDetailRoot"> スキル詳細パネルのルート要素です。 </param>
        /// <param name="unlockConfirmBoxRoot"> 解放確認ダイアログのルート要素です。 </param>
        public void Bind(
            OutGameUIEvent outGameUIEvent,
            SkillTreeViewportView skillTreeViewportView,
            UnlockConfirmDialogView unlockConfirmDialogView,
            SkillTreeController skillTreeController,
            SkillDetailScreenView skillDetailScreenView,
            SkillTreeResetDialogView skillTreeResetDialogView,
            SkillTreeUnlockPerformanceView unlockPerformanceView,
            SkillTreeNavigationView navigationView,
            SkillTreeFocusPresenter skillTreeFocusPresenter,
            SkillNodeBindRepository skillNodeBindRepo,
            SkillTreeDialogFlowAssembler dialogFlowAssembler,
            VisualElement skillDetailRoot,
            VisualElement unlockConfirmBoxRoot)
        {
            _outGameUIEvent = outGameUIEvent;
            _skillTreeViewportView = skillTreeViewportView;
            _unlockConfirmDialogView = unlockConfirmDialogView;
            _skillTreeController = skillTreeController;
            _skillDetailScreenView = skillDetailScreenView;
            _skillTreeResetDialogView = skillTreeResetDialogView;
            _unlockPerformanceView = unlockPerformanceView;
            _navigationView = navigationView;
            _skillTreeFocusPresenter = skillTreeFocusPresenter;
            _skillNodeBindRepo = skillNodeBindRepo;
            _dialogFlowAssembler = dialogFlowAssembler;
            _skillDetailRoot = skillDetailRoot;
            _unlockConfirmBoxRoot = unlockConfirmBoxRoot;
        }

        /// <summary>
        ///     束ねた依存を解放します。
        /// </summary>
        public void Unbind()
        {
            _outGameUIEvent = null;
            _skillTreeViewportView = null;
            _unlockConfirmDialogView = null;
            _skillTreeController = null;
            _skillDetailScreenView = null;
            _skillTreeResetDialogView = null;
            _unlockPerformanceView = null;
            _navigationView = null;
            _skillTreeFocusPresenter = null;
            _skillNodeBindRepo = null;
            _dialogFlowAssembler = null;
            _skillDetailRoot = null;
            _unlockConfirmBoxRoot = null;
        }

        /// <summary>
        ///     スキル詳細パネルと解放確認ダイアログの開閉状態を初期化します。
        /// </summary>
        public void ResetState()
        {
            IsSkillDetailOpen = false;
            IsUnlockConfirmOpen = false;
        }

        /// <summary>
        ///     解放確認ダイアログの開閉状態を設定します。
        /// </summary>
        /// <param name="isOpen"> 開いている場合はtrue。 </param>
        public void SetUnlockConfirmOpen(bool isOpen)
        {
            IsUnlockConfirmOpen = isOpen;
        }

        /// <summary>
        ///     スキル詳細パネルの開閉状態を設定します。
        /// </summary>
        /// <param name="isOpen"> 開いている場合はtrue。 </param>
        public void SetSkillDetailOpen(bool isOpen)
        {
            IsSkillDetailOpen = isOpen;
        }

        /// <summary>
        ///     イベントを購読します。
        /// </summary>
        /// <param name="isInitialized"> 初期化済みの場合はtrue。 </param>
        /// <param name="onSkillUnlocked"> スキル解放時の処理です。 </param>
        /// <param name="onSkillUnlockConfirmationRequested"> 解放確認ダイアログ表示時の処理です。 </param>
        /// <param name="onSkillUnlockConfirmed"> 解放確定時の処理です。 </param>
        /// <param name="onSkillTreeResetRequested"> リセット確認ダイアログ表示時の処理です。 </param>
        /// <param name="onSkillTreeResetConfirmed"> リセット確定時の処理です。 </param>
        /// <param name="onSkillTreeResetCancelled"> リセットキャンセル時の処理です。 </param>
        /// <param name="onPreviewButtonClicked"> プレビュー再生ボタン押下時の処理です。 </param>
        /// <param name="onPreviewClosed"> プレビュー画面を閉じる時の処理です。 </param>
        /// <param name="onUnlockConfirmDialogCancelled"> 解放確認ダイアログがキャンセルされた時の処理です。 </param>
        public void Subscribe(
            bool isInitialized,
            Action onSkillUnlocked,
            Action onSkillUnlockConfirmationRequested,
            Action onSkillUnlockConfirmed,
            Action onSkillTreeResetRequested,
            Action onSkillTreeResetConfirmed,
            Action onSkillTreeResetCancelled,
            Action onPreviewButtonClicked,
            Action onPreviewClosed,
            Action onUnlockConfirmDialogCancelled)
        {
            if (!isInitialized || _outGameUIEvent == null || _isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnSkillNodeSelected += HandleSkillNodeSelected;
            _outGameUIEvent.OnSkillDetailClosed += HandleSkillDetailClosed;
            _outGameUIEvent.OnSkillUnlocked += onSkillUnlocked;
            _outGameUIEvent.OnSkillUnlockConfirmationRequested += onSkillUnlockConfirmationRequested;
            _outGameUIEvent.OnSkillUnlockConfirmed += onSkillUnlockConfirmed;
            _outGameUIEvent.OnSkillTreeResetRequested += onSkillTreeResetRequested;
            _outGameUIEvent.OnSkillTreeResetConfirmed += onSkillTreeResetConfirmed;
            _outGameUIEvent.OnSkillTreeResetCancelled += onSkillTreeResetCancelled;
            _outGameUIEvent.OnSkillPreviewButtonClicked += onPreviewButtonClicked;
            _outGameUIEvent.OnSkillPreviewCloseButtonClicked += onPreviewClosed;
            _outGameUIEvent.OnShownSkillTreeScreen += HandleSkillTreeScreenShownHandler;
            _outGameUIEvent.OnScreenClosed += HandleScreenClosedHandler;
            _skillTreeViewportView.OnFocusTargetsRequested += HandleFocusTargetsRequestedHandler;
            _unlockConfirmDialogView.OnCancelled += onUnlockConfirmDialogCancelled;
            _isSubscribed = true;
        }

        /// <summary>
        ///     イベント購読を解除します。
        /// </summary>
        /// <param name="isInitialized"> 初期化済みの場合はtrue。 </param>
        /// <param name="onSkillUnlocked"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onSkillUnlockConfirmationRequested"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onSkillUnlockConfirmed"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onSkillTreeResetRequested"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onSkillTreeResetConfirmed"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onSkillTreeResetCancelled"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onPreviewButtonClicked"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onPreviewClosed"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        /// <param name="onUnlockConfirmDialogCancelled"> <see cref="Subscribe"/> に渡したものと同じ処理です。 </param>
        public void Unsubscribe(
            bool isInitialized,
            Action onSkillUnlocked,
            Action onSkillUnlockConfirmationRequested,
            Action onSkillUnlockConfirmed,
            Action onSkillTreeResetRequested,
            Action onSkillTreeResetConfirmed,
            Action onSkillTreeResetCancelled,
            Action onPreviewButtonClicked,
            Action onPreviewClosed,
            Action onUnlockConfirmDialogCancelled)
        {
            if (!isInitialized || _outGameUIEvent == null || !_isSubscribed)
            {
                return;
            }

            _outGameUIEvent.OnSkillNodeSelected -= HandleSkillNodeSelected;
            _outGameUIEvent.OnSkillDetailClosed -= HandleSkillDetailClosed;
            _outGameUIEvent.OnSkillUnlocked -= onSkillUnlocked;
            _outGameUIEvent.OnSkillUnlockConfirmationRequested -= onSkillUnlockConfirmationRequested;
            _outGameUIEvent.OnSkillUnlockConfirmed -= onSkillUnlockConfirmed;
            _outGameUIEvent.OnSkillTreeResetRequested -= onSkillTreeResetRequested;
            _outGameUIEvent.OnSkillTreeResetConfirmed -= onSkillTreeResetConfirmed;
            _outGameUIEvent.OnSkillTreeResetCancelled -= onSkillTreeResetCancelled;
            _outGameUIEvent.OnSkillPreviewButtonClicked -= onPreviewButtonClicked;
            _outGameUIEvent.OnSkillPreviewCloseButtonClicked -= onPreviewClosed;
            _outGameUIEvent.OnShownSkillTreeScreen -= HandleSkillTreeScreenShownHandler;
            _outGameUIEvent.OnScreenClosed -= HandleScreenClosedHandler;
            _skillTreeViewportView.OnFocusTargetsRequested -= HandleFocusTargetsRequestedHandler;
            _unlockConfirmDialogView.OnCancelled -= onUnlockConfirmDialogCancelled;
            _isSubscribed = false;
        }

        /// <summary>
        ///     スキルノードを選択した時の処理です。
        /// </summary>
        /// <param name="nodeName"> 選択されたノード名です。 </param>
        private void HandleSkillNodeSelected(string nodeName)
        {
            SkillNodeId nodeId = _skillNodeBindRepo.FindByName(nodeName).SkillNodeId;

            // マウスクリック等でパネルを閉じずに別ノードへ直接切り替わることがあり、
            // その場合前回のノード用に閉じ込めたフォーカスが残ったままになる
            // (Activate() は既に有効な間は何もしないため)。ノード選択のたびに
            // 一旦解除し、新しいノードの状態に応じて改めて判定し直す。
            SkillDetailNavigationScope.Deactivate();

            _skillTreeController.OnSkillNodeSelected(nodeId.Id);
            IsSkillDetailOpen = true;
            _skillTreeResetDialogView.SetResetButtonVisible(false);
            _skillTreeViewportView.FocusOnNode(nodeId.Id);

            // 解放操作ができるノードの場合のみ、パネル側へフォーカスを移して閉じ込める。
            // 解放済み等でパネル内に操作できる要素が無い場合にまで閉じ込めると、
            // コントローラーではフォーカスの行き場が無くなり操作不能になるため、
            // その場合はノード側にフォーカスを残したままにする。
            if (_skillDetailScreenView.IsUnlockAvailable)
            {
                SkillDetailNavigationScope.Activate(_skillDetailRoot);
            }
        }

        /// <summary>
        ///     スキル詳細画面を閉じる時の処理です。
        /// </summary>
        /// <param name="nodeId"> 対象ノードIDです。 </param>
        public void HandleSkillDetailClosed(int nodeId)
        {
            IsSkillDetailOpen = false;
            _skillTreeController.OnSkillDetailClosed();
            _skillDetailScreenView.Hide();
            _skillTreeResetDialogView.SetResetButtonVisible(true);
            _skillTreeViewportView.ClearFocusZoom();
            SkillDetailNavigationScope.Deactivate();
        }

        /// <summary>
        ///     選択中のノードと、その詳細を表示しているウィンドウ以外がクリックされたときに選択を解除する。
        /// </summary>
        /// <param name="evt"> ポインタ押下イベント。 </param>
        public void HandleRootPointerDown(PointerDownEvent evt)
        {
            if (_dialogFlowAssembler.TrySkipUnlockPerformance())
            {
                evt.StopPropagation();
                return;
            }

            if (evt.target is not VisualElement target) { return; }

            if (IsUnlockConfirmOpen)
            {
                if (!IsSameOrDescendant(_unlockConfirmBoxRoot, target))
                {
                    _unlockConfirmDialogView.Hide();
                    IsUnlockConfirmOpen = false;
                    DialogNavigationScope.Deactivate();
                }

                return;
            }

            if (!IsSkillDetailOpen) { return; }

            if (_skillDetailRoot != null && _skillDetailRoot.Contains(target)) { return; }
            if (SkillTreeNavigationView.IsSkillNodeElement(target)) { return; }

            _outGameUIEvent.OnSkillDetailClosed?.Invoke(0);
        }

        /// <summary>
        ///     解放済みノードなどパネルへフォーカスを移していない状態でのキャンセル操作を処理する。
        ///     <para>
        ///         この場合フォーカスはスキルノード側に残ったままのため、何もしなければ
        ///         キャンセル操作がそのままスキルツリー画面自体のキャンセル(ホームへ戻る)まで
        ///         バブリングしてしまう。画面側の処理より先に処理するため、
        ///         バブリングではなくトリクルダウンで購読する。
        ///     </para>
        /// </summary>
        /// <param name="evt"> ナビゲーションキャンセルイベント。 </param>
        public void HandleRootNavigationCancelHandler(NavigationCancelEvent evt)
        {
            // 解放確認ダイアログを表示中は、そちら自身のキャンセル処理に任せる。
            if (IsUnlockConfirmOpen || !IsSkillDetailOpen)
            {
                return;
            }

            _outGameUIEvent.OnSkillDetailClosed?.Invoke(0);
            evt.StopPropagation();
        }

        /// <summary>
        ///     指定要素が祖先要素自身、またはその子孫かどうかを判定する。
        /// </summary>
        /// <param name="ancestor"> 判定の基準となる要素。 </param>
        /// <param name="target"> 判定対象の要素。 </param>
        /// <returns> targetがancestor自身またはその子孫であればtrue。 </returns>
        private static bool IsSameOrDescendant(VisualElement ancestor, VisualElement target)
        {
            return ancestor != null && (target == ancestor || ancestor.Contains(target));
        }

        /// <summary>
        ///     研究画面が表示された時に初期フォーカス対象を反映する。
        /// </summary>
        private void HandleSkillTreeScreenShownHandler()
        {
            if (_skillTreeViewportView == null)
            {
                Debug.LogWarning($"[{nameof(SkillTreeInteractionAssembler)}] スキルツリーの初期フォーカス表示を要求できませんでした。");
                return;
            }

            _skillTreeViewportView.RequestFocus();
            _navigationView?.LogNodePositionsForDebug();
        }

        /// <summary>
        ///     画面を閉じる時に保留中の初期フォーカス処理を中止する。
        /// </summary>
        private void HandleScreenClosedHandler()
        {
            IsSkillDetailOpen = false;
            IsUnlockConfirmOpen = false;
            _unlockConfirmDialogView?.Hide();
            DialogNavigationScope.Deactivate();
            SkillDetailNavigationScope.Deactivate();
            _unlockPerformanceView?.Cancel();
            _skillTreeViewportView?.CancelFocus();
            _skillTreeViewportView?.ClearFocusZoom();
        }

        /// <summary>
        ///     表示中の候補から初期フォーカス対象を再計算する。
        /// </summary>
        /// <param name="visibleCandidateNodeIds"> 表示中の初期フォーカス候補ノードID。 </param>
        private void HandleFocusTargetsRequestedHandler(
            IReadOnlyList<int> visibleCandidateNodeIds)
        {
            if (_skillTreeFocusPresenter == null
                || !_skillTreeFocusPresenter.Push(visibleCandidateNodeIds))
            {
                Debug.LogWarning($"[{nameof(SkillTreeInteractionAssembler)}] スキルツリーの初期フォーカス対象を取得できませんでした。");
            }
        }
    }
}
