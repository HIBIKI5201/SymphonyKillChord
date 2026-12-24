using System.Linq;
using KillChord.Runtime.Adaptor.OutGame.SkillTree;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.Domain.OutGame.SkillTree.Entity;
using KillChord.Runtime.Domain.OutGame.SkillTree.ValueObject;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.OutGame.SkillTree;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.Utility.OutGame;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.SkillTree;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.Composition.OutGame.SkillTree
{
    /// <summary>
    ///     スキルツリーのノード・接続線・解放段階のグラフを組み立てるクラス。
    /// </summary>
    internal sealed class SkillTreeNodeGraphAssembler
    {
        /// <summary> ノードIDとノードEntityの対応表です。 </summary>
        public Dictionary<SkillNodeId, SkillNodeEntity> SkillNodeEntities { get; private set; }

        /// <summary> ノードIDとノードViewの対応表です。 </summary>
        public Dictionary<int, ISkillNodeViewModel> SkillNodeViews { get; private set; }

        /// <summary> ノードIDとノードのUI要素の対応表です。 </summary>
        public Dictionary<int, VisualElement> SkillNodeElements { get; private set; }

        /// <summary> 接続線名と接続線Viewの対応表です。 </summary>
        public Dictionary<string, ISkillNodeConnViewModel> SkillNodeConnViews { get; private set; }

        /// <summary> ノードIDと接続線名の対応表です。 </summary>
        public Dictionary<int, string[]> SkillNodeConnBinds { get; private set; }

        /// <summary> ノードIDの解放で開く段階のUI要素の対応表です。 </summary>
        public Dictionary<int, VisualElement> UnlockPhases { get; private set; }

        /// <summary> 全ノードの解放で開く段階のUI要素の一覧です。 </summary>
        public List<VisualElement> AllNodesUnlockedPhases { get; private set; }

        /// <summary>
        ///     永続化された数値IDをスキルノードIDへ変換します。
        /// </summary>
        /// <param name="values"> 永続化された数値ID。 </param>
        /// <returns> スキルノードID配列。 </returns>
        public static SkillNodeId[] CreateSkillNodeIds(IReadOnlyList<int> values)
        {
            SkillNodeId[] ids = new SkillNodeId[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                ids[i] = new SkillNodeId(values[i]);
            }

            return ids;
        }

        /// <summary>
        ///     永続化された数値IDをスキルIDへ変換します。
        /// </summary>
        /// <param name="values"> 永続化された数値ID。 </param>
        /// <returns> スキルID配列。 </returns>
        public static SkillId[] CreateSkillIds(IReadOnlyList<int> values)
        {
            SkillId[] ids = new SkillId[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                ids[i] = new SkillId(values[i]);
            }

            return ids;
        }

        /// <summary>
        ///     スキルノードのEntityとViewを作成し、ノードIDとの紐づきを作成します。
        /// </summary>
        /// <param name="rootElement"> スキルツリー画面のルート要素。 </param>
        /// <param name="skillNodeBindRepo"> スキルノード接続定義リポジトリ。 </param>
        /// <param name="skillNodeDataRepo"> スキルノード定義リポジトリ。 </param>
        /// <param name="skillUnlockData"> セーブデータのスキル解放情報。 </param>
        /// <param name="outGameUIEvent"> アウトゲームUIイベント。 </param>
        /// <param name="skillRepository"> スキル名・アイコンの名前解決に使うリポジトリ。読み込みに失敗している場合はnull。 </param>
        /// <param name="statusBonusEffectIcons"> ステータスボーナス効果種別とアイコンの対応表。 </param>
        /// <param name="assetMapAssembler"> ノードアイコンの解決に使うアセット対応表組み立てクラス。 </param>
        public void BuildSkillNodes(
            VisualElement rootElement,
            SkillNodeBindRepository skillNodeBindRepo,
            SkillNodeDataRepository skillNodeDataRepo,
            SkillUnlockData skillUnlockData,
            OutGameUIEvent outGameUIEvent,
            SkillRepository skillRepository,
            Dictionary<StatusBonusEffectKind, Sprite> statusBonusEffectIcons,
            SkillTreeAssetMapAssembler assetMapAssembler)
        {
            // UI のノードごとに、対応するデータからエンティティとビューを作る。
            List<Button> nodes = rootElement.Query<Button>(className: UssClassNameConstants.USS_CLASS_SKILL_NODE).ToList();
            SkillNodeEntities = new();
            SkillNodeViews = new();
            SkillNodeElements = new();

            for (int i = 0; i < nodes.Count; i++)
            {
                string nodeName = nodes[i].name;
                SkillNodeBindData bind = skillNodeBindRepo.FindByName(nodeName);
                SkillNodeData nodeData = bind != null ? skillNodeDataRepo.FindNodeData(bind.SkillNodeId) : null;
                if (nodeData == null)
                {
                    throw new KeyNotFoundException($"SkillNodeBindDataが見つかりません：{nodeName}");
                }

                SkillNodeEntity nodeEntity = nodeData.ToDomain();
                SkillNodeView nodeView = new SkillNodeView(nodes[i], nodeData.NodeId.Id, outGameUIEvent);
                SetNodeUnlockState(nodeView, nodeEntity, skillUnlockData);
                nodeView.SetIcon(assetMapAssembler.GetNodeIcon(nodeEntity, skillRepository, statusBonusEffectIcons));

                SkillNodeEntities.Add(nodeData.NodeId, nodeEntity);
                SkillNodeViews.Add(nodeData.NodeId.Id, nodeView);
                SkillNodeElements.Add(nodeData.NodeId.Id, nodes[i]);
            }

            // 各ノードの親ノードを設定する。
            foreach (SkillNodeEntity entity in SkillNodeEntities.Values)
            {
                SkillNodeData data = skillNodeDataRepo.FindNodeData(entity.SkillNodeIdVO);
                SkillNodeEntity[] parents = new SkillNodeEntity[data.ParentNodeCount];
                for (int i = 0; i < data.ParentNodeCount; i++)
                {
                    SkillNodeId parentNodeId = data.GetParentNodeId(i);
                    if (!SkillNodeEntities.TryGetValue(parentNodeId, out SkillNodeEntity parent))
                    {
                        throw new KeyNotFoundException(
                            $"親ノードID {parentNodeId.Id} が UI/Bind 構築結果に存在しません。子ノードID: {entity.SkillNodeIdVO.Id}");
                    }

                    parents[i] = parent;
                }

                entity.SetParent(parents);
            }
        }

        /// <summary>
        ///     各ノードの親子関係から、子ノードIDと親ノードIDの組を作ります。
        /// </summary>
        /// <returns> 子ノードIDと親ノードIDの組の一覧。 </returns>
        public List<(int ChildNodeId, int ParentNodeId)> CreateNodeConnections()
        {
            List<(int ChildNodeId, int ParentNodeId)> connections = new();
            foreach (SkillNodeEntity entity in SkillNodeEntities.Values)
            {
                if (entity.Parents == null)
                {
                    continue;
                }

                for (int i = 0; i < entity.Parents.Length; i++)
                {
                    connections.Add((entity.SkillNodeIdVO.Id, entity.Parents[i].SkillNodeIdVO.Id));
                }
            }

            return connections;
        }

        /// <summary>
        ///     親を持たない起点ノードへ、初期フォーカス用のUSSクラスを付与します。
        /// </summary>
        /// <param name="navigationView"> 初期フォーカスの付与先となるナビゲーションView。 </param>
        public void MarkInitialFocusNode(SkillTreeNavigationView navigationView)
        {
            SkillNodeEntity rootEntity = null;
            int rootCount = 0;

            foreach (SkillNodeEntity entity in SkillNodeEntities.Values)
            {
                if (entity.Parents != null && entity.Parents.Length > 0)
                {
                    continue;
                }

                rootCount++;

                // 起点が複数ある場合でも結果が実行ごとに変わらないよう、
                // ノードIDが最小のものを採用する。Dictionaryの列挙順は保証されないため。
                if (rootEntity == null || entity.SkillNodeIdVO.Id < rootEntity.SkillNodeIdVO.Id)
                {
                    rootEntity = entity;
                }
            }

            if (rootEntity == null)
            {
                Debug.LogWarning(
                    $"[{nameof(SkillTreeNodeGraphAssembler)}] 親を持たない起点ノードが見つかりません。"
                    + " 初期フォーカスは戻るボタンへフォールバックします。");
                return;
            }

            if (rootCount > 1)
            {
                Debug.LogWarning(
                    $"[{nameof(SkillTreeNodeGraphAssembler)}] 親を持たない起点ノードが{rootCount}件あります。"
                    + $" ノードID {rootEntity.SkillNodeIdVO.Id} を初期フォーカス先に採用しました。");
            }

            if (!navigationView.MarkInitialFocusNode(rootEntity.SkillNodeIdVO.Id))
            {
                Debug.LogWarning(
                    $"[{nameof(SkillTreeNodeGraphAssembler)}] 起点ノードの要素が取得できませんでした。"
                    + $" ノードID: {rootEntity.SkillNodeIdVO.Id}");
            }
        }

        /// <summary>
        ///     ノード接続線のViewを作成します。
        /// </summary>
        /// <param name="rootElement"> スキルツリー画面のルート要素。 </param>
        public void BuildNodeConns(VisualElement rootElement)
        {
            List<VisualElement> conns = rootElement.Query(className: UssClassNameConstants.USS_CLASS_SKILL_NODE_CONN).ToList();
            SkillNodeConnViews = new();
            for (int i = 0; i < conns.Count; i++)
            {
                string name = conns[i].name;
                SkillNodeConnView view = new SkillNodeConnView(conns[i]);
                SkillNodeConnViews.Add(name, view);
            }
        }

        /// <summary>
        ///     スキルノードと接続線の紐づきを作成します。
        /// </summary>
        /// <param name="skillNodeBindRepo"> スキルノード接続定義リポジトリ。 </param>
        public void BuildConnBinds(SkillNodeBindRepository skillNodeBindRepo)
        {
            SkillNodeConnBinds = new();
            foreach (SkillNodeBindData bind in skillNodeBindRepo.SkillNodeBinds)
            {
                SkillNodeConnBinds.Add(bind.SkillNodeId.Id, bind.FromConnNames?.ToArray());
            }
        }

        /// <summary>
        ///     スキルノードの初期解放状態を設定します。
        /// </summary>
        /// <param name="view"> 対象ノードViewです。 </param>
        /// <param name="entity"> 対象ノードEntityです。 </param>
        /// <param name="skillUnlockData"> セーブデータのスキル解放情報。 </param>
        private void SetNodeUnlockState(SkillNodeView view, SkillNodeEntity entity, SkillUnlockData skillUnlockData)
        {
            // セーブデータには強化回数分だけ同じIDが記録されているため、その回数分だけ強化する。
            int[] unlockedNodeIds = skillUnlockData.UnlockedSkillNodeIds;
            for (int i = 0; i < unlockedNodeIds.Length; i++)
            {
                if (unlockedNodeIds[i] == entity.SkillNodeIdVO.Id)
                {
                    entity.Unlock();
                }
            }

            if (entity.IsUnlocked)
            {
                view.SetUnlocked();
            }
        }

        /// <summary>
        ///     解放段階の初期状態を設定します。
        /// </summary>
        /// <param name="rootElement"> スキルツリー画面のルート要素。 </param>
        /// <param name="skillNodePhaseBindRepo"> スキルツリー段階定義リポジトリ。 </param>
        /// <param name="skillUnlockData"> セーブデータのスキル解放情報。 </param>
        public void InitializePhaseState(
            VisualElement rootElement,
            SkillNodePhaseBindDataRepository skillNodePhaseBindRepo,
            SkillUnlockData skillUnlockData)
        {
            UnlockPhases = new();
            AllNodesUnlockedPhases = new();
            for (int i = 0; i < skillNodePhaseBindRepo.PhaseBindData.Count; i++)
            {
                SkillNodePhaseBindData phaseBindData = skillNodePhaseBindRepo.PhaseBindData[i];
                string phaseName = phaseBindData.PhaseName;
                VisualElement phaseRoot = rootElement.Q(phaseName);
                if (phaseBindData.IsAllNodesUnlockRequired)
                {
                    // 全ノードの解放で開く段階は、サービス生成後にまとめて判定する。
                    AllNodesUnlockedPhases.Add(phaseRoot);
                }
                else
                {
                    UnlockPhases.Add(phaseBindData.RequiredSkillNodeId.Id, phaseRoot);
                }

                phaseRoot.visible = false;
            }

            for (int i = 0; i < skillUnlockData.UnlockedSkillNodeIds.Length; i++)
            {
                SetUnlockPhaseState(rootElement, skillNodePhaseBindRepo, skillUnlockData.UnlockedSkillNodeIds[i]);
            }
        }

        /// <summary>
        ///     全ノードの解放で開く段階を表示します。
        /// </summary>
        public void SetAllNodesUnlockedPhasesVisible()
        {
            for (int i = 0; i < AllNodesUnlockedPhases.Count; i++)
            {
                AllNodesUnlockedPhases[i].visible = true;
            }
        }

        /// <summary>
        ///     解放段階を設定します。
        /// </summary>
        /// <param name="rootElement"> スキルツリー画面のルート要素。 </param>
        /// <param name="skillNodePhaseBindRepo"> スキルツリー段階定義リポジトリ。 </param>
        /// <param name="nodeId"> 解放済みノードIDです。 </param>
        private void SetUnlockPhaseState(
            VisualElement rootElement,
            SkillNodePhaseBindDataRepository skillNodePhaseBindRepo,
            int nodeId)
        {
            if (skillNodePhaseBindRepo.TryGetUnlockPhaseName(new SkillNodeId(nodeId), out string phaseName))
            {
                rootElement.Q(phaseName).visible = true;
            }
        }

        /// <summary>
        ///     生成したスキルノードのViewを破棄します。
        /// </summary>
        public void DisposeNodeViews()
        {
            if (SkillNodeViews == null)
            {
                return;
            }

            foreach (ISkillNodeViewModel skillNodeViewModel in SkillNodeViews.Values)
            {
                if (skillNodeViewModel is SkillNodeView skillNodeView)
                {
                    skillNodeView.Dispose();
                }
            }
        }
    }
}
