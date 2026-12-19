using KillChord.Runtime.Application.OutGame.Screen;
using KillChord.Runtime.Domain.OutGame.Screen;
using KillChord.Runtime.InfraStructure.OutGame.Screen;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.SkillBuild;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using PointerType = UnityEngine.UIElements.PointerType;

namespace KillChord.Tests.EditMode.Skill
{
    /// <summary>
    ///     改造画面のスキルカード用ドラッグ＆ドロップマニピュレーターのポインターキャプチャ解放、
    ///     要素破棄時のクリーンアップ、および画面遷移スタックの整合性を検証します。
    /// </summary>
    public sealed class SkillElementDragAndDropManipulatorTests
    {
        /// <summary>
        ///     テストごとに UI Toolkit パネル用のウィンドウを準備します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _hostWindow = ScriptableObject.CreateInstance<TestHostWindow>();
            _hostWindow.ShowUtility();
            _hostWindow.position = new Rect(0f, 0f, 800f, 600f);
        }

        /// <summary>
        ///     テストごとにホストウィンドウを破棄します。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            if (_hostWindow != null)
            {
                _hostWindow.Close();
                UnityEngine.Object.DestroyImmediate(_hostWindow);
                _hostWindow = null;
            }
        }

        /// <summary>
        ///     スキルカードをドラッグ閾値未満でクリックした後、ポインターキャプチャが確実に解放され、
        ///     後続の戻るボタン操作がブロックされないことを確認します。
        /// </summary>
        [Test]
        public void ClickSkillCard_ReleasesPointerCapture_AndAllowsSubsequentButtonClicks()
        {
            VisualElement root = _hostWindow.rootVisualElement;
            BuildSkillBuildTestTree(root, out VisualElement listContainer, out VisualElement _, out Button backButton);

            bool backClicked = false;
            using IDisposable backActivation = backButton.RegisterActivation(() => backClicked = true);

            VisualElement card = CreateCard("skill-card-0");
            listContainer.Add(card);
            SkillElementDragAndDropManipulator manipulator = new(card);
            card.AddManipulator(manipulator);

            IPanel panel = root.panel;
            Assert.That(panel, Is.Not.Null);

            Vector2 cardPos = new(120f, 350f);
            SendPointerDown(panel.visualTree, card, cardPos);
            Assert.That(panel.GetCapturingElement(0), Is.SameAs(card));

            // キャプチャ中は実機と同様に visualTree.SendEvent でパネルへ配送し、
            // ターゲット側ハンドラーが正しく終了処理・キャプチャ解放を行うことを検証する。
            SendPointerUp(panel.visualTree, cardPos);
            Assert.That(panel.GetCapturingElement(0), Is.Null);

            SendClick(backButton);
            Assert.That(backClicked, Is.True);
        }

        /// <summary>
        ///     スキルカードをスロット上までドラッグして離したとき、ドロップ通知が発火し、
        ///     カードが元の位置へ戻りポインターキャプチャも解放されることを確認します。
        /// </summary>
        [Test]
        public void DragSkillCardOntoSlot_InvokesDropAction_SnapsBack_AndReleasesPointerCapture()
        {
            VisualElement root = _hostWindow.rootVisualElement;
            BuildSkillBuildTestTree(root, out VisualElement listContainer, out VisualElement slot, out Button _);

            VisualElement precedingCard = CreateCard("skill-card-before");
            VisualElement draggedCard = CreateCard("skill-card-target");
            VisualElement followingCard = CreateCard("skill-card-after");
            listContainer.Add(precedingCard);
            listContainer.Add(draggedCard);
            listContainer.Add(followingCard);

            VisualElement startedElement = null;
            VisualElement droppedElement = null;
            VisualElement droppedSlot = null;
            SkillElementDragAndDropManipulator manipulator = new(
                draggedCard,
                onDropAction: (skill, targetSlot) =>
                {
                    droppedElement = skill;
                    droppedSlot = targetSlot;
                },
                onDragStarted: skill => startedElement = skill);
            draggedCard.AddManipulator(manipulator);

            // EditMode テストの即時実行ではレンダリングパスを待たずに worldBound を確定させる。
            FlushPanelLayout(root);

            Vector2 startPos = draggedCard.worldBound.center;
            Vector2 slotPos = slot.worldBound.center;
            IPanel panel = root.panel;

            SendPointerDown(panel.visualTree, draggedCard, startPos);
            SendPointerMove(panel.visualTree, slotPos);
            SendPointerUp(panel.visualTree, slotPos);

            Assert.That(startedElement, Is.SameAs(draggedCard));
            Assert.That(droppedElement, Is.SameAs(draggedCard));
            Assert.That(droppedSlot, Is.SameAs(slot));
            Assert.That(draggedCard.parent, Is.SameAs(listContainer));
            Assert.That(listContainer.IndexOf(draggedCard), Is.EqualTo(1));
            Assert.That(draggedCard.style.position.value, Is.EqualTo(Position.Relative));
            Assert.That(panel.GetCapturingElement(0), Is.Null);
        }

        /// <summary>
        ///     押下中およびドラッグ中に一覧再構築などでカードがパネルから外れても、
        ///     ポインターキャプチャが残留せず後続要素の操作が可能であることを確認します。
        /// </summary>
        [Test]
        public void DetachCardDuringPressOrDrag_CleansUpCaptureAndAllowsSubsequentInteraction()
        {
            VisualElement root = _hostWindow.rootVisualElement;
            BuildSkillBuildTestTree(root, out VisualElement listContainer, out VisualElement slot, out Button backButton);

            bool backClicked = false;
            using IDisposable backActivation = backButton.RegisterActivation(() => backClicked = true);

            // ケース1: 押下直後にデタッチされた場合。
            VisualElement pressCard = CreateCard("skill-card-press");
            listContainer.Add(pressCard);
            pressCard.AddManipulator(new SkillElementDragAndDropManipulator(pressCard));
            FlushPanelLayout(root);

            IPanel panel = root.panel;
            SendPointerDown(panel.visualTree, pressCard, pressCard.worldBound.center);
            Assert.That(panel.GetCapturingElement(0), Is.SameAs(pressCard));

            pressCard.RemoveFromHierarchy();
            Assert.That(panel.GetCapturingElement(0), Is.Null);

            // ケース2: ドラッグ開始後にデタッチされた場合。
            VisualElement dragCard = CreateCard("skill-card-drag");
            listContainer.Add(dragCard);
            dragCard.AddManipulator(new SkillElementDragAndDropManipulator(dragCard));
            FlushPanelLayout(root);

            Vector2 startPos = dragCard.worldBound.center;
            SendPointerDown(panel.visualTree, dragCard, startPos);
            SendPointerMove(panel.visualTree, slot.worldBound.center);
            Assert.That(panel.GetCapturingElement(0), Is.SameAs(dragCard));

            dragCard.RemoveFromHierarchy();
            Assert.That(panel.GetCapturingElement(0), Is.Null);
            Assert.That(dragCard.style.position.value, Is.EqualTo(Position.Relative));

            SendClick(backButton);
            Assert.That(backClicked, Is.True);
        }

        /// <summary>
        ///     ホーム→改造(1回目)→戻る→研究→戻る→改造(2回目)→設定開閉→戻る の一連遷移で、
        ///     履歴スタックが破綻せずホームへ戻れることを確認します。
        /// </summary>
        [Test]
        public void ScreenTransition_RevisitSkillBuild_OpenCloseSetting_ThenCloseSkillBuild_ReturnsHome()
        {
            ScreenStateRepository stateRepository = new();
            RecordingScreenPresenter presenter = new();
            TestScreenRuleRepository ruleRepository = new();

            ShowScreenUseCase showUseCase = new(stateRepository, ruleRepository, presenter);
            CloseCurrentScreenUseCase closeUseCase = new(stateRepository, presenter);
            ResetToHomeScreenUseCase resetHomeUseCase = new(stateRepository, presenter);

            // Home 起動。
            resetHomeUseCase.Execute();
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.Home));

            // 改造(1回目) → 閉じる → Home。
            showUseCase.Execute(new ShowScreenCommand(ScreenId.SkillBuild));
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.SkillBuild));
            closeUseCase.Execute();
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.Home));

            // 研究 → 閉じる → Home。
            showUseCase.Execute(new ShowScreenCommand(ScreenId.SkillTree));
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.SkillTree));
            closeUseCase.Execute();
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.Home));

            // 改造(2回目) → 設定(Overlay) → 設定を閉じる → 改造を閉じる → Home。
            showUseCase.Execute(new ShowScreenCommand(ScreenId.SkillBuild));
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.SkillBuild));

            showUseCase.Execute(new ShowScreenCommand(ScreenId.Setting));
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.Setting));

            closeUseCase.Execute();
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.SkillBuild));

            closeUseCase.Execute();
            Assert.That(stateRepository.TransitionState.CurrentScreenId, Is.EqualTo(ScreenId.Home));
        }

        private TestHostWindow _hostWindow;

        /// <summary>
        ///     改造画面のコンテナ・スロット・カード一覧・戻るボタンを含むテスト用UIツリーを構築します。
        /// </summary>
        private static void BuildSkillBuildTestTree(
            VisualElement root,
            out VisualElement listContainer,
            out VisualElement slot,
            out Button backButton)
        {
            root.Clear();

            VisualElement container = new() { name = "SkillBuildContainer" };
            container.style.position = Position.Absolute;
            container.style.left = 0f;
            container.style.top = 0f;
            container.style.width = 800f;
            container.style.height = 600f;
            root.Add(container);

            VisualElement skillBuildRoot = new() { name = "SkillBuildRoot" };
            skillBuildRoot.style.width = 800f;
            skillBuildRoot.style.height = 600f;
            container.Add(skillBuildRoot);

            backButton = new Button { name = "BackButton" };
            backButton.style.position = Position.Absolute;
            backButton.style.left = 10f;
            backButton.style.top = 10f;
            backButton.style.width = 120f;
            backButton.style.height = 50f;
            skillBuildRoot.Add(backButton);

            VisualElement slotContainer = new() { name = "SkillElementContainer" };
            slotContainer.AddToClassList("skill-element-container");
            slotContainer.style.position = Position.Absolute;
            slotContainer.style.left = 300f;
            slotContainer.style.top = 80f;
            slotContainer.style.width = 200f;
            slotContainer.style.height = 120f;
            skillBuildRoot.Add(slotContainer);

            slot = new VisualElement { name = "SkillSlot1" };
            slot.AddToClassList("skill-element-slot");
            slot.style.width = 140f;
            slot.style.height = 110f;
            slotContainer.Add(slot);

            listContainer = new VisualElement { name = "SkillListContainer" };
            listContainer.style.position = Position.Absolute;
            listContainer.style.left = 40f;
            listContainer.style.top = 300f;
            listContainer.style.width = 700f;
            listContainer.style.height = 160f;
            listContainer.style.flexDirection = FlexDirection.Row;
            skillBuildRoot.Add(listContainer);
        }

        /// <summary>
        ///     固定サイズのテスト用スキルカード要素を生成します。
        /// </summary>
        /// <param name="name"> 要素名です。 </param>
        /// <returns> 生成したスキルカード要素です。 </returns>
        private static VisualElement CreateCard(string name)
        {
            VisualElement card = new() { name = name };
            card.AddToClassList("draggable");
            card.style.width = 120f;
            card.style.height = 120f;
            card.style.marginRight = 16f;
            return card;
        }

        /// <summary>
        ///     パネルのレイアウト計算を即座に完了させ、worldBound を最新化します。
        /// </summary>
        /// <param name="root"> パネルのルート要素です。 </param>
        private static void FlushPanelLayout(VisualElement root)
        {
            IPanel panel = root.panel;
            if (panel == null)
            {
                return;
            }

            MethodInfo validateLayout = panel.GetType().GetMethod(
                "ValidateLayout",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            validateLayout?.Invoke(panel, null);
        }

        /// <summary>
        ///     PointerDownEvent を組み立てて指定対象へ配送します。
        /// </summary>
        private static void SendPointerDown(VisualElement dispatcherRoot, VisualElement target, Vector2 position)
        {
            using PointerDownEvent evt = PointerDownEvent.GetPooled();
            SetPointerEventProperty(evt, "pointerId", 0);
            SetPointerEventProperty(evt, "pointerType", PointerType.mouse);
            SetPointerEventProperty(evt, "button", 0);
            SetPointerEventProperty(evt, "position", (Vector3)position);
            evt.target = target;
            dispatcherRoot.SendEvent(evt);
        }

        /// <summary>
        ///     PointerMoveEvent を組み立ててルートから配送します。
        /// </summary>
        private static void SendPointerMove(VisualElement dispatcherRoot, Vector2 position)
        {
            using PointerMoveEvent evt = PointerMoveEvent.GetPooled();
            SetPointerEventProperty(evt, "pointerId", 0);
            SetPointerEventProperty(evt, "pointerType", PointerType.mouse);
            SetPointerEventProperty(evt, "position", (Vector3)position);
            dispatcherRoot.SendEvent(evt);
        }

        /// <summary>
        ///     PointerUpEvent を組み立ててルートから配送します。
        /// </summary>
        private static void SendPointerUp(VisualElement dispatcherRoot, Vector2 position)
        {
            using PointerUpEvent evt = PointerUpEvent.GetPooled();
            SetPointerEventProperty(evt, "pointerId", 0);
            SetPointerEventProperty(evt, "pointerType", PointerType.mouse);
            SetPointerEventProperty(evt, "button", 0);
            SetPointerEventProperty(evt, "position", (Vector3)position);
            dispatcherRoot.SendEvent(evt);
        }

        /// <summary>
        ///     ClickEvent を組み立てて対象要素へ配送します。
        /// </summary>
        private static void SendClick(VisualElement target)
        {
            using ClickEvent evt = ClickEvent.GetPooled();
            evt.target = target;
            target.SendEvent(evt);
        }

        /// <summary>
        ///     PointerEventBase の保護プロパティへ値を設定します。
        /// </summary>
        private static void SetPointerEventProperty<TEvent>(TEvent evt, string propertyName, object value)
            where TEvent : PointerEventBase<TEvent>, new()
        {
            PropertyInfo property = typeof(PointerEventBase<TEvent>).GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            property?.SetValue(evt, value);
        }

        /// <summary>
        ///     UI Toolkit パネルを保持するためのテスト用 EditorWindow です。
        /// </summary>
        private sealed class TestHostWindow : EditorWindow
        {
        }

        /// <summary>
        ///     遷移結果を記録するテスト用 Presenter です。
        /// </summary>
        private sealed class RecordingScreenPresenter : IScreenPresenter
        {
            /// <summary> 遷移結果を記録します。 </summary>
            public void Present(ScreenTransitionResult result)
            {
            }
        }

        /// <summary>
        ///     OutGameScreenRuleData と同等の遷移ルールを返すテスト用リポジトリです。
        /// </summary>
        private sealed class TestScreenRuleRepository : IScreenRuleRepository
        {
            /// <summary> 指定画面の遷移ルールを返します。 </summary>
            public ScreenTransitionRule GetRule(ScreenId screenId)
            {
                return screenId switch
                {
                    ScreenId.Home => new ScreenTransitionRule(ScreenTransitionType.Reset, false),
                    ScreenId.Setting => new ScreenTransitionRule(ScreenTransitionType.Overlay, true),
                    _ => new ScreenTransitionRule(ScreenTransitionType.Replace, true),
                };
            }
        }
    }
}
