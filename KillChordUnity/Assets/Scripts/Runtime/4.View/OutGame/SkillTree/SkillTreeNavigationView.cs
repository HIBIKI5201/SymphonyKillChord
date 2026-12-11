using KillChord.Runtime.Utility.OutGame;
using KillChord.Runtime.View.OutGame.Navigation;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.SkillTree
{
    /// <summary>
    ///     スキルツリー画面のコントローラー移動先を決めるView。
    ///     スキルノードからは接続されたノードだけを候補にし、ツリーの端からは画面端のボタンへ抜ける。
    /// </summary>
    public sealed class SkillTreeNavigationView : IDisposable
    {
        /// <summary>
        ///     ノード要素と接続関係から移動先の候補を作り、ルート要素で移動操作を受け取ります。
        /// </summary>
        /// <param name="rootElement"> 移動操作を受け取るルート要素です。 </param>
        /// <param name="nodeElements"> ノードID別のスキルノード要素です。 </param>
        /// <param name="connections"> 子ノードIDと親ノードIDの組です。 </param>
        /// <param name="backButton"> 戻るボタンの要素です。 </param>
        /// <param name="settingShortcutButton"> 設定ショートカットボタンの要素です。 </param>
        /// <param name="resetButton"> 「振り直す」ボタンの要素です。 </param>
        /// <param name="viewportView"> 移動後に画面を追従させるビューポートです。 </param>
        public SkillTreeNavigationView(
            VisualElement rootElement,
            IReadOnlyDictionary<int, VisualElement> nodeElements,
            IEnumerable<(int ChildNodeId, int ParentNodeId)> connections,
            VisualElement backButton,
            VisualElement settingShortcutButton,
            VisualElement resetButton,
            SkillTreeViewportView viewportView)
        {
            _rootElement = rootElement ?? throw new ArgumentNullException(nameof(rootElement));
            _nodeElements = nodeElements ?? throw new ArgumentNullException(nameof(nodeElements));
            _backButtonRoot = backButton;
            _settingShortcutButtonRoot = settingShortcutButton;
            _resetButtonRoot = resetButton;
            _viewportView = viewportView;
            _nodeElementList = new List<VisualElement>(nodeElements.Values);
            BuildAdjacency(connections);

            // UI Toolkit標準のフォーカス移動はターゲット要素の既定処理として実行されるため、
            // バブリングで購読すると移動後にしか介入できない。既定処理より先に自前の解決で
            // 置き換えるため、トリクルダウンで購読する。
            _rootElement.RegisterCallback<NavigationMoveEvent>(
                HandleNavigationMoveHandler, TrickleDown.TrickleDown);
        }

        /// <summary>
        ///     指定要素がスキルノード要素、またはその子孫かどうかを判定します。
        /// </summary>
        /// <param name="element"> 判定対象の要素です。 </param>
        /// <returns> スキルノード要素の内側であればtrueです。 </returns>
        public static bool IsSkillNodeElement(VisualElement element)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.ClassListContains(UssClassNameConstants.USS_CLASS_SKILL_NODE)) { return true; }
            }

            return false;
        }

        /// <summary>
        ///     指定ノードを、画面を開いたときの初期フォーカス先にします。
        /// </summary>
        /// <param name="nodeId"> 初期フォーカス先のノードIDです。 </param>
        /// <returns> ノード要素が見つかった場合はtrueです。 </returns>
        public bool MarkInitialFocusNode(int nodeId)
        {
            if (!_nodeElements.TryGetValue(nodeId, out VisualElement nodeElement) || nodeElement == null)
            {
                return false;
            }

            nodeElement.AddToClassList(UINavigationExtensions.INITIAL_FOCUS_CLASS_NAME);
            return true;
        }

        /// <summary>
        ///     診断用に、各スキルノードの画面上の実座標を次のフレームで一覧出力します。
        ///     フェーズコンテナの重なりなど、レイアウト起因の不具合調査に使います。
        /// </summary>
        public void LogNodePositionsForDebug()
        {
            if (_isDisposed)
            {
                return;
            }

            _rootElement.schedule.Execute(() =>
            {
                for (int i = 0; i < _nodeElementList.Count; i++)
                {
                    VisualElement node = _nodeElementList[i];
                    NavigationDebugLog.Log($"[SkillTreeNodePos] {node.name} bound={node.worldBound}");
                }
            });
        }

        /// <summary>
        ///     移動操作の購読を解除します。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _rootElement.UnregisterCallback<NavigationMoveEvent>(
                HandleNavigationMoveHandler, TrickleDown.TrickleDown);
            _isDisposed = true;
        }

        private readonly VisualElement _rootElement;
        private readonly IReadOnlyDictionary<int, VisualElement> _nodeElements;
        private readonly List<VisualElement> _nodeElementList;
        private readonly Dictionary<VisualElement, List<VisualElement>> _adjacency = new();
        private readonly VisualElement _backButtonRoot;
        private readonly VisualElement _settingShortcutButtonRoot;
        private readonly VisualElement _resetButtonRoot;
        private readonly SkillTreeViewportView _viewportView;
        private bool _isDisposed;

        /// <summary>
        ///     スキルノード、設定ショートカットボタン、「振り直す」ボタン、戻るボタン間の移動先を解決します。
        ///     <para>
        ///         スキルノードが起点の場合は、実際に接続されているノードだけを候補にし、
        ///         そのうちどれが押した方向に一致するかを実座標で判定する。
        ///         木構造上つながっていないノードへ移動しないようにするため。
        ///     </para>
        ///     <para>
        ///         ツリーの端と画面端のボタン群の間は、実座標ではなく <see cref="ResolveEdgeChainTarget"/> の対応表で決める。
        ///         左端のボタンはノードのほぼ真上にあり、実座標の判定では進行方向から外れて除外されるため。
        ///     </para>
        /// </summary>
        /// <param name="evt"> ナビゲーション移動イベントです。 </param>
        private void HandleNavigationMoveHandler(NavigationMoveEvent evt)
        {
            if (evt.target is not VisualElement target
                || !IsSpatialNavigationSource(target))
            {
                NavigationDebugLog.Log(
                    $"[SkillTreeNav] skip target={NavigationDebugLog.Describe(evt.target as VisualElement)}");
                return;
            }

            VisualElement next = ResolveNavigationTarget(
                target, evt.direction, out bool shouldEnsureVisible);
            NavigationDebugLog.Log(
                $"[SkillTreeNav] from={NavigationDebugLog.Describe(target)} dir={evt.direction} "
                + $"-> {NavigationDebugLog.Describe(next)}");

            // 移動先が無い場合もイベントを消費する。消費しないとUI Toolkit標準の自動
            // ナビゲーションが働き、画面外の要素へフォーカスが飛んで行方不明になるため。
            // この消費が画面端での「それ以上進まない」挙動も担保している。
            evt.StopPropagation();
            target.panel?.focusController?.IgnoreEvent(evt);

            if (next == null)
            {
                return;
            }

            next.Focus();

            if (shouldEnsureVisible)
            {
                _viewportView?.EnsureVisible(next);
            }
        }

        /// <summary>
        ///     接続関係から、移動先の候補となる隣接ノード要素の一覧を双方向で作ります。
        ///     要素自身をキーにすることで、移動判定時にノードIDへ逆引きしなくて済むようにする。
        /// </summary>
        /// <param name="connections"> 子ノードIDと親ノードIDの組です。 </param>
        private void BuildAdjacency(IEnumerable<(int ChildNodeId, int ParentNodeId)> connections)
        {
            foreach (VisualElement element in _nodeElements.Values)
            {
                _adjacency[element] = new List<VisualElement>();
            }

            if (connections == null)
            {
                return;
            }

            foreach ((int childNodeId, int parentNodeId) in connections)
            {
                if (!_nodeElements.TryGetValue(childNodeId, out VisualElement childElement)
                    || !_nodeElements.TryGetValue(parentNodeId, out VisualElement parentElement))
                {
                    continue;
                }

                _adjacency[childElement].Add(parentElement);
                _adjacency[parentElement].Add(childElement);
            }
        }

        /// <summary>
        ///     起点の種類に応じて移動先を解決します。
        /// </summary>
        /// <param name="source"> 移動元の要素です。 </param>
        /// <param name="direction"> 押された方向です。 </param>
        /// <param name="shouldEnsureVisible"> 移動後に画面を追従させる必要がある場合はtrueです。 </param>
        /// <returns> 移動先の要素。移動しない場合はnullです。 </returns>
        private VisualElement ResolveNavigationTarget(
            VisualElement source,
            NavigationMoveEvent.Direction direction,
            out bool shouldEnsureVisible)
        {
            shouldEnsureVisible = false;

            if (_adjacency.TryGetValue(source, out List<VisualElement> adjacentNodes))
            {
                // 接続ノードへは画面外でも移動できるようにするため、画面内かどうかの
                // 絞り込みは行わない。その代わり移動後にEnsureVisibleで画面を追従させる。
                VisualElement adjacent = SpatialNavigationResolver.FindNearestInDirection(
                    source, adjacentNodes, direction, null);
                if (adjacent != null)
                {
                    shouldEnsureVisible = true;
                    return adjacent;
                }

                return ResolveEdgeChainTarget(direction);
            }

            if (ReferenceEquals(source, _backButtonRoot))
            {
                // 左端の終端。右でのみ設定ボタンへ戻る。
                return direction == NavigationMoveEvent.Direction.Right
                    ? _settingShortcutButtonRoot
                    : null;
            }

            if (ReferenceEquals(source, _settingShortcutButtonRoot))
            {
                return direction == NavigationMoveEvent.Direction.Left
                    ? _backButtonRoot
                    : FindNearestNodeInDirection(source, direction);
            }

            if (ReferenceEquals(source, _resetButtonRoot))
            {
                // 右端の終端。左でのみツリーへ戻る。
                return direction == NavigationMoveEvent.Direction.Left
                    ? FindNearestNodeInDirection(source, direction)
                    : null;
            }

            return null;
        }

        /// <summary>
        ///     ツリーの端から画面端のボタンへ抜ける移動先を返します。
        /// </summary>
        /// <param name="direction"> 押された方向です。 </param>
        /// <returns> 移動先のボタン。対応が無い場合はnullです。 </returns>
        private VisualElement ResolveEdgeChainTarget(NavigationMoveEvent.Direction direction)
        {
            switch (direction)
            {
                case NavigationMoveEvent.Direction.Left:
                    return IsNavigationTargetAvailable(_settingShortcutButtonRoot)
                        ? _settingShortcutButtonRoot
                        : null;
                case NavigationMoveEvent.Direction.Right:
                    // スキル詳細パネル表示中は「振り直す」ボタンが隠れている。
                    return IsNavigationTargetAvailable(_resetButtonRoot) ? _resetButtonRoot : null;
                default:
                    return null;
            }
        }

        /// <summary>
        ///     画面内に見えているノードのうち、指定方向で最も近いものを返します。
        ///     方向が一致するノードが無い場合は、木構造へ戻れなくなることを避けるため
        ///     方向を問わず最も近いノードを返します。
        /// </summary>
        /// <param name="source"> 移動元の要素です。 </param>
        /// <param name="direction"> 押された方向です。 </param>
        /// <returns> 移動先のノード。候補が無い場合はnullです。 </returns>
        private VisualElement FindNearestNodeInDirection(
            VisualElement source, NavigationMoveEvent.Direction direction)
        {
            Rect? viewportFilter = _viewportView?.ViewportWorldBound;
            VisualElement next = SpatialNavigationResolver.FindNearestInDirection(
                source, _nodeElementList, direction, viewportFilter);
            return next ?? FindNearestVisibleNode(source);
        }

        /// <summary>
        ///     画面内に見えているノードのうち、方向を問わず最も近いものを返します。
        /// </summary>
        /// <param name="source"> 移動元の要素です。 </param>
        /// <returns> 移動先のノード。候補が無い場合はnullです。 </returns>
        private VisualElement FindNearestVisibleNode(VisualElement source)
        {
            Rect? viewportBound = _viewportView?.ViewportWorldBound;
            Vector2 sourceCenter = source.worldBound.center;
            VisualElement nearest = null;
            float nearestSqrDistance = float.MaxValue;

            for (int i = 0; i < _nodeElementList.Count; i++)
            {
                VisualElement node = _nodeElementList[i];
                if (!IsNavigationTargetAvailable(node))
                {
                    continue;
                }

                if (viewportBound.HasValue && !viewportBound.Value.Overlaps(node.worldBound))
                {
                    continue;
                }

                float sqrDistance = (node.worldBound.center - sourceCenter).sqrMagnitude;
                if (sqrDistance < nearestSqrDistance)
                {
                    nearestSqrDistance = sqrDistance;
                    nearest = node;
                }
            }

            return nearest;
        }

        /// <summary>
        ///     要素が今フォーカス移動先として使えるかどうかを判定します。
        /// </summary>
        /// <param name="element"> 判定対象の要素です。 </param>
        /// <returns> 移動先として使える場合はtrueです。 </returns>
        private static bool IsNavigationTargetAvailable(VisualElement element)
        {
            return element != null
                && element.focusable
                && element.enabledInHierarchy
                && element.resolvedStyle.display != DisplayStyle.None
                && element.resolvedStyle.visibility == Visibility.Visible;
        }

        /// <summary>
        ///     指定要素が、実座標による移動解決の起点として扱う対象かどうかを判定します。
        /// </summary>
        /// <param name="element"> 判定対象の要素です。 </param>
        /// <returns> 起点として扱う場合はtrueです。 </returns>
        private bool IsSpatialNavigationSource(VisualElement element)
        {
            return element.ClassListContains(UssClassNameConstants.USS_CLASS_SKILL_NODE)
                || ReferenceEquals(element, _settingShortcutButtonRoot)
                || ReferenceEquals(element, _resetButtonRoot)
                || ReferenceEquals(element, _backButtonRoot);
        }
    }
}
