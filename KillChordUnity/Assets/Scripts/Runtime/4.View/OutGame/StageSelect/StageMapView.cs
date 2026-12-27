using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.SkillTree;
using KillChord.Runtime.View.Persistent.Localization;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.StageSelect
{
    /// <summary>
    ///     作戦画面のマップ（ノード・接続線・星・フォーカス枠）を生成し、スクロール・ズーム・背景のパンを扱う View。
    ///     <para>
    ///         ノードの配置（列・行）と表示内容は呼び出し元から受け取り、ピクセル座標への変換と要素の生成はここで行う。
    ///         ノードの状態の切り替えは StageNodeView、選択の処理は Composition / Adaptor が受け持つ。
    ///     </para>
    /// </summary>
    public sealed class StageMapView : IDisposable
    {
        /// <summary>
        ///     作戦画面のルート要素を受け取って初期化する。要素の生成は <see cref="TryBuild"/> で行う。
        /// </summary>
        /// <param name="root"> 作戦マップの ScrollView を含むルート要素。 </param>
        /// <param name="unachievedStarSprite"> 星の初期表示に使う未達成の星スプライト。 </param>
        /// <exception cref="ArgumentNullException"> <paramref name="root"/> がnullの場合。 </exception>
        public StageMapView(VisualElement root, Sprite unachievedStarSprite)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));
            _unachievedStarSprite = unachievedStarSprite;
        }

        /// <summary> ステージIDの値ごとのノード要素。 </summary>
        public IReadOnlyDictionary<int, VisualElement> NodeElements => _nodeElementMap;

        /// <summary> 選択したノードにフォーカス枠を固定している場合はtrue。 </summary>
        public bool IsSelectionLocked => _isFocusFrameLocked;

        /// <summary> 初期フォーカスに指定しているノード要素。無い場合はnull。 </summary>
        public VisualElement InitialFocusElement => _initialFocusElement;

        /// <summary>
        ///     ノードと接続線の要素を生成し、スクロール・ズーム・背景のパンを設定する。
        /// </summary>
        /// <param name="nodes"> 配置するノード。 </param>
        /// <param name="connections"> 引く接続線。両端のノードは <paramref name="nodes"/> に含まれていること。 </param>
        /// <returns> 生成できた場合はtrue。 </returns>
        public bool TryBuild(
            IReadOnlyList<StageMapNodeDisplay> nodes,
            IReadOnlyList<StageMapConnectionDisplay> connections)
        {
            if (nodes == null)
            {
                throw new ArgumentNullException(nameof(nodes));
            }

            if (connections == null)
            {
                throw new ArgumentNullException(nameof(connections));
            }

            ScrollView mapScrollView = _root.Q<ScrollView>(STAGE_MAP_SCROLL_VIEW_NAME);
            VisualElement mapContent = _root.Q<VisualElement>(STAGE_MAP_CONTENT_NAME);
            if (mapScrollView == null || mapContent == null)
            {
                Debug.LogError(
                    $"[{nameof(StageMapView)}] 作戦マップのScrollViewまたは内容要素が見つかりませんでした。");
                return false;
            }

            // 作り直しに備えて、前回の購読と要素を外す。
            UnregisterCallbacks();
            mapContent.Clear();
            VisualElement mapCanvas = new()
            {
                name = STAGE_MAP_CANVAS_NAME,
                pickingMode = PickingMode.Position,
            };
            mapCanvas.AddToClassList(STAGE_MAP_CANVAS_USS_CLASS);
            mapContent.Add(mapCanvas);
            Dictionary<int, Vector2> nodeCenters = BuildNodeCenterMap(
                mapCanvas,
                nodes,
                out float canvasWidth,
                out float canvasHeight);
            mapContent.style.position = Position.Relative;
            mapContent.style.width = canvasWidth + MAP_LEFT_DRAG_BUFFER;
            mapContent.style.flexShrink = 0.0f;
            mapCanvas.style.left = MAP_LEFT_DRAG_BUFFER;
            _incomingConnectionMap = BuildConnectionElements(mapCanvas, nodeCenters, connections);
            _nodeElementMap = BuildNodeElements(mapCanvas, nodeCenters, nodes);
            _nodeCenterMap = nodeCenters;

            _scrollView = mapScrollView;
            _mapContent = mapContent;
            _mapCanvas = mapCanvas;
            _canvasHeight = canvasHeight;
            _canvasWidth = canvasWidth;
            UpdateContentWidth(GetViewportWidth());
            _scrollView.contentViewport.RegisterCallback<GeometryChangedEvent>(HandleViewportGeometryChanged);
            _scrollView.RegisterCallback<FocusInEvent>(HandleNodeFocusIn);
            _dragManipulator = new ScrollViewDragManipulator(_scrollView, ScrollDragAxis.Horizontal);
            _dragManipulator.OnDragStarted += HandleDragStarted;
            UpdateVerticalAlignment(_scrollView.contentViewport.resolvedStyle.height);
            _scrollView.schedule.Execute(UpdateVerticalAlignmentAfterLayout);
            _scrollView.schedule.Execute(() =>
            {
                if (_scrollView == null) { return; }
                _scrollView.scrollOffset = new Vector2(MAP_LEFT_DRAG_BUFFER, _scrollView.scrollOffset.y);
            });

            // ルートは OutGame.uxml 側の共通ツリー全体で、"BackgroundImage" は Home/SkillBuild など他画面にも同名である。
            // ルートから探すと文書順で最初の別画面の要素を取ってしまうため、作戦画面自身の ScrollView の親
            // （StageSelect.uxml の実体ルート）を起点に探し、必ず自画面の要素を取得する。
            _backgroundImageElement = mapScrollView.parent?.Q<VisualElement>(BACKGROUND_IMAGE_NAME);
            _backgroundParallaxItem?.Pause();
            _backgroundParallaxItem = _scrollView.schedule
                .Execute(UpdateBackgroundParallax)
                .Every(SCROLL_ANIMATION_INTERVAL_MS);
            return true;
        }

        /// <summary>
        ///     指定ステージへ入ってくる接続線の表示一覧を取得する。
        /// </summary>
        /// <param name="stageId"> 接続先のステージIDの値。 </param>
        /// <returns> 接続線の表示一覧。無い場合はnull。 </returns>
        public IReadOnlyList<IStageConnectionViewModel> GetIncomingConnections(int stageId)
        {
            if (_incomingConnectionMap != null
                && _incomingConnectionMap.TryGetValue(stageId, out List<IStageConnectionViewModel> connections))
            {
                return connections;
            }

            return null;
        }

        /// <summary>
        ///     ノードを選択した表示にする。フォーカス枠を固定し、そのノードを中心にマップを拡大する。
        /// </summary>
        /// <param name="stageId"> 選択したステージIDの値。 </param>
        public void SelectNode(int stageId)
        {
            if (_nodeElementMap != null && _nodeElementMap.TryGetValue(stageId, out VisualElement nodeElement))
            {
                AttachFocusFrameTo(nodeElement);
                _isFocusFrameLocked = true;
            }

            if (_nodeCenterMap != null && _nodeCenterMap.TryGetValue(stageId, out Vector2 nodeCenter))
            {
                ZoomToNode(nodeCenter);
            }
        }

        /// <summary>
        ///     選択を解除し、拡大を戻す。
        /// </summary>
        /// <param name="isFocusFrameHidden"> フォーカス枠も外す場合はtrue。 </param>
        public void ClearSelection(bool isFocusFrameHidden)
        {
            _isFocusFrameLocked = false;
            if (isFocusFrameHidden)
            {
                DetachFocusFrame();
            }

            ResetZoom();
        }

        /// <summary>
        ///     指定ノードのサブミッション達成の星を表示し、ほかのノードの星は隠す。
        /// </summary>
        /// <param name="stageId"> 表示するステージIDの値。 </param>
        /// <param name="isCleared"> サブミッションごとの達成状態。nullまたは空の場合は表示しない。 </param>
        /// <param name="achievedStarSprite"> 達成済みの星スプライト。 </param>
        /// <param name="unachievedStarSprite"> 未達成の星スプライト。 </param>
        public void ShowStarRow(
            int stageId,
            bool[] isCleared,
            Sprite achievedStarSprite,
            Sprite unachievedStarSprite)
        {
            HideAllStarRows();

            if (_starRowMap == null || !_starRowMap.TryGetValue(stageId, out VisualElement starRow))
            {
                return;
            }

            if (isCleared == null || isCleared.Length == 0) { return; }

            for (int i = 0; i < starRow.childCount; i++)
            {
                if (starRow[i] is not Image star) { continue; }

                if (i >= isCleared.Length)
                {
                    star.style.display = DisplayStyle.None;
                    continue;
                }

                star.sprite = isCleared[i] ? achievedStarSprite : unachievedStarSprite;
                star.style.display = DisplayStyle.Flex;
            }

            starRow.style.display = DisplayStyle.Flex;
        }

        /// <summary>
        ///     全ノードのサブミッション達成の星を隠す。
        /// </summary>
        public void HideAllStarRows()
        {
            if (_starRowMap == null) { return; }

            foreach (VisualElement starRow in _starRowMap.Values)
            {
                starRow.style.display = DisplayStyle.None;
            }
        }

        /// <summary>
        ///     解放済みノードのうち最も右の列（同じ列では先に渡したもの）を初期フォーカスにする。
        ///     無効・非表示のノードは候補にしない。
        /// </summary>
        /// <param name="unlockedStageIds"> 解放済みのステージIDの値。ノード順に渡す。 </param>
        public void UpdateInitialFocus(IEnumerable<int> unlockedStageIds)
        {
            // 解放演出の待機中に破棄された場合は、解放済みUIへ触らない。
            if (_nodeElementMap == null || _nodeCenterMap == null || unlockedStageIds == null)
            {
                return;
            }

            VisualElement latestNodeElement = null;
            float latestColumnX = float.NegativeInfinity;
            foreach (int stageId in unlockedStageIds)
            {
                if (!_nodeElementMap.TryGetValue(stageId, out VisualElement element)
                    || !element.enabledSelf
                    || element.style.display.value == DisplayStyle.None
                    || element.style.visibility.value == Visibility.Hidden
                    || !_nodeCenterMap.TryGetValue(stageId, out Vector2 center)
                    || center.x <= latestColumnX)
                {
                    continue;
                }

                latestNodeElement = element;
                latestColumnX = center.x;
            }

            _initialFocusElement?.RemoveFromClassList(UINavigationExtensions.INITIAL_FOCUS_CLASS_NAME);
            _initialFocusElement = latestNodeElement;
            _initialFocusElement?.AddToClassList(UINavigationExtensions.INITIAL_FOCUS_CLASS_NAME);
        }

        /// <summary>
        ///     指定要素がノード、またはノードの子孫か判定する。
        /// </summary>
        /// <param name="element"> 判定する要素。 </param>
        /// <returns> ノードかその子孫の場合はtrue。 </returns>
        public bool IsInsideNode(VisualElement element)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.ClassListContains(NODE_USS_CLASS)) { return true; }
            }

            return false;
        }

        /// <summary>
        ///     マップの操作（スクロール・ノード選択）の有効・無効を切り替える。
        /// </summary>
        /// <param name="isEnabled"> 有効にする場合はtrue。 </param>
        public void SetInteractable(bool isEnabled)
        {
            _scrollView?.SetEnabled(isEnabled);
        }

        /// <summary>
        ///     購読とスケジュールを解除し、保持している要素を手放す。
        /// </summary>
        public void Dispose()
        {
            _backgroundParallaxItem?.Pause();
            _backgroundParallaxItem = null;
            _backgroundImageElement = null;
            _scrollAnimationItem?.Pause();
            _scrollAnimationItem = null;
            UnregisterCallbacks();
            DetachFocusFrame();
            _focusFrame = null;
            _isFocusFrameLocked = false;
            _scrollView = null;
            _mapContent = null;
            _mapCanvas = null;
            _canvasHeight = 0.0f;
            _canvasWidth = 0.0f;
            _nodeElementMap = null;
            _nodeCenterMap = null;
            _incomingConnectionMap = null;
            _starRowMap = null;
            _initialFocusElement = null;
        }

        /// <summary> ノード要素のUSSクラス名。 </summary>
        private const string NODE_USS_CLASS = "stage-node";
        /// <summary> 接続線要素のUSSクラス名。 </summary>
        private const string CONNECTION_USS_CLASS = "stage-connection";
        /// <summary> 接続線塗りつぶし要素のUSSクラス名。 </summary>
        private const string CONNECTION_FILL_USS_CLASS = "stage-connection__fill";
        /// <summary> 接続線塗りつぶし要素名。StageNodeConnectionView が名前で探す。 </summary>
        private const string CONNECTION_FILL_NAME = "ConnectionFill";
        /// <summary> 通常ステージノードのUSSクラス名。 </summary>
        private const string STAGE_NODE_USS_CLASS = "stage-node--stage";
        /// <summary> バトルステージノードのUSSクラス名。 </summary>
        private const string BATTLE_NODE_USS_CLASS = "stage-node--boss";
        /// <summary> ステージノードラベルのUSSクラス名。 </summary>
        private const string NODE_LABEL_USS_CLASS = "stage-node__label";
        /// <summary> 範囲制限ロックバッジ要素のUSSクラス名。 </summary>
        private const string NODE_LOCK_BADGE_USS_CLASS = "stage-node__lock-badge";
        /// <summary> ステージノード種別アイコンのUSSクラス名。 </summary>
        private const string NODE_ICON_USS_CLASS = "stage-node__icon";
        /// <summary> バトルステージノード種別アイコンのUSSクラス名。 </summary>
        private const string NODE_ICON_BATTLE_USS_CLASS = "stage-node__icon--battle";
        /// <summary> シナリオステージノード種別アイコンのUSSクラス名。 </summary>
        private const string NODE_ICON_SCENARIO_USS_CLASS = "stage-node__icon--scenario";
        /// <summary> ノード下部の星表示行のUSSクラス名。 </summary>
        private const string NODE_STAR_ROW_USS_CLASS = "stage-node__star-row";
        /// <summary> 星アイコン要素のUSSクラス名。 </summary>
        private const string NODE_STAR_USS_CLASS = "stage-node__star";
        /// <summary> ノードあたりの星表示上限数。サブミッションの表示上限(3件)と合わせる。 </summary>
        private const int NODE_STAR_MAX_COUNT = 3;
        /// <summary> クリックしたノードに残すフレームのUSSクラス名。 </summary>
        private const string FOCUS_FRAME_USS_CLASS = "stage-node-focus-frame";
        /// <summary> 牙フレームを表示しているノードのUSSクラス名。 </summary>
        private const string FOCUS_FRAME_NODE_USS_CLASS = "stage-node--focus-frame";
        /// <summary> 日本語のステージ名で、題名が始まる文字。 </summary>
        private const char JAPANESE_TITLE_OPENING = '「';
        /// <summary> 英語のステージ名で、題名が始まる文字。 </summary>
        private const char ENGLISH_TITLE_OPENING = '"';
        /// <summary> フレーム要素名。 </summary>
        private const string FOCUS_FRAME_NAME = "StageNodeFocusFrame";
        /// <summary> 作戦マップScrollView要素名。 </summary>
        private const string STAGE_MAP_SCROLL_VIEW_NAME = "StageNodeRoot";
        /// <summary> 作戦マップ内容要素名。 </summary>
        private const string STAGE_MAP_CONTENT_NAME = "MainRow";
        /// <summary> 自動生成する作戦マップ描画領域名。 </summary>
        private const string STAGE_MAP_CANVAS_NAME = "StageMapCanvas";
        /// <summary> 作戦マップ描画領域のUSSクラス。 </summary>
        private const string STAGE_MAP_CANVAS_USS_CLASS = "stage-map-canvas";
        /// <summary> 作戦マップ描画領域のズーム中USSクラス。 </summary>
        private const string STAGE_MAP_CANVAS_ZOOMED_USS_CLASS = "stage-map-canvas--zoomed";
        /// <summary> ズーム演出の所要時間(秒)。USS側のtransition-durationと一致させる。 </summary>
        private const float ZOOM_TRANSITION_DURATION_SECONDS = 0.35f;
        /// <summary> スクロール位置補間の実行間隔(ミリ秒)。 </summary>
        private const long SCROLL_ANIMATION_INTERVAL_MS = 16L;
        /// <summary> 1秒あたりのミリ秒。 </summary>
        private const float MILLISECONDS_PER_SECOND = 1000.0f;
        /// <summary> スクロールの減速カーブ（ease-out cubic）の次数。 </summary>
        private const float SCROLL_EASE_POWER = 3.0f;
        /// <summary> 作戦マップ背景画像要素名。 </summary>
        private const string BACKGROUND_IMAGE_NAME = "BackgroundImage";
        /// <summary>
        ///     背景画像の拡大率。StageSelect.uxmlの BackgroundImage 要素に設定した scale と一致させること。
        ///     resolvedStyle.scaleの実行時読み取りは反映タイミングが不安定なため、固定値として持つ。
        /// </summary>
        private const float BACKGROUND_ZOOM_SCALE = 1.2f;
        /// <summary> ノードの一辺の長さ。 </summary>
        private const float NODE_SIZE = 125.0f;
        /// <summary> 列間の中心距離。 </summary>
        private const float HORIZONTAL_SPACING = 275.0f;
        /// <summary> 行間の中心距離。 </summary>
        private const float VERTICAL_SPACING = 200.0f;
        /// <summary> マップ内容の周囲余白。 </summary>
        private const float MAP_PADDING = 50.0f;
        /// <summary> 接続線の太さ。 </summary>
        private const float CONNECTION_THICKNESS = 17.5f;
        /// <summary> 開いた直後の見た目を変えずに左方向へドラッグできる余白幅。 </summary>
        private const float MAP_LEFT_DRAG_BUFFER = 500.0f;
        /// <summary> クリック時ズームでノード中心を合わせる、画面全体に対する横位置の割合(0〜1)。 </summary>
        private const float FOCUS_TARGET_SCREEN_RATIO = 0.25f;
        /// <summary> 縦中央位置からのノード配置オフセット(px)。負の値で上方向へ移動する。 </summary>
        private const float NODE_VERTICAL_OFFSET = 100.0f;

        private readonly VisualElement _root;
        private readonly Sprite _unachievedStarSprite;
        private ScrollView _scrollView;
        private VisualElement _mapContent;
        private VisualElement _mapCanvas;
        private float _canvasHeight;
        private float _canvasWidth;
        private float _scrollOffsetBeforeZoom;
        private IVisualElementScheduledItem _scrollAnimationItem;
        private ScrollViewDragManipulator _dragManipulator;
        private VisualElement _focusFrame;
        private bool _isFocusFrameLocked;
        private Dictionary<int, VisualElement> _nodeElementMap;
        private Dictionary<int, Vector2> _nodeCenterMap;
        private Dictionary<int, List<IStageConnectionViewModel>> _incomingConnectionMap;
        private Dictionary<int, VisualElement> _starRowMap;
        private readonly List<LocalizedMasterText> _stageNameTexts = new();
        private VisualElement _initialFocusElement;
        private VisualElement _backgroundImageElement;
        private IVisualElementScheduledItem _backgroundParallaxItem;

        /// <summary>
        ///     作戦マップの表示領域変更に合わせて縦中央位置と内容の幅を更新する。
        /// </summary>
        /// <param name="evt"> 変更後の表示領域情報。 </param>
        private void HandleViewportGeometryChanged(GeometryChangedEvent evt)
        {
            UpdateVerticalAlignment(evt.newRect.height);
            UpdateContentWidth(evt.newRect.width);
        }

        /// <summary>
        ///     コントローラーのフォーカス移動先へ、マウス操作と同じ牙フレームを表示する。
        /// </summary>
        /// <param name="focusEvent"> フォーカスイベント。 </param>
        private void HandleNodeFocusIn(FocusInEvent focusEvent)
        {
            if (_isFocusFrameLocked || focusEvent.target is not VisualElement node
                || !node.ClassListContains(NODE_USS_CLASS) || !node.enabledInHierarchy)
            {
                return;
            }

            AttachFocusFrameTo(node);
            _scrollView?.ScrollTo(node);
        }

        /// <summary>
        ///     ドラッグでのパン開始時に、進行中のズームスクロールを止めて競合を避ける。
        /// </summary>
        private void HandleDragStarted()
        {
            _scrollAnimationItem?.Pause();
        }

        /// <summary>
        ///     表示領域の購読とドラッグ操作を外す。
        /// </summary>
        private void UnregisterCallbacks()
        {
            foreach (LocalizedMasterText stageNameText in _stageNameTexts)
            {
                stageNameText.Dispose();
            }
            _stageNameTexts.Clear();

            if (_scrollView != null)
            {
                _scrollView.contentViewport?.UnregisterCallback<GeometryChangedEvent>(HandleViewportGeometryChanged);
                _scrollView.UnregisterCallback<FocusInEvent>(HandleNodeFocusIn);
            }

            if (_dragManipulator != null)
            {
                _dragManipulator.OnDragStarted -= HandleDragStarted;
                _dragManipulator.target = null;
                _dragManipulator = null;
            }
        }

        /// <summary>
        ///     列・行の配置を描画領域の座標へ変換し、描画領域の大きさを設定する。
        /// </summary>
        /// <param name="mapCanvas"> ノードと接続線を格納する描画領域。 </param>
        /// <param name="nodes"> 配置するノード。 </param>
        /// <param name="contentWidth"> 描画領域の幅。 </param>
        /// <param name="contentHeight"> 描画領域の高さ。 </param>
        /// <returns> ステージIDの値ごとのノード中心座標。 </returns>
        private static Dictionary<int, Vector2> BuildNodeCenterMap(
            VisualElement mapCanvas,
            IReadOnlyList<StageMapNodeDisplay> nodes,
            out float contentWidth,
            out float contentHeight)
        {
            // 列ごとの行数と、最大の列番号・行数を求める。
            Dictionary<int, int> columnCounts = new();
            int maxColumn = 0;
            int maxRowCount = 1;
            for (int i = 0; i < nodes.Count; i++)
            {
                StageMapNodeDisplay node = nodes[i];
                int rowCount = node.Row + 1;
                if (!columnCounts.TryGetValue(node.Column, out int currentRowCount)
                    || rowCount > currentRowCount)
                {
                    columnCounts[node.Column] = rowCount;
                }
                maxColumn = Mathf.Max(maxColumn, node.Column);
                maxRowCount = Mathf.Max(maxRowCount, rowCount);
            }

            // マップ全体の大きさを決める。
            contentWidth = MAP_PADDING * 2.0f + NODE_SIZE + maxColumn * HORIZONTAL_SPACING;
            contentHeight = MAP_PADDING * 2.0f + NODE_SIZE + (maxRowCount - 1) * VERTICAL_SPACING;
            mapCanvas.style.position = Position.Absolute;
            mapCanvas.style.left = 0.0f;
            mapCanvas.style.top = 0.0f;
            mapCanvas.style.width = contentWidth;
            mapCanvas.style.height = contentHeight;

            // 各ノードの中心位置を求める。行数が少ない列は縦方向の中央に寄せる。
            Dictionary<int, Vector2> nodeCenters = new(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                StageMapNodeDisplay node = nodes[i];
                int columnCount = columnCounts[node.Column];
                float columnOffset = (maxRowCount - columnCount) * VERTICAL_SPACING * 0.5f;
                float centerX = MAP_PADDING + NODE_SIZE * 0.5f + node.Column * HORIZONTAL_SPACING;
                float centerY = MAP_PADDING + NODE_SIZE * 0.5f + columnOffset + node.Row * VERTICAL_SPACING;
                nodeCenters.Add(node.StageId, new Vector2(centerX, centerY));
            }

            return nodeCenters;
        }

        /// <summary>
        ///     接続線の要素を生成する。
        /// </summary>
        /// <param name="mapCanvas"> 接続線を格納する要素。 </param>
        /// <param name="nodeCenters"> ステージIDの値ごとのノード中心座標。 </param>
        /// <param name="connections"> 引く接続線。 </param>
        /// <returns> 接続先ごとの接続線の表示一覧。 </returns>
        private static Dictionary<int, List<IStageConnectionViewModel>> BuildConnectionElements(
            VisualElement mapCanvas,
            Dictionary<int, Vector2> nodeCenters,
            IReadOnlyList<StageMapConnectionDisplay> connections)
        {
            Dictionary<int, List<IStageConnectionViewModel>> incomingConnectionMap = new();
            for (int i = 0; i < connections.Count; i++)
            {
                // 接続元から接続先へ向かう線を、回転させた要素として配置する。
                StageMapConnectionDisplay connection = connections[i];
                Vector2 fromPosition = nodeCenters[connection.FromStageId];
                Vector2 toPosition = nodeCenters[connection.ToStageId];
                Vector2 direction = toPosition - fromPosition;

                VisualElement connectionElement = new()
                {
                    name = $"connection-{connection.FromStageId}-{connection.ToStageId}",
                    pickingMode = PickingMode.Ignore,
                };
                connectionElement.AddToClassList(CONNECTION_USS_CLASS);
                connectionElement.style.position = Position.Absolute;
                connectionElement.style.left = fromPosition.x;
                connectionElement.style.top = fromPosition.y - CONNECTION_THICKNESS * 0.5f;
                connectionElement.style.width = direction.magnitude;
                connectionElement.style.height = CONNECTION_THICKNESS;
                connectionElement.style.transformOrigin = new TransformOrigin(
                    Length.Percent(0.0f),
                    Length.Percent(50.0f));
                connectionElement.style.rotate = new Rotate(
                    new Angle(
                        Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg,
                        AngleUnit.Degree));

                // 進行度に応じて伸ばす塗りの要素を加える。
                VisualElement fillElement = new()
                {
                    name = CONNECTION_FILL_NAME,
                    pickingMode = PickingMode.Ignore,
                };
                fillElement.AddToClassList(CONNECTION_FILL_USS_CLASS);
                connectionElement.Add(fillElement);
                mapCanvas.Add(connectionElement);

                // 接続先のステージごとに、入ってくる接続の表示をまとめる。
                if (!incomingConnectionMap.TryGetValue(
                        connection.ToStageId,
                        out List<IStageConnectionViewModel> incomingConnections))
                {
                    incomingConnections = new List<IStageConnectionViewModel>();
                    incomingConnectionMap.Add(connection.ToStageId, incomingConnections);
                }

                incomingConnections.Add(new StageNodeConnectionView(connectionElement));
            }

            return incomingConnectionMap;
        }

        /// <summary>
        ///     ステージごとのノード要素と、クリックしたノードに残すフレームを生成する。
        ///     フレームは表示対象ノードの子として付け替え、ノードの scale アニメーションに追従させる。
        /// </summary>
        /// <param name="mapCanvas"> ノードを格納する要素。 </param>
        /// <param name="nodeCenters"> ステージIDの値ごとのノード中心座標。 </param>
        /// <param name="nodes"> 配置するノード。 </param>
        /// <returns> ステージIDの値ごとのノード要素。 </returns>
        private Dictionary<int, VisualElement> BuildNodeElements(
            VisualElement mapCanvas,
            Dictionary<int, Vector2> nodeCenters,
            IReadOnlyList<StageMapNodeDisplay> nodes)
        {
            DetachFocusFrame();
            _focusFrame = new VisualElement
            {
                name = FOCUS_FRAME_NAME,
                pickingMode = PickingMode.Ignore,
            };
            _focusFrame.AddToClassList(FOCUS_FRAME_USS_CLASS);
            _isFocusFrameLocked = false;
            _starRowMap = new Dictionary<int, VisualElement>(nodes.Count);
            Dictionary<int, VisualElement> nodeElementMap = new(nodes.Count);

            for (int i = 0; i < nodes.Count; i++)
            {
                StageMapNodeDisplay node = nodes[i];
                Vector2 center = nodeCenters[node.StageId];
                Button nodeElement = new()
                {
                    name = $"stage-{node.StageId}",
                    text = string.Empty,
                };
                nodeElement.AddToClassList("button");
                nodeElement.AddToClassList(NODE_USS_CLASS);
                nodeElement.AddToClassList(node.IsBattle ? BATTLE_NODE_USS_CLASS : STAGE_NODE_USS_CLASS);
                nodeElement.style.position = Position.Absolute;
                nodeElement.style.left = center.x - NODE_SIZE * 0.5f;
                nodeElement.style.top = center.y - NODE_SIZE * 0.5f;
                nodeElement.style.width = NODE_SIZE;
                nodeElement.style.height = NODE_SIZE;

                // ホバー中はフレームをそのノードの子へ付け替える。選択固定中は動かさない。
                // クリックと決定操作(コントローラーのAボタン)によるフレーム固定は SelectNode で行う。
                VisualElement focusTargetNode = nodeElement;
                nodeElement.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    if (_isFocusFrameLocked) { return; }
                    AttachFocusFrameTo(focusTargetNode);
                });

                VisualElement icon = new()
                {
                    pickingMode = PickingMode.Ignore,
                };
                icon.AddToClassList(NODE_ICON_USS_CLASS);
                icon.AddToClassList(node.IsBattle ? NODE_ICON_BATTLE_USS_CLASS : NODE_ICON_SCENARIO_USS_CLASS);
                nodeElement.Add(icon);

                Label label = new()
                {
                    pickingMode = PickingMode.Ignore,
                };
                _stageNameTexts.Add(new LocalizedMasterText(node.StageName, text => label.text = BreakBeforeTitle(text)));
                label.AddToClassList(NODE_LABEL_USS_CLASS);
                nodeElement.Add(label);

                VisualElement lockBadge = new()
                {
                    pickingMode = PickingMode.Ignore,
                };
                lockBadge.AddToClassList(NODE_LOCK_BADGE_USS_CLASS);
                nodeElement.Add(lockBadge);

                VisualElement starRow = new()
                {
                    pickingMode = PickingMode.Ignore,
                };
                starRow.AddToClassList(NODE_STAR_ROW_USS_CLASS);
                for (int starIndex = 0; starIndex < NODE_STAR_MAX_COUNT; starIndex++)
                {
                    Image star = new()
                    {
                        pickingMode = PickingMode.Ignore,
                        sprite = _unachievedStarSprite,
                    };
                    star.AddToClassList(NODE_STAR_USS_CLASS);
                    starRow.Add(star);
                }
                nodeElement.Add(starRow);
                _starRowMap.Add(node.StageId, starRow);

                mapCanvas.Add(nodeElement);
                nodeElementMap.Add(node.StageId, nodeElement);
            }

            return nodeElementMap;
        }

        /// <summary>
        ///     ステージ名を、番号と題名の間で改行する。1行のままでは、隣のノードの名前と重なるため。
        /// </summary>
        /// <param name="stageName"> 表示言語のステージ名。 </param>
        /// <returns> 改行を入れたステージ名。題名の区切りが無い場合は元の文字列。 </returns>
        private static string BreakBeforeTitle(string stageName)
        {
            if (string.IsNullOrEmpty(stageName)) { return stageName; }

            int titleIndex = stageName.IndexOf(JAPANESE_TITLE_OPENING);
            if (titleIndex < 0)
            {
                titleIndex = stageName.IndexOf(ENGLISH_TITLE_OPENING);
            }

            return titleIndex <= 0
                ? stageName
                : $"{stageName[..titleIndex].TrimEnd()}\n{stageName[titleIndex..]}";
        }

        /// <summary>
        ///     フレームを指定ノードの子へ付け替えて表示する。
        ///     VisualElement は親を1つしか持てないため、元の親からは自動で外れる。
        ///     Insert(0) でラベルより背面へ入れ、ラベルの視認性を保つ。
        /// </summary>
        /// <param name="node"> フレームを乗せる対象ノード。 </param>
        private void AttachFocusFrameTo(VisualElement node)
        {
            if (_focusFrame == null || node == null) { return; }

            DetachFocusFrame();
            node.Insert(0, _focusFrame);
            node.AddToClassList(FOCUS_FRAME_NODE_USS_CLASS);
            _focusFrame.style.display = DisplayStyle.Flex;
        }

        /// <summary>
        ///     牙フレームと選択表示を外し、元のノードのクリア状態に応じた円へ戻す。
        /// </summary>
        private void DetachFocusFrame()
        {
            if (_focusFrame == null) { return; }

            _focusFrame.parent?.RemoveFromClassList(FOCUS_FRAME_NODE_USS_CLASS);
            _focusFrame.RemoveFromHierarchy();
            _focusFrame.style.display = DisplayStyle.None;
        }

        /// <summary>
        ///     マップのスクロール位置に合わせて背景画像を左右にパンする。
        ///     背景はズーム表示ではみ出した右側分を、スクロール0%で画像の左端、100%で右端が見えるよう按分してずらす。
        /// </summary>
        private void UpdateBackgroundParallax()
        {
            if (_backgroundImageElement == null || _scrollView == null) { return; }

            // horizontalScroller の lowValue/highValue は horizontal-scroller-visibility="Hidden" の影響で
            // 範囲が取れないことがあるため、自前で追跡しているキャンバス幅と表示領域幅から求める。
            float viewportWidth = GetViewportWidth();
            float maxScrollX = GetMaxScrollX();
            float t = maxScrollX > 0.0f
                ? Mathf.Clamp01(_scrollView.scrollOffset.x / maxScrollX)
                : 0.0f;

            // resolvedStyle.scale は反映タイミングが不安定なため、USS の scale と対応する固定値を使う。
            float extraWidth = viewportWidth * (BACKGROUND_ZOOM_SCALE - 1.0f);

            _backgroundImageElement.style.translate = new Translate(-t * extraWidth, 0.0f);
        }

        /// <summary>
        ///     UIレイアウト確定後の表示領域サイズを使って縦中央位置を更新する。
        /// </summary>
        private void UpdateVerticalAlignmentAfterLayout()
        {
            if (_scrollView == null)
            {
                return;
            }

            float viewportHeight = _scrollView.contentViewport.layout.height;
            if (!IsValidLayoutLength(viewportHeight))
            {
                viewportHeight = _scrollView.contentViewport.resolvedStyle.height;
            }
            if (!IsValidLayoutLength(viewportHeight))
            {
                viewportHeight = _scrollView.layout.height;
            }

            UpdateVerticalAlignment(viewportHeight);
        }

        /// <summary>
        ///     描画領域を表示領域の縦中央へ配置する。
        /// </summary>
        /// <param name="viewportHeight"> ScrollView表示領域の高さ。 </param>
        private void UpdateVerticalAlignment(float viewportHeight)
        {
            if (_mapContent == null || _mapCanvas == null)
            {
                return;
            }

            if (!IsValidLayoutLength(viewportHeight))
            {
                viewportHeight = _canvasHeight;
            }

            float contentHeight = Mathf.Max(_canvasHeight, viewportHeight);
            float canvasTop = (contentHeight - _canvasHeight) * 0.5f + NODE_VERTICAL_OFFSET;
            _mapContent.style.height = contentHeight;
            _mapCanvas.style.top = canvasTop;
        }

        /// <summary>
        ///     内容要素の幅を、右端ノードもフォーカス位置へスクロールできる長さに更新する。
        /// </summary>
        /// <param name="viewportWidth"> ScrollViewの表示領域幅。 </param>
        private void UpdateContentWidth(float viewportWidth)
        {
            if (_mapContent == null) { return; }

            _mapContent.style.width = _canvasWidth + MAP_LEFT_DRAG_BUFFER + CalculateRightScrollBuffer(viewportWidth);
        }

        /// <summary>
        ///     キャンバス右端が表示領域のフォーカス位置まで来られるよう、右側に足すスクロール余白を求める。
        /// </summary>
        /// <param name="viewportWidth"> ScrollViewの表示領域幅。 </param>
        /// <returns> 右側のスクロール余白。表示領域幅が未確定の場合は0。 </returns>
        private static float CalculateRightScrollBuffer(float viewportWidth)
        {
            if (!IsValidLayoutLength(viewportWidth)) { return 0.0f; }

            return viewportWidth * (1.0f - FOCUS_TARGET_SCREEN_RATIO);
        }

        /// <summary>
        ///     水平スクロールできる最大オフセットを求める。
        /// </summary>
        /// <returns> 右側のスクロール余白を含めた最大スクロールオフセットX。 </returns>
        private float GetMaxScrollX()
        {
            float viewportWidth = GetViewportWidth();
            return Mathf.Max(
                0.0f,
                _canvasWidth + MAP_LEFT_DRAG_BUFFER + CalculateRightScrollBuffer(viewportWidth) - viewportWidth);
        }

        /// <summary>
        ///     ScrollViewの表示領域幅を取得する。
        /// </summary>
        /// <returns> レイアウト確定済みの表示領域幅。未確定の場合はresolvedStyleの値。 </returns>
        private float GetViewportWidth()
        {
            float viewportWidth = _scrollView.contentViewport.layout.width;
            if (!IsValidLayoutLength(viewportWidth))
            {
                viewportWidth = _scrollView.contentViewport.resolvedStyle.width;
            }

            return viewportWidth;
        }

        /// <summary>
        ///     指定ノードが画面の注目位置に来るようスクロールしつつ、そのノード中心を基点にマップ全体を拡大する。
        /// </summary>
        /// <param name="nodeCenterInCanvas"> 描画領域ローカル座標でのノード中心。 </param>
        private void ZoomToNode(Vector2 nodeCenterInCanvas)
        {
            if (_mapCanvas == null || _scrollView == null) { return; }

            _mapCanvas.style.transformOrigin = new TransformOrigin(nodeCenterInCanvas.x, nodeCenterInCanvas.y);
            _mapCanvas.AddToClassList(STAGE_MAP_CANVAS_ZOOMED_USS_CLASS);

            _scrollOffsetBeforeZoom = _scrollView.scrollOffset.x;
            float targetScrollX = CalculateFocusedScrollOffsetX(nodeCenterInCanvas.x);
            AnimateScrollOffsetXTo(targetScrollX);
        }

        /// <summary>
        ///     拡大表示を解除し、ズーム前のスクロール位置へ戻す。
        /// </summary>
        private void ResetZoom()
        {
            if (_mapCanvas == null) { return; }

            _mapCanvas.RemoveFromClassList(STAGE_MAP_CANVAS_ZOOMED_USS_CLASS);
            AnimateScrollOffsetXTo(_scrollOffsetBeforeZoom);
        }

        /// <summary>
        ///     指定のキャンバスX座標が画面全体の注目位置に来るスクロールオフセットを求める。
        /// </summary>
        /// <param name="canvasX"> 描画領域ローカル座標でのX位置。 </param>
        /// <returns> スクロール可能範囲にクランプした目標スクロールオフセット。 </returns>
        private float CalculateFocusedScrollOffsetX(float canvasX)
        {
            float contentX = MAP_LEFT_DRAG_BUFFER + canvasX;
            float targetScreenX = GetViewportWidth() * FOCUS_TARGET_SCREEN_RATIO;
            return Mathf.Clamp(contentX - targetScreenX, 0.0f, GetMaxScrollX());
        }

        /// <summary>
        ///     ScrollViewの水平スクロール位置を指定値まで滑らかに移動させる。
        ///     scrollOffset は USS トランジション非対応のため、スケジューラで手動補間する。
        /// </summary>
        /// <param name="targetX"> 目標のスクロールオフセットX。 </param>
        private void AnimateScrollOffsetXTo(float targetX)
        {
            if (_scrollView == null) { return; }

            _scrollAnimationItem?.Pause();

            float startX = _scrollView.scrollOffset.x;
            float elapsedSeconds = 0.0f;
            _scrollAnimationItem = _scrollView.schedule.Execute(() =>
            {
                if (_scrollView == null) { return; }

                elapsedSeconds += SCROLL_ANIMATION_INTERVAL_MS / MILLISECONDS_PER_SECOND;
                float t = Mathf.Clamp01(elapsedSeconds / ZOOM_TRANSITION_DURATION_SECONDS);
                float eased = 1.0f - Mathf.Pow(1.0f - t, SCROLL_EASE_POWER);
                float x = Mathf.Lerp(startX, targetX, eased);
                _scrollView.scrollOffset = new Vector2(x, _scrollView.scrollOffset.y);
                if (t >= 1.0f) { _scrollAnimationItem?.Pause(); }
            }).Every(SCROLL_ANIMATION_INTERVAL_MS);
        }

        /// <summary>
        ///     UIレイアウトから取得した長さが配置計算に使えるか判定する。
        /// </summary>
        /// <param name="length"> 判定する長さ。 </param>
        /// <returns> 有限の正数である場合はtrue。 </returns>
        private static bool IsValidLayoutLength(float length)
        {
            return !float.IsNaN(length)
                && !float.IsInfinity(length)
                && length > 0.0f;
        }
    }
}
