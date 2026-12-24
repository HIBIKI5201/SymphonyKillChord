using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.StageSelect;
using SymphonyFramework.PartituraModule;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.StageSelect
{
    /// <summary>
    ///     ステージ選択画面の操作イベントと強制出撃フローを扱うクラス。
    /// </summary>
    internal sealed class StageSelectFlowAssembler
    {
        private readonly StageTree _stageTree;
        private readonly IStageLockPolicy _stageLockPolicy;
        private readonly OutGameUIEvent _outGameUIEvent;
        private readonly StageDetailScreenView _detailScreenView;
        private readonly StageSelectNodeDisplayAssembler _nodeDisplayAssembler;
        private readonly StageMapView _stageMapView;
        private readonly StageSelectController _stageSelectController;
        private readonly VisualElement _detailScreenRoot;
        private readonly Button _settingShortcutButton;
        private readonly Func<bool> _isInitializedProvider;
        private readonly Func<bool> _isSubscribedProvider;
        private readonly Func<bool> _isLoadingProvider;
        private readonly Func<CancellationToken> _cancellationTokenProvider;
        private readonly UnityEngine.Object _loggingContext;
        private readonly string _currentSceneName;

        private StageSelectFlowCoordinator _flowCoordinator;
        private StageNodeUnlockFlow _unlockFlow;

        private bool _isForcedSortieMode;
        private StageId _forcedStageId;
        private bool _hasForcedSortiePreparationFailed;
        private StageId _failedForcedSortieStageId;

        /// <summary>
        ///     操作対象の画面要素や判定に必要な依存を受け取って初期化します。
        /// </summary>
        /// <param name="stageTree"> ステージツリー。 </param>
        /// <param name="stageLockPolicy"> ステージのロック状態を判定するポリシー。 </param>
        /// <param name="outGameUIEvent"> アウトゲームUIイベント。 </param>
        /// <param name="detailScreenView"> ステージ詳細画面のビュー。 </param>
        /// <param name="nodeDisplayAssembler"> ノード・星表示の組み立て役。 </param>
        /// <param name="stageMapView"> 作戦マップのビュー。 </param>
        /// <param name="stageSelectController"> ステージ選択のコントローラー。 </param>
        /// <param name="detailScreenRoot"> 詳細画面のルート要素。 </param>
        /// <param name="settingShortcutButton"> 設定画面ショートカットボタン。未配置の場合はnull。 </param>
        /// <param name="isInitializedProvider"> 初期化済みかどうかを取得する処理。 </param>
        /// <param name="isSubscribedProvider"> UIイベントを購読済みかどうかを取得する処理。 </param>
        /// <param name="isLoadingProvider"> OutGameを開いたロードが進行中かどうかを取得する処理。 </param>
        /// <param name="cancellationTokenProvider"> 実行中処理のキャンセルトークンを取得する処理。 </param>
        /// <param name="loggingContext"> ログ出力時に渡すコンテキストオブジェクト。 </param>
        /// <param name="currentSceneName"> ステージ選択画面が属するシーン名。 </param>
        public StageSelectFlowAssembler(
            StageTree stageTree,
            IStageLockPolicy stageLockPolicy,
            OutGameUIEvent outGameUIEvent,
            StageDetailScreenView detailScreenView,
            StageSelectNodeDisplayAssembler nodeDisplayAssembler,
            StageMapView stageMapView,
            StageSelectController stageSelectController,
            VisualElement detailScreenRoot,
            Button settingShortcutButton,
            Func<bool> isInitializedProvider,
            Func<bool> isSubscribedProvider,
            Func<bool> isLoadingProvider,
            Func<CancellationToken> cancellationTokenProvider,
            UnityEngine.Object loggingContext,
            string currentSceneName)
        {
            _stageTree = stageTree;
            _stageLockPolicy = stageLockPolicy;
            _outGameUIEvent = outGameUIEvent;
            _detailScreenView = detailScreenView;
            _nodeDisplayAssembler = nodeDisplayAssembler;
            _stageMapView = stageMapView;
            _stageSelectController = stageSelectController;
            _detailScreenRoot = detailScreenRoot;
            _settingShortcutButton = settingShortcutButton;
            _isInitializedProvider = isInitializedProvider;
            _isSubscribedProvider = isSubscribedProvider;
            _isLoadingProvider = isLoadingProvider;
            _cancellationTokenProvider = cancellationTokenProvider;
            _loggingContext = loggingContext;
            _currentSceneName = currentSceneName;
        }

        /// <summary>
        ///     出撃判定や解放演出に使うサービスを後から差し込みます。
        /// </summary>
        /// <param name="flowCoordinator"> 出撃・画面遷移を扱うコーディネーター。 </param>
        /// <param name="unlockFlow"> ノード解放演出の流れ。 </param>
        public void AttachFlowServices(StageSelectFlowCoordinator flowCoordinator, StageNodeUnlockFlow unlockFlow)
        {
            _flowCoordinator = flowCoordinator;
            _unlockFlow = unlockFlow;
        }

        /// <summary>
        ///     対象ステージを検証し、作戦画面を強制出撃状態で開きます。
        /// </summary>
        /// <param name="stageId"> 強制選択するバトルステージです。 </param>
        /// <returns> 要求を受け付けた場合はtrueです。 </returns>
        public bool TryForceBattleSortie(StageId stageId)
        {
            if (_flowCoordinator == null || _flowCoordinator.IsSortieBlocked() || !_isSubscribedProvider()
                || !Partitura.TryGet(out StageSelectScreenView screenView))
            {
                return false;
            }

            if (_stageLockPolicy != null && _stageLockPolicy.IsStageLocked(stageId))
            {
                return false;
            }

            // Demoから毎フレーム要求されても表示アニメーションを再開しない。
            if (_isForcedSortieMode)
            {
                return _forcedStageId.Equals(stageId);
            }

            // 同じ定義不備で準備とログを繰り返さず、新たな解放ステージは再評価する。
            if (_hasForcedSortiePreparationFailed && _failedForcedSortieStageId.Equals(stageId))
            {
                return false;
            }

            if (!_stageTree.TryGetNode(stageId, out StageNode node)
                || node.Definition is not BattleStageDefinition battleStage)
            {
                _hasForcedSortiePreparationFailed = true;
                _failedForcedSortieStageId = stageId;
                Debug.LogError(
                    $"[{nameof(StageSelectFlowAssembler)}] 強制出撃対象のバトルステージ定義がありません。 StageId: {stageId.Value}",
                    _loggingContext);
                return false;
            }

            if (!_flowCoordinator.TryPrepareBattleSortie(battleStage))
            {
                _hasForcedSortiePreparationFailed = true;
                _failedForcedSortieStageId = stageId;
                Debug.LogError(
                    $"[{nameof(StageSelectFlowAssembler)}] 強制出撃のミッションまたはシーン設定が不正です。 " +
                    $"StageId: {stageId.Value}, MissionId: {battleStage.MissionId.Value}, " +
                    $"BattleSceneName: {battleStage.BattleSceneName}, ReturnSceneName: {_currentSceneName}",
                    _loggingContext);
                return false;
            }

            _forcedStageId = stageId;
            _isForcedSortieMode = true;
            screenView.SetForcedSortieMode(true);
            _detailScreenView.SetForcedSortieMode(true);
            _detailScreenView.HideImmediately();
            _settingShortcutButton?.SetEnabled(false);
            _stageMapView?.SetInteractable(false);
            _outGameUIEvent.OnShownStageSelectionScreen?.Invoke();
            return true;
        }

        /// <summary>
        ///     ステージノードが選択されたときのイベントハンドラ。
        ///     クリックと決定操作(コントローラーのAボタン)の両方から通知される。
        ///     クリック時と同じく、選択したノードへフォーカスフレームを固定する。
        /// </summary>
        /// <param name="stageIdValue"> 選択されたステージIDの値です。 </param>
        public void HandleStageNodeSelected(int stageIdValue)
        {
            StageId stageId = new StageId(stageIdValue);
            if (_isForcedSortieMode && !stageId.Equals(_forcedStageId)) { return; }

            _stageMapView?.SelectNode(stageIdValue);

            _stageSelectController.OnStageNodeSelected(stageIdValue);
            _nodeDisplayAssembler.ShowStarRowForSelectedNode(stageId);
        }

        /// <summary>
        ///     ステージ詳細画面を閉じるイベントハンドラ。
        /// </summary>
        public void HandleStageDetailClosed()
        {
            if (_isForcedSortieMode) { return; }

            _stageMapView?.ClearSelection(false);
            _detailScreenView.Hide();
            _nodeDisplayAssembler.HideAllStarRows();
        }

        /// <summary>
        ///     設定画面ショートカットボタンが作動したときの処理。
        /// </summary>
        public void HandleSettingShortcutButtonActivationHandler()
        {
            if (_isForcedSortieMode) { return; }

            _outGameUIEvent.OnShownSettingScreen?.Invoke();
        }

        /// <summary>
        ///     詳細の外側クリックで選択を解除し、別ノードへの選択変更を許可する。
        ///     強制出撃中は外側への入力を遮断する。
        /// </summary>
        /// <param name="evt"> ポインタ押下イベント。 </param>
        public void HandleRootPointerDown(PointerDownEvent evt)
        {
            if (_stageMapView == null || !_stageMapView.IsSelectionLocked) { return; }

            if (evt.target is not VisualElement target) { return; }

            if (_detailScreenRoot != null && _detailScreenRoot.Contains(target)) { return; }

            if (_isForcedSortieMode)
            {
                evt.StopPropagation();
                return;
            }

            if (_stageMapView.IsInsideNode(target)) { return; }

            _outGameUIEvent.OnStageDetailClosed?.Invoke();
        }

        /// <summary>
        ///     ステージ選択画面が閉じられたときのイベントハンドラ。
        /// </summary>
        public void HandleScreenClosed()
        {
            if (_isForcedSortieMode) { return; }

            _stageMapView?.ClearSelection(true);
            _detailScreenView.Hide();
            _nodeDisplayAssembler.HideAllStarRows();
        }

        /// <summary>
        ///     ステージクリアを受け取り、後続ノードの解放と接続線アニメーションの完了を待機するイベントハンドラ。
        /// </summary>
        /// <param name="stageIdValue"> クリアされたステージIDの値です。 </param>
        public async void HandleStageCleared(int stageIdValue)
        {
            try
            {
                if (_unlockFlow == null) { return; }

                await _unlockFlow.CompleteAndAnimateAsync(new StageId(stageIdValue));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, _loggingContext);
            }
        }

        /// <summary>
        ///     出撃ボタンが押されたときの処理。
        ///     選択中のステージを確かめてから、出撃の流れへ渡します。
        /// </summary>
        public async void HandleSortieRequested()
        {
            try
            {
                if (_flowCoordinator == null || _flowCoordinator.IsSortieBlocked()) { return; }

                try
                {
                    if (!_stageSelectController.TryGetSortieInfo(out StageDefinition stageDefinition))
                    {
                        return;
                    }

                    // 表示切替中に残っている以前の選択からは出撃させない。
                    if (_isForcedSortieMode && !stageDefinition.StageId.Equals(_forcedStageId))
                    {
                        return;
                    }

                    await _flowCoordinator.RequestSortieAsync(
                        stageDefinition,
                        _detailScreenView,
                        _detailScreenView.HideImmediately,
                        _cancellationTokenProvider());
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
        ///     作戦画面が表示された時の処理。
        ///     セーブデータ等から新たにクリアされたステージを検出し、後続ノードの解放アニメーションを再生します。
        /// </summary>
        public async void HandleStageSelectScreenCompleted()
        {
            try
            {
                VisualElement initialFocusBefore = _stageMapView?.InitialFocusElement;
                Partitura.TryGet(out StageSelectScreenView screenView);
                VisualElement focusedBefore = screenView?.FocusedElement;

                // 改造画面での編成変更が反映されるよう、表示のたびに装備スキルアイコンを最新化する。
                _nodeDisplayAssembler.UpdateEquippedSkillDisplay();
                if (_isForcedSortieMode)
                {
                    // 作戦画面のフェードとフォーカス復元が済んでから詳細を開く。
                    HandleStageNodeSelected(_forcedStageId.Value);
                }

                if (_unlockFlow != null)
                {
                    await _unlockFlow.ApplyNewlyClearedStagesAsync(_cancellationTokenProvider());
                }

                // 解放演出中に移動・決定したフォーカスや、他画面からの復元は上書きしない。
                VisualElement initialFocusAfter = _stageMapView?.InitialFocusElement;
                bool isSelectionLocked = _stageMapView?.IsSelectionLocked ?? false;
                if (_isInitializedProvider() && !_isForcedSortieMode && !isSelectionLocked
                    && screenView != null && initialFocusAfter != initialFocusBefore
                    && (focusedBefore == null || focusedBefore == initialFocusBefore)
                    && (screenView.FocusedElement == focusedBefore
                        || screenView.FocusedElement == initialFocusBefore))
                {
                    screenView.RestoreFocus();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, _loggingContext);
            }
        }

        /// <summary>
        ///     画面の初期化前や、進行中のシーン遷移・ロードのために出撃できないかを返します。
        /// </summary>
        /// <returns> 出撃できない場合はtrueです。 </returns>
        public bool IsExternallyBlocked()
        {
            if (!_isInitializedProvider()) { return true; }
            if (Partitura.TryGet(out SceneTransitionController transition)
                && (transition.HasScenarioBattleSortie || transition.PersistentLifetimeToken.IsCancellationRequested))
            {
                return true;
            }
            return _isLoadingProvider();
        }
    }
}
