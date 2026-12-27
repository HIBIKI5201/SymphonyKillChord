using KillChord.Runtime.Application.OutGame.StageSelect;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.View.InGame.Skill.SkillUI;
using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.View.InGame.Skill;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.StageSelect;
using KillChord.Runtime.View.Persistent.Localization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.Composition.OutGame.StageSelect
{
    /// <summary>
    ///     ステージ選択画面のノード・接続線・星表示・装備スキル表示の組み立てと破棄を行うクラス。
    /// </summary>
    internal sealed class StageSelectNodeDisplayAssembler
    {
        /// <summary> 装備スキルスロットが空であることを表すID。 </summary>
        private const int EMPTY_SKILL_ID = -1;

        private readonly StageTree _stageTree;
        private readonly IStageLockPolicy _stageLockPolicy;
        private readonly OutGameUIEvent _outGameUIEvent;
        private readonly SaveData _loadedSaveData;
        private readonly SkillRepository _loadedSkillRepository;
        private readonly Sprite _achievedStarSprite;
        private readonly Sprite _unachievedStarSprite;
        private readonly Sprite _hexagonSprite;
        private readonly SkillInputProgressUIConfig _skillBeatVisualConfig;
        private readonly StageDetailScreenView _detailScreenView;
        private readonly UnityEngine.Object _loggingContext;
        private readonly SkillInputProgressViewSetting _skillBeatVisualSetting;

        private StageMapView _stageMapView;
        private SubMissionAchievementResolver _subMissionAchievementResolver;
        private List<StageNodeView> _nodeViews;
        private List<StageNodePresenter> _nodePresenters;
        private Dictionary<StageId, StageNodePresenter> _nodePresenterMap;

        /// <summary> ステージIDをキーにしたノードプレゼンターの一覧。 </summary>
        public IReadOnlyDictionary<StageId, StageNodePresenter> NodePresenterMap => _nodePresenterMap;

        /// <summary>
        ///     表示の組み立てに必要な依存を受け取って初期化します。
        /// </summary>
        /// <param name="stageTree"> ステージツリー。 </param>
        /// <param name="stageLockPolicy"> ステージのロック状態を判定するポリシー。 </param>
        /// <param name="outGameUIEvent"> アウトゲームUIイベント。 </param>
        /// <param name="loadedSaveData"> ロード済みのセーブデータ。 </param>
        /// <param name="loadedSkillRepository"> ロード済みのスキルリポジトリ。未ロード時はnull。 </param>
        /// <param name="achievedStarSprite"> サブミッション達成済みを表す星アイコン。 </param>
        /// <param name="unachievedStarSprite"> サブミッション未達成を表す星アイコン。 </param>
        /// <param name="hexagonSprite"> 発動コマンド表示に使う菱形(六角形)の形状スプライト。 </param>
        /// <param name="skillBeatVisualConfig"> 発動コマンドの配色に使う設定。 </param>
        /// <param name="detailScreenView"> ステージ詳細画面のビュー。 </param>
        /// <param name="loggingContext"> ログ出力時に渡すコンテキストオブジェクト。 </param>
        public StageSelectNodeDisplayAssembler(
            StageTree stageTree,
            IStageLockPolicy stageLockPolicy,
            OutGameUIEvent outGameUIEvent,
            SaveData loadedSaveData,
            SkillRepository loadedSkillRepository,
            Sprite achievedStarSprite,
            Sprite unachievedStarSprite,
            Sprite hexagonSprite,
            SkillInputProgressUIConfig skillBeatVisualConfig,
            StageDetailScreenView detailScreenView,
            UnityEngine.Object loggingContext)
        {
            _stageTree = stageTree;
            _stageLockPolicy = stageLockPolicy;
            _outGameUIEvent = outGameUIEvent;
            _loadedSaveData = loadedSaveData;
            _loadedSkillRepository = loadedSkillRepository;
            _achievedStarSprite = achievedStarSprite;
            _unachievedStarSprite = unachievedStarSprite;
            _hexagonSprite = hexagonSprite;
            _skillBeatVisualConfig = skillBeatVisualConfig;
            _detailScreenView = detailScreenView;
            _loggingContext = loggingContext;
            _skillBeatVisualSetting = TryCreateSkillBeatVisualSetting();
        }

        /// <summary>
        ///     作戦マップのビューを設定します。
        /// </summary>
        /// <param name="stageMapView"> 作戦マップのビュー。破棄済みの場合はnull。 </param>
        public void SetStageMapView(StageMapView stageMapView)
        {
            _stageMapView = stageMapView;
        }

        /// <summary>
        ///     サブミッション達成状況の解決先を設定します。
        /// </summary>
        /// <param name="subMissionAchievementResolver"> サブミッション達成状況の解決先。 </param>
        public void SetSubMissionAchievementResolver(
            SubMissionAchievementResolver subMissionAchievementResolver)
        {
            _subMissionAchievementResolver = subMissionAchievementResolver;
        }

        /// <summary>
        ///     選択されたノードのサブミッション進捗の星を表示し、それ以外のノードの星は非表示にする。
        /// </summary>
        /// <param name="selectedStageId"> 選択されたステージのID。 </param>
        public void ShowStarRowForSelectedNode(StageId selectedStageId)
        {
            if (_stageMapView == null) { return; }

            bool[] subMissionCleared = _stageTree.TryGetNode(selectedStageId, out StageNode node)
                ? _subMissionAchievementResolver?.Resolve(node)
                : null;
            _stageMapView.ShowStarRow(
                selectedStageId.Value,
                subMissionCleared,
                _achievedStarSprite,
                _unachievedStarSprite);
        }

        /// <summary>
        ///     全ノードのサブミッション進捗の星を非表示にする。
        /// </summary>
        public void HideAllStarRows()
        {
            _stageMapView?.HideAllStarRows();
        }

        /// <summary>
        ///     セーブデータの装備スキルIDから、ステージ詳細パネルのアイコン+発動コマンド表示を組み立てて反映する。
        /// </summary>
        public void UpdateEquippedSkillDisplay()
        {
            IReadOnlyList<int> equipmentSkillIds = _loadedSaveData.SkillBuild.EquipmentSkillIDs;
            var names = new List<string>(equipmentSkillIds.Count);
            var icons = new List<Sprite>(equipmentSkillIds.Count);
            var commandColors = new List<Color[]>(equipmentSkillIds.Count);

            for (int i = 0; i < equipmentSkillIds.Count; i++)
            {
                int skillId = equipmentSkillIds[i];
                string displayName = null;
                Sprite icon = null;
                Color[] steps = null;
                // スキルIDはハッシュ由来で負の値も取り得るため、空スロットの判定は「-1(EMPTY_SKILL_ID)かどうか」で行う。
                if (skillId != EMPTY_SKILL_ID
                    && _loadedSkillRepository != null
                    && _loadedSkillRepository.TryGetSkill(new SkillId(skillId), out SkillTemplate template))
                {
                    displayName = MasterTextLocalizer.Localize(template.DisplayName);
                    icon = template.Icon;
                    steps = BuildSkillCommandColors(template);
                }

                names.Add(displayName);
                icons.Add(icon);
                commandColors.Add(steps);
            }

            _detailScreenView.SetEquippedSkillIcons(names, icons, commandColors, _hexagonSprite);
        }

        /// <summary>
        ///     発動コマンドの配色設定を構築する。失敗しても発動コマンド表示なしで続行する。
        /// </summary>
        /// <returns> 構築した配色設定。未設定または構築失敗時はnull。 </returns>
        private SkillInputProgressViewSetting TryCreateSkillBeatVisualSetting()
        {
            if (_skillBeatVisualConfig == null) { return null; }

            try
            {
                return _skillBeatVisualConfig.Create();
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogWarning(
                    $"[{nameof(StageSelectNodeDisplayAssembler)}] 発動コマンドの配色設定の構築に失敗しました。 発動コマンド表示なしで続行します。{exception.Message}",
                    _loggingContext);
                return null;
            }
        }

        /// <summary>
        ///     スキルの発動コマンド(入力パターン)を、インゲームのスキル入力進行UIと同じ配色へ変換する。
        /// </summary>
        /// <param name="template"> 対象のスキルテンプレート。 </param>
        /// <returns> 発動コマンドの各歩数に対応する色一覧。発動コマンドが無い、または配色設定が未解決の場合はnull。 </returns>
        private Color[] BuildSkillCommandColors(SkillTemplate template)
        {
            if (template.Pattern == null || template.Pattern.Length == 0 || _skillBeatVisualSetting == null)
            {
                return null;
            }

            var colors = new Color[template.Pattern.Length];
            for (int i = 0; i < template.Pattern.Length; i++)
            {
                colors[i] = _skillBeatVisualSetting.GetSetting((int)template.Pattern[i]).NormalColor;
            }

            return colors;
        }

        /// <summary>
        ///     StageNodeViewとStageNodePresenterを生成して各リストへ登録する。
        /// </summary>
        public void BuildNodeComponents()
        {
            _nodeViews = new List<StageNodeView>(_stageTree.Nodes.Count);
            _nodePresenters = new List<StageNodePresenter>(_stageTree.Nodes.Count);
            _nodePresenterMap = new Dictionary<StageId, StageNodePresenter>(_stageTree.Nodes.Count);

            // ノードのアニメーションを順番に再生するためのシーケンサーを生成する
            var sequencer = new StageNodeAnimationSequencer();

            for (int i = 0; i < _stageTree.Nodes.Count; i++)
            {
                StageNode node = _stageTree.Nodes[i];
                StageId stageId = node.Id;
                var nodeView = new StageNodeView(
                    _stageMapView.NodeElements[stageId.Value], stageId.Value, _outGameUIEvent);

                // このノードへの接続線View一覧を取得する（存在しない場合はnull）。
                IReadOnlyList<IStageConnectionViewModel> incomingConnectionViews =
                    _stageMapView.GetIncomingConnections(stageId.Value);

                var nodePresenter = new StageNodePresenter(
                    node,
                    nodeView,
                    incomingConnectionViews,
                    sequencer,
                    _stageLockPolicy);

                _nodeViews.Add(nodeView);
                _nodePresenters.Add(nodePresenter);
                // ID で引けるようにマップへも登録する
                _nodePresenterMap.Add(stageId, nodePresenter);
            }

            UpdateInitialStageFocus();
        }

        /// <summary>
        ///     接続関係から配置した進行列が最も先の、解放済みノードを初期フォーカスにします。
        ///     同じ列では既存のノード順を維持し、クリア済みの最終ステージも候補に含めます。
        /// </summary>
        public void UpdateInitialStageFocus()
        {
            // 解放演出の待機中にシーンが破棄された場合は、解放済みUIへ触らない。
            if (_stageMapView == null || _stageTree == null)
            {
                return;
            }

            List<int> unlockedStageIds = new(_stageTree.Nodes.Count);
            foreach (StageNode node in _stageTree.Nodes)
            {
                bool isDemoLocked = _stageLockPolicy != null && _stageLockPolicy.IsStageLocked(node.Id);
                if (!isDemoLocked && node.Status != StageStatus.Locked)
                {
                    unlockedStageIds.Add(node.Id.Value);
                }
            }

            _stageMapView.UpdateInitialFocus(unlockedStageIds);
        }

        /// <summary>
        ///     ステージツリーの配置から、作戦マップに置くノードの表示情報を作ります。
        /// </summary>
        /// <param name="nodePositions"> ステージID別のグリッド位置。</param>
        /// <returns> ノード順の表示情報。</returns>
        public List<StageMapNodeDisplay> CreateNodeDisplays(
            IReadOnlyDictionary<StageId, StageMapNodePosition> nodePositions)
        {
            List<StageMapNodeDisplay> nodes = new(_stageTree.Nodes.Count);
            for (int i = 0; i < _stageTree.Nodes.Count; i++)
            {
                StageNode node = _stageTree.Nodes[i];
                StageMapNodePosition position = nodePositions[node.Id];
                nodes.Add(new StageMapNodeDisplay(
                    node.Id.Value,
                    position.Column,
                    position.Row,
                    node.Definition.StageType == StageType.Battle,
                    node.Definition.StageName));
            }

            return nodes;
        }

        /// <summary>
        ///     ステージツリーの接続から、作戦マップに引く接続線の表示情報を作ります。
        /// </summary>
        /// <returns> 接続線の表示情報。</returns>
        public List<StageMapConnectionDisplay> CreateConnectionDisplays()
        {
            List<StageMapConnectionDisplay> connections = new(_stageTree.Connections.Count);
            for (int i = 0; i < _stageTree.Connections.Count; i++)
            {
                StageNodeConnection connection = _stageTree.Connections[i];
                connections.Add(new StageMapConnectionDisplay(
                    connection.FromStageId.Value,
                    connection.ToStageId.Value));
            }

            return connections;
        }

        /// <summary>
        ///     ノードビューとノードプレゼンターのリソースを解放します。
        /// </summary>
        public void DisposeNodeComponents()
        {
            if (_nodeViews != null)
            {
                for (var i = 0; i < _nodeViews.Count; i++)
                {
                    _nodeViews[i].Dispose();
                }
                _nodeViews.Clear();
            }

            if (_nodePresenters != null)
            {
                for (var i = 0; i < _nodePresenters.Count; i++)
                {
                    _nodePresenters[i].Dispose();
                }
                _nodePresenters.Clear();
                _nodePresenterMap.Clear();
            }
        }
    }
}
