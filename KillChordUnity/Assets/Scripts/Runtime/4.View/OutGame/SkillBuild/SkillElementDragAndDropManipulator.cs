using System;
using UnityEngine;
using UnityEngine.UIElements;
using PointerType = UnityEngine.UIElements.PointerType;

namespace KillChord.Runtime.View.OutGame.SkillBuild
{
    /// <summary>
    ///   スキルアイコン UI (スキルビルド画面のスキル要素) のドラッグ＆ドロップ操作を管理するクラス。
    /// </summary>
    public class SkillElementDragAndDropManipulator : PointerManipulator
    {
        /// <summary>
        ///     ドラッグ＆ドロップ操作を管理するマニピュレータのコンストラクタ。
        /// </summary>
        /// <param name="target"> 操作対象の VisualElement。 </param>
        /// <param name="onDropAction"> ドロップ時に実行されるアクション。 </param>
        /// <param name="slotContainerName"> スロットコンテナの名前。 </param>
        /// <param name="slotName"> スロットの名前。 </param>
        /// <param name="onDragStarted"> ドラッグが確定した瞬間(移動量が閾値を超えた瞬間)に実行されるアクション。 </param>
        public SkillElementDragAndDropManipulator(
            VisualElement target,
            Action<VisualElement, VisualElement> onDropAction = null,
            string slotContainerName = "skill-element-container",
            string slotName = "skill-element-slot",
            Action<VisualElement> onDragStarted = null)
        {
            this.target = target;
            _onDropAction = onDropAction;
            _slotContainerName = slotContainerName;
            _slotName = slotName;
            _onDragStarted = onDragStarted;

            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
        }

        /// <summary>
        ///     ドラッグ＆ドロップ操作に必要なポインタイベントのコールバックを
        ///     ターゲットの VisualElement に登録するメソッド。
        ///     <para>
        ///         押した後の移動・離す操作はパネルのルートで捕まえる(<see cref="RegisterPanelRootCallbacks"/>)。
        ///         タッチ操作では一覧の ScrollView がポインターキャプチャを奪うことがあり、
        ///         ターゲット側だけで受けるとドラッグ中に指を離したと誤判定するため。
        ///     </para>
        /// </summary>
        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            target.RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);

            if (target.panel != null)
            {
                FetchSkillBuildScreen();
            }

            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(HandleTargetPointerMove);
            target.RegisterCallback<PointerUpEvent>(HandleTargetPointerUp);
            target.RegisterCallback<PointerCancelEvent>(HandleTargetPointerCancel);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        /// <summary>
        ///    ドラッグ＆ドロップ操作に必要なポインタイベントのコールバックを
        ///    ターゲットの VisualElement から解除するメソッド。
        /// </summary>
        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            target.UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);

            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(HandleTargetPointerMove);
            target.UnregisterCallback<PointerUpEvent>(HandleTargetPointerUp);
            target.UnregisterCallback<PointerCancelEvent>(HandleTargetPointerCancel);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            CancelActiveOperation();
        }

        private readonly string _slotContainerName;
        private readonly string _slotName;
        private readonly Action<VisualElement, VisualElement> _onDropAction;
        private readonly Action<VisualElement> _onDragStarted;

        private const string DRAG_COMPLETED_CLASS_NAME = "drag-just-completed";
        private const string SKILL_BUILD_ROOT_NAME = "SkillBuildRoot";
        private const float DRAG_START_THRESHOLD = 10f;

        private bool _isPointerDown;
        private bool _isDragging;
        private bool _isReparentingForDrag;
        private bool _isHandingOverToScroll;
        private int _activePointerId = -1;

        // 押している間だけポインターの移動・離す操作を受け取るパネルのルート要素。
        private VisualElement _panelRoot;

        // ドラッグ開始時のパネル・ワールド座標を保持するフィールド。
        private Vector2 _pointerStartPanel;

        // ドラッグ開始時のスキル要素のワールド座標を保持するフィールド。
        private Vector2 _elementStartWorld;

        // ドラッグ開始時のスキル要素の親要素を保持するフィールド。
        private VisualElement _startParent;

        // ドラッグ開始時のスキル要素の並び順(インデックス)を保持するフィールド。
        // スナップバック時に一覧の末尾へ追加されてしまわないよう、元の位置へ挿入し直すために使う。
        private int _startIndex;

        // ドラッグ中にスキル要素を一時的に追加するスキルビルド画面のルート要素を保持するフィールド。
        private VisualElement _skillBuildScreen;

        /// <summary>
        ///     ドラッグ開始時のポインタダウンイベントを処理するメソッド。
        ///     スキル要素を絶対位置に設定し、ドラッグ開始座標と親要素を保存する。
        /// </summary>
        /// <param name="evt"></param>
        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.pointerType == PointerType.mouse && evt.button != 0)
            { return; }

            // 2本目の指など、操作中のポインター以外の押下は無視する。
            if (_isPointerDown)
            { return; }

            _isPointerDown = true;
            _isDragging = false;
            _isHandingOverToScroll = false;
            _activePointerId = evt.pointerId;
            _pointerStartPanel = (Vector2)evt.position;
            _elementStartWorld = target.worldBound.position;
            _startParent = target.parent;
            _startIndex = GetChildIndex(_startParent, target);
            target.CapturePointer(evt.pointerId);
            RegisterPanelRootCallbacks();

            // 親の ScrollView にポインター操作を渡すと、ドラッグ開始前に
            // スクロール操作として扱われるため、スキル要素側で処理を完結させる。
            evt.StopPropagation();
        }

        /// <summary>
        ///     ターゲット自身がキャプチャ中に受け取るポインタ移動を処理するメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void HandleTargetPointerMove(PointerMoveEvent evt)
        {
            ProcessPointerMove(evt);
        }

        /// <summary>
        ///     ターゲット自身がキャプチャ中に受け取るポインタアップを処理するメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void HandleTargetPointerUp(PointerUpEvent evt)
        {
            ProcessPointerUp(evt);
        }

        /// <summary>
        ///     ターゲット自身がキャプチャ中に受け取るポインタキャンセルを処理するメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void HandleTargetPointerCancel(PointerCancelEvent evt)
        {
            ProcessPointerCancel(evt);
        }

        /// <summary>
        ///     押している間のポインタ移動を、パネルのルートで先に受け取って処理するメソッド。
        ///     <para>
        ///         ルートの TrickleDown で受けると、一覧の ScrollView より先に処理できる。
        ///         ただしターゲット自身がポインターキャプチャを保持している間は、UI Toolkit の仕様上
        ///         ターゲット側ハンドラーに直接配送されるため、二重処理を避けて委ねる。
        ///     </para>
        /// </summary>
        /// <param name="evt"></param>
        private void HandlePanelRootPointerMove(PointerMoveEvent evt)
        {
            if (target.HasPointerCapture(evt.pointerId))
            { return; }

            ProcessPointerMove(evt);
        }

        /// <summary>
        ///    押している間のポインタアップを、パネルのルートで受け取って処理するメソッド。
        ///    ポインターキャプチャが別要素へ移った後でも、実際に指を離したときだけドロップを確定する。
        /// </summary>
        /// <param name="evt"></param>
        private void HandlePanelRootPointerUp(PointerUpEvent evt)
        {
            if (target.HasPointerCapture(evt.pointerId))
            { return; }

            ProcessPointerUp(evt);
        }

        /// <summary>
        ///    OS のジェスチャーなどでポインター操作が取り消されたときに、
        ///    装備は変えずにスキル要素を元の位置へ戻すメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void HandlePanelRootPointerCancel(PointerCancelEvent evt)
        {
            if (target.HasPointerCapture(evt.pointerId))
            { return; }

            ProcessPointerCancel(evt);
        }

        /// <summary>
        ///     押下中のポインタ移動イベントを共通処理するメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void ProcessPointerMove(PointerMoveEvent evt)
        {
            if (!_isPointerDown ||
                evt.pointerId != _activePointerId ||
                evt.isPropagationStopped)
            { return; }

            // スクロールとして渡した後は、ScrollView がキャプチャを取るまで伝播させる。
            if (_isHandingOverToScroll)
            { return; }

            Vector2 pointerCurrent = (Vector2)evt.position;
            Vector2 pointerDelta = pointerCurrent - _pointerStartPanel;
            if (!_isDragging)
            {
                if (pointerDelta.sqrMagnitude < DRAG_START_THRESHOLD * DRAG_START_THRESHOLD)
                {
                    evt.StopPropagation();
                    return;
                }

                // タッチで横向きに動かした場合は一覧のスクロールとして扱い、キャプチャを手放して ScrollView へ操作を渡す。
                // スロットは一覧の上にあるため、カードを運ぶ操作は縦向きの移動で始まる。
                if (IsScrollGesture(evt.pointerType, pointerDelta))
                {
                    _isHandingOverToScroll = true;
                    EndPointerPress();
                    return;
                }

                StartDragging(evt.pointerId);
            }

            VisualElement parent = target.parent;
            if (parent != null)
            {
                Vector2 newWorld = _elementStartWorld + pointerDelta;
                Vector2 newLocal = parent.WorldToLocal(newWorld);
                target.style.left = newLocal.x;
                target.style.top = newLocal.y;
            }

            evt.StopPropagation();
        }

        /// <summary>
        ///     押下中のポインタアップイベントを共通処理するメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void ProcessPointerUp(PointerUpEvent evt)
        {
            if (!_isPointerDown ||
                evt.pointerId != _activePointerId)
            { return; }

            if (!_isDragging)
            {
                // ドラッグしていない場合はタップとして扱い、クリック判定のため伝播は止めない。
                EndPointerPress();
                return;
            }

            // 一覧の元位置へ戻してからキャプチャを放し、ScrollView にも操作の終了を伝える。
            MarkDragCompleted();
            CompleteDrag(canDrop: true);
            EndPointerPress();
            evt.StopPropagation();
        }

        /// <summary>
        ///     押下中のポインタキャンセルイベントを共通処理するメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void ProcessPointerCancel(PointerCancelEvent evt)
        {
            if (!_isPointerDown ||
                evt.pointerId != _activePointerId)
            { return; }

            if (!_isDragging)
            {
                EndPointerPress();
                return;
            }

            MarkDragCompleted();
            CompleteDrag(canDrop: false);
            EndPointerPress();
        }

        /// <summary>
        ///     ポインターキャプチャが外れたときのイベントを処理するメソッド。
        ///     <para>
        ///         ドラッグ中に ScrollView などへキャプチャを奪われても、指を離すまではドラッグを続ける。
        ///         移動・離す操作はパネルのルートで受け取っているため、キャプチャを取り直すだけでよい。
        ///     </para>
        /// </summary>
        /// <param name="evt"></param>
        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (!_isPointerDown ||
                evt.pointerId != _activePointerId)
            { return; }

            // ドラッグ用ルートへの親変更で発生したキャプチャ解除は操作終了として扱わない。
            // 再取得後に遅れて通知された場合も、現在キャプチャ中なら同様に無視する。
            if (_isReparentingForDrag ||
                target.HasPointerCapture(evt.pointerId))
            { return; }

            if (_isDragging && target.panel != null)
            {
                target.CapturePointer(evt.pointerId);
                return;
            }

            // ドラッグ前にキャプチャが外れた場合(ScrollView のスクロール開始など)は、押下を終える。
            EndPointerPress();
        }

        /// <summary>
        ///     ターゲットがパネルから外れたときに、押下中およびドラッグ中の操作を安全に片付けるメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            // ドラッグ用ルートへの親変更でも一時的に外れるため、そのときは操作を続ける。
            if (_isReparentingForDrag)
            { return; }

            if (_isPointerDown || _isDragging)
            {
                CancelActiveOperation();
            }
        }

        /// <summary>
        ///     実行中のドラッグまたは押下状態を中断し、レイアウト・キャプチャ・ルートコールバックを初期化するメソッド。
        /// </summary>
        private void CancelActiveOperation()
        {
            if (_isDragging)
            {
                target.style.position = Position.Relative;
                target.style.left = StyleKeyword.Null;
                target.style.top = StyleKeyword.Null;
                _isDragging = false;
            }

            if (_isPointerDown)
            {
                EndPointerPress();
            }
            else
            {
                UnregisterPanelRootCallbacks();
            }
        }

        /// <summary>
        ///     押している間だけ、パネルのルートでポインターの移動・離す・取り消しを受け取るよう登録するメソッド。
        /// </summary>
        private void RegisterPanelRootCallbacks()
        {
            UnregisterPanelRootCallbacks();

            _panelRoot = target.panel?.visualTree;
            if (_panelRoot == null) { return; }

            _panelRoot.RegisterCallback<PointerMoveEvent>(HandlePanelRootPointerMove, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<PointerUpEvent>(HandlePanelRootPointerUp, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<PointerCancelEvent>(HandlePanelRootPointerCancel, TrickleDown.TrickleDown);
        }

        /// <summary>
        ///     パネルのルートに登録したポインターのコールバックを解除するメソッド。
        /// </summary>
        private void UnregisterPanelRootCallbacks()
        {
            if (_panelRoot == null) { return; }

            _panelRoot.UnregisterCallback<PointerMoveEvent>(HandlePanelRootPointerMove, TrickleDown.TrickleDown);
            _panelRoot.UnregisterCallback<PointerUpEvent>(HandlePanelRootPointerUp, TrickleDown.TrickleDown);
            _panelRoot.UnregisterCallback<PointerCancelEvent>(HandlePanelRootPointerCancel, TrickleDown.TrickleDown);
            _panelRoot = null;
        }

        /// <summary>
        ///     押下状態を終了し、ポインターキャプチャとルートのコールバックを解放するメソッド。
        /// </summary>
        private void EndPointerPress()
        {
            int pointerId = _activePointerId;
            _isPointerDown = false;
            _isHandingOverToScroll = false;
            _activePointerId = -1;
            UnregisterPanelRootCallbacks();

            if (pointerId >= 0 && target.HasPointerCapture(pointerId))
            {
                target.ReleasePointer(pointerId);
            }
        }

        /// <summary>
        ///     ドラッグ開始前の移動を、一覧のスクロール操作として扱うかを判定するメソッド。
        /// </summary>
        /// <param name="pointerType"> ポインターの種類。 </param>
        /// <param name="pointerDelta"> 押した位置からの移動量。 </param>
        /// <returns> タッチ・ペンで横向きの移動が大きい場合は true。 </returns>
        private static bool IsScrollGesture(string pointerType, Vector2 pointerDelta)
        {
            // マウスは ScrollView のドラッグスクロールが働かないため、常にカードを運ぶ操作として扱う。
            if (pointerType == PointerType.mouse) { return false; }

            return Mathf.Abs(pointerDelta.x) > Mathf.Abs(pointerDelta.y);
        }

        /// <summary>
        ///     ドラッグ直後のクリックを選択操作として扱わないための印を付ける。
        /// </summary>
        private void MarkDragCompleted()
        {
            target.AddToClassList(DRAG_COMPLETED_CLASS_NAME);
            target.schedule.Execute(() =>
                target.RemoveFromClassList(DRAG_COMPLETED_CLASS_NAME));
        }

        /// <summary>
        ///     ドロップ位置を判定して装備状態の更新を通知し、
        ///     スキル要素は結果によらず常に一覧上の元の位置へ戻す。
        /// </summary>
        /// <param name="canDrop"> スロットへのドロップを受け付ける場合は true。操作が取り消された場合は false。 </param>
        private void CompleteDrag(bool canDrop)
        {
            if (!_isDragging) { return; }

            VisualElement slotElement = null;
            bool droppedOnSlot = canDrop
                && TryFindClosestSlot(requireOverlap: true, out slotElement);

            // カード要素は装備の成否によらず、常に一覧の元位置へ戻す。
            // 装備状態はバッジ表示で示すため、スロットへの再親化は行わない。
            SnapBackToStart();

            _onDropAction?.Invoke(target, droppedOnSlot ? slotElement : null);

            _isDragging = false;
        }

        /// <summary>
        ///    ターゲットの VisualElement がパネルにアタッチされたときのイベントを処理するメソッド。
        /// </summary>
        /// <param name="evt"></param>
        private void OnAttachToPanel(AttachToPanelEvent evt)
        {
            FetchSkillBuildScreen();
        }


        /// <summary>
        ///     ターゲットの VisualElement が属するパネルのビジュアルツリーから、
        ///     改造画面のルート要素を検索して保存するメソッド。
        /// </summary>
        private void FetchSkillBuildScreen()
        {
            VisualElement root = target.panel?.visualTree;
            if (root == null)
            {
                _skillBuildScreen = null;
                return;
            }

            VisualElement skillBuildContainer = root.Q<VisualElement>("SkillBuildContainer");
            _skillBuildScreen = skillBuildContainer?.Q<VisualElement>(SKILL_BUILD_ROOT_NAME);

            if (_skillBuildScreen == null)
            {
                Debug.LogError($"[{nameof(SkillElementDragAndDropManipulator)}] SkillElementDragAndDropManipulator: スキルビルド画面のルート要素 '{SKILL_BUILD_ROOT_NAME}' が見つかりません。ドラッグ&ドロップ操作が正しく機能しない可能性があります。");
            }
        }

        /// <summary>
        ///     移動閾値を超えた時にドラッグ状態へ移行する。
        /// </summary>
        private void StartDragging(int pointerId)
        {
            _isDragging = true;
            target.style.position = Position.Absolute;
            _onDragStarted?.Invoke(target);

            // キャプチャ中の要素を別の親へ移すと PointerCaptureOutEvent が発生するため、
            // 親変更による通知を無視し、移動後にキャプチャを再取得する。
            if (_skillBuildScreen != null)
            {
                _isReparentingForDrag = true;
                try
                {
                    _skillBuildScreen.Add(target);
                    Vector2 localPosition = _skillBuildScreen.WorldToLocal(_elementStartWorld);
                    target.style.left = localPosition.x;
                    target.style.top = localPosition.y;

                    if (!target.HasPointerCapture(pointerId))
                    {
                        target.CapturePointer(pointerId);
                    }
                }
                finally
                {
                    _isReparentingForDrag = false;
                }
            }

            target.BringToFront();

            if (!target.HasPointerCapture(pointerId))
            {
                target.CapturePointer(pointerId);
            }
        }

        /// <summary>
        ///     ドロップ可能なスロットを検索するメソッド。
        ///     requireOverlap が true の場合、スキル要素と重なっているスロットのみを対象とする。
        /// </summary>
        /// <param name="requireOverlap"></param>
        /// <returns></returns>
        private bool TryFindClosestSlot(bool requireOverlap, out VisualElement element)
        {
            element = null;
            // ドロップ対象のスロットを検索するために、
            // スキル要素が属するパネルのビジュアルツリーを取得する。
            if (target.panel == null || _skillBuildScreen == null) { return false; }

            // スロットコンテナを検索する。
            // スロットコンテナが指定されていない場合は、ルートをスロットの検索対象とする。
            VisualElement slotsRoot = string.IsNullOrEmpty(_slotContainerName)
                ? _skillBuildScreen
                : _skillBuildScreen.Query<VisualElement>(className: _slotContainerName);

            // スロットコンテナが見つからない場合は、ドロップ可能なスロットが存在しないとみなす。
            if (slotsRoot == null) { return false; }

            // スロットコンテナ内のスロットをすべて検索する。
            var slots = slotsRoot.Query<VisualElement>(className: _slotName).ToList();
            // スロットが見つからない場合は、ドロップ可能なスロットが存在しないとみなす。
            if (slots.Count == 0) { return false; }

            // スキル要素と最も近いスロットを検索する。
            VisualElement closest = null;
            float minDistance = float.MaxValue;

            foreach (var slot in slots)
            {
                // requireOverlap が true の場合、スキル要素と重なっていないスロットは候補から除外する。
                if (requireOverlap && !target.worldBound.Overlaps(slot.worldBound))
                { continue; }

                // スキル要素とスロットの中心点間の距離を計算する。
                float distance = Vector2.Distance(slot.worldBound.center, target.worldBound.center);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closest = slot;
                }
            }

            element = closest;
            return closest != null;
        }

        /// <summary>
        ///    ドロップ結果によらず、スキル要素をドラッグ開始位置(一覧上の元位置)へ
        ///    スナップバックさせるメソッド。
        /// </summary>
        private void SnapBackToStart()
        {
            // スタイルをリセットする。
            target.style.position = Position.Relative;

            // ドラッグ開始位置に戻すために、スタイルの left と top を null に設定する。
            target.style.left = StyleKeyword.Null;
            target.style.top = StyleKeyword.Null;

            if (target.parent == null || _startParent == null) { return; }

            // Add() は末尾に追加されてしまい元の並び順が崩れるため、
            // ドラッグ開始時のインデックスへ挿入し直して並び順を保つ。
            _isReparentingForDrag = true;
            try
            {
                int insertIndex = Mathf.Clamp(_startIndex, 0, _startParent.childCount);
                _startParent.Insert(insertIndex, target);
            }
            finally
            {
                _isReparentingForDrag = false;
            }
        }

        /// <summary>
        ///     指定した親要素における子要素のインデックスを取得するメソッド。
        /// </summary>
        /// <param name="parent"> 検索対象の親要素。 </param>
        /// <param name="child"> 検索するインデックス。 </param>
        /// <returns> 子要素のインデックス。見つからない場合は -1。 </returns>
        private static int GetChildIndex(VisualElement parent, VisualElement child)
        {
            if (parent == null) { return -1; }

            int index = 0;
            foreach (VisualElement current in parent.Children())
            {
                if (ReferenceEquals(current, child))
                {
                    return index;
                }

                index++;
            }

            return -1;
        }
    }
}
