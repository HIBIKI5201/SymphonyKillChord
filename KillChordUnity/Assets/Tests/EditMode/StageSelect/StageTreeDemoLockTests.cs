using KillChord.Runtime.Application.OutGame.StageSelect;
using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using NUnit.Framework;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.StageSelect
{
    /// <summary>
    ///     体験版のステージ範囲制限（ロック中間ノードの通過解放と範囲外制限）を検証します。
    /// </summary>
    public sealed class StageTreeDemoLockTests
    {
        /// <summary>
        ///     stage_01 クリア時、ロック中の scenario_stage_02 を Locked のまま stage_02 が解放されることを確認します。
        /// </summary>
        [Test]
        public void CompleteStage_Stage01_UnlocksStage02WhileKeepingScenario02Locked()
        {
            StageTree tree = CreateMasterLikeTree(out Dictionary<int, StageNode> nodeMap);
            StageProgressService service = new StageProgressService(tree, CreateDemoPolicy());

            service.CompleteStage(new StageId(STAGE_01_ID));

            Assert.That(nodeMap[STAGE_01_ID].Status, Is.EqualTo(StageStatus.Cleared));
            Assert.That(nodeMap[SCENARIO_02_ID].Status, Is.EqualTo(StageStatus.Locked));
            Assert.That(nodeMap[STAGE_02_ID].Status, Is.EqualTo(StageStatus.Unlocked));
            Assert.That(nodeMap[SCENARIO_03_ID].Status, Is.EqualTo(StageStatus.Locked));
            Assert.That(nodeMap[STAGE_03_ID].Status, Is.EqualTo(StageStatus.Locked));
        }

        /// <summary>
        ///     stage_02 クリア時、ロック中の scenario_stage_03 を Locked のまま stage_03 が解放されることを確認します。
        /// </summary>
        [Test]
        public void CompleteStage_Stage02_UnlocksStage03WhileKeepingScenario03Locked()
        {
            StageTree tree = CreateMasterLikeTree(out Dictionary<int, StageNode> nodeMap);
            StageProgressService service = new StageProgressService(tree, CreateDemoPolicy());

            service.CompleteStage(new StageId(STAGE_01_ID));
            service.CompleteStage(new StageId(STAGE_02_ID));

            Assert.That(nodeMap[SCENARIO_03_ID].Status, Is.EqualTo(StageStatus.Locked));
            Assert.That(nodeMap[STAGE_03_ID].Status, Is.EqualTo(StageStatus.Unlocked));
        }

        /// <summary>
        ///     stage_03 クリア後、後続の scenario_stage_04〜scenario_stage_05 がすべて Locked のままであることを確認します。
        /// </summary>
        [Test]
        public void CompleteStage_Stage03_DoesNotUnlockOutOfScopeStages()
        {
            StageTree tree = CreateMasterLikeTree(out Dictionary<int, StageNode> nodeMap);
            StageProgressService service = new StageProgressService(tree, CreateDemoPolicy());

            service.CompleteStage(new StageId(STAGE_01_ID));
            service.CompleteStage(new StageId(STAGE_02_ID));
            service.CompleteStage(new StageId(STAGE_03_ID));

            Assert.That(nodeMap[SCENARIO_04_ID].Status, Is.EqualTo(StageStatus.Locked));
            Assert.That(nodeMap[STAGE_04_ID].Status, Is.EqualTo(StageStatus.Locked));
            Assert.That(nodeMap[TUTORIAL_2_ID].Status, Is.EqualTo(StageStatus.Locked));
            Assert.That(nodeMap[SCENARIO_05_ID].Status, Is.EqualTo(StageStatus.Locked));
        }

        /// <summary>
        ///     lockPolicy が null（Release構成）のとき、scenario_stage_02 が通常通り解放され stage_02 は未解放のままであることを確認します。
        /// </summary>
        [Test]
        public void CompleteStage_WithoutPolicy_FollowsNormalSequentialUnlock()
        {
            StageTree tree = CreateMasterLikeTree(out Dictionary<int, StageNode> nodeMap);
            StageProgressService service = new StageProgressService(tree);

            service.CompleteStage(new StageId(STAGE_01_ID));

            Assert.That(nodeMap[SCENARIO_02_ID].Status, Is.EqualTo(StageStatus.Unlocked));
            Assert.That(nodeMap[STAGE_02_ID].Status, Is.EqualTo(StageStatus.Locked));
        }

        /// <summary>
        ///     stage_01 → stage_02 → stage_03 → scenario_stage_02 → stage_04 の構成で、
        ///     先頭3バトルが順に解放され stage_03 クリア後に scenario_stage_02 以降が Locked のままであることを確認します。
        /// </summary>
        [Test]
        public void CompleteStage_DemoFrontChain_UnlocksStagesSequentiallyAndStopsBeforeScenario02()
        {
            StageNode[] nodes =
            {
                CreateBattleNode(STAGE_01_ID, StageStatus.Unlocked),
                CreateBattleNode(STAGE_02_ID, StageStatus.Locked),
                CreateBattleNode(STAGE_03_ID, StageStatus.Locked),
                CreateScenarioNode(SCENARIO_02_ID, StageStatus.Locked),
                CreateBattleNode(STAGE_04_ID, StageStatus.Locked),
            };

            Dictionary<int, StageNode> nodeMap = new Dictionary<int, StageNode>(nodes.Length);
            for (int i = 0; i < nodes.Length; i++)
            {
                nodeMap.Add(nodes[i].Id.Value, nodes[i]);
            }

            StageNodeConnection[] connections =
            {
                new StageNodeConnection(new StageId(STAGE_01_ID), new StageId(STAGE_02_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(STAGE_02_ID), new StageId(STAGE_03_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(STAGE_03_ID), new StageId(SCENARIO_02_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(SCENARIO_02_ID), new StageId(STAGE_04_ID), StageAdvanceMode.ManualSelection),
            };

            StageTree tree = new StageTree(nodes, connections);
            StageProgressService service = new StageProgressService(tree, CreateDemoPolicy());

            service.CompleteStage(new StageId(STAGE_01_ID));
            Assert.That(nodeMap[STAGE_02_ID].Status, Is.EqualTo(StageStatus.Unlocked));
            Assert.That(nodeMap[STAGE_03_ID].Status, Is.EqualTo(StageStatus.Locked));

            service.CompleteStage(new StageId(STAGE_02_ID));
            Assert.That(nodeMap[STAGE_03_ID].Status, Is.EqualTo(StageStatus.Unlocked));
            Assert.That(nodeMap[SCENARIO_02_ID].Status, Is.EqualTo(StageStatus.Locked));

            service.CompleteStage(new StageId(STAGE_03_ID));
            Assert.That(nodeMap[STAGE_03_ID].Status, Is.EqualTo(StageStatus.Cleared));
            Assert.That(nodeMap[SCENARIO_02_ID].Status, Is.EqualTo(StageStatus.Locked));
            Assert.That(nodeMap[STAGE_04_ID].Status, Is.EqualTo(StageStatus.Locked));
        }

        private const int STAGE_01_ID = 1;
        private const int SCENARIO_02_ID = 2;
        private const int STAGE_02_ID = 3;
        private const int SCENARIO_03_ID = 4;
        private const int STAGE_03_ID = 5;
        private const int SCENARIO_04_ID = 6;
        private const int STAGE_04_ID = 7;
        private const int TUTORIAL_2_ID = 8;
        private const int SCENARIO_05_ID = 9;

        /// <summary>
        ///     Master 構成相当の連続グラフを作成します。
        /// </summary>
        private static StageTree CreateMasterLikeTree(out Dictionary<int, StageNode> nodeMap)
        {
            StageNode[] nodes =
            {
                CreateBattleNode(STAGE_01_ID, StageStatus.Unlocked),
                CreateScenarioNode(SCENARIO_02_ID, StageStatus.Locked),
                CreateBattleNode(STAGE_02_ID, StageStatus.Locked),
                CreateScenarioNode(SCENARIO_03_ID, StageStatus.Locked),
                CreateBattleNode(STAGE_03_ID, StageStatus.Locked),
                CreateScenarioNode(SCENARIO_04_ID, StageStatus.Locked),
                CreateBattleNode(STAGE_04_ID, StageStatus.Locked),
                CreateBattleNode(TUTORIAL_2_ID, StageStatus.Locked),
                CreateScenarioNode(SCENARIO_05_ID, StageStatus.Locked),
            };

            nodeMap = new Dictionary<int, StageNode>(nodes.Length);
            for (int i = 0; i < nodes.Length; i++)
            {
                nodeMap.Add(nodes[i].Id.Value, nodes[i]);
            }

            StageNodeConnection[] connections =
            {
                new StageNodeConnection(new StageId(STAGE_01_ID), new StageId(SCENARIO_02_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(SCENARIO_02_ID), new StageId(STAGE_02_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(STAGE_02_ID), new StageId(SCENARIO_03_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(SCENARIO_03_ID), new StageId(STAGE_03_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(STAGE_03_ID), new StageId(SCENARIO_04_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(SCENARIO_04_ID), new StageId(STAGE_04_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(STAGE_04_ID), new StageId(TUTORIAL_2_ID), StageAdvanceMode.ManualSelection),
                new StageNodeConnection(new StageId(TUTORIAL_2_ID), new StageId(SCENARIO_05_ID), StageAdvanceMode.ManualSelection),
            };

            return new StageTree(nodes, connections);
        }

        private static StageNode CreateBattleNode(int id, StageStatus status)
        {
            return new StageNode(
                new BattleStageDefinition(
                    new StageId(id),
                    $"Battle_{id}",
                    "Flavor",
                    StageReward.Empty,
                    StageReward.Empty,
                    "InGame",
                    "Stage_01",
                    new MissionId(1),
                    false,
                    new EnemyWaveDefinitionId(1)),
                status);
        }

        private static StageNode CreateScenarioNode(int id, StageStatus status)
        {
            return new StageNode(
                new ScenarioStageDefinition(
                    new StageId(id),
                    $"Scenario_{id}",
                    "Flavor",
                    StageReward.Empty,
                    StageReward.Empty,
                    "Scenario",
                    $"ep_{id}"),
                status);
        }

        private static IStageLockPolicy CreateDemoPolicy()
        {
            return new AllowedListStageLockPolicy(new[] { STAGE_01_ID, STAGE_02_ID, STAGE_03_ID });
        }

        private sealed class AllowedListStageLockPolicy : IStageLockPolicy
        {
            public AllowedListStageLockPolicy(IEnumerable<int> allowedIds)
            {
                _allowedIds = new HashSet<int>(allowedIds);
            }

            public bool IsStageLocked(StageId stageId)
            {
                return !_allowedIds.Contains(stageId.Value);
            }

            private readonly HashSet<int> _allowedIds;
        }
    }
}
