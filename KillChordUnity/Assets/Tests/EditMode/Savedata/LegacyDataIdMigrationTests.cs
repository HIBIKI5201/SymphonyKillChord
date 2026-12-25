using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.Utility.Identity;
using NUnit.Framework;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     旧IDの移行で、スキルノードの強化回数が保たれることを検証します（#3197）。
    /// </summary>
    public sealed class LegacyDataIdMigrationTests
    {
        /// <summary>
        ///     統一IDだけのセーブでは、重複したノードIDを残し、変更なしと判定することを確認します。
        /// </summary>
        [Test]
        public void TryMigrate_CurrentNodeIdsWithDuplicates_KeepsAll()
        {
            int nodeId = DataIDHasher.Compute(NODE_CATEGORY, "node_n133");
            SaveData saveData = new();
            saveData.SkillUnlock.SetUnlockedSkillNodeIds(new[] { nodeId, nodeId, nodeId });

            bool isChanged = LegacyDataIdMigration.TryMigrate(saveData);

            Assert.That(isChanged, Is.False);
            Assert.That(saveData.SkillUnlock.UnlockedSkillNodeIds, Is.EqualTo(new[] { nodeId, nodeId, nodeId }));
        }

        /// <summary>
        ///     旧IDのセーブでは、重複の数を保ったまま統一IDへ変換することを確認します。
        /// </summary>
        [Test]
        public void TryMigrate_LegacyNodeIdsWithDuplicates_KeepsCount()
        {
            int firstNodeId = DataIDHasher.Compute(NODE_CATEGORY, "node_n1");
            int secondNodeId = DataIDHasher.Compute(NODE_CATEGORY, "node_n133");
            SaveData saveData = new();
            saveData.SkillUnlock.SetUnlockedSkillNodeIds(new[] { 1, 133, 133 });

            bool isChanged = LegacyDataIdMigration.TryMigrate(saveData);

            Assert.That(isChanged, Is.True);
            Assert.That(
                saveData.SkillUnlock.UnlockedSkillNodeIds,
                Is.EqualTo(new[] { firstNodeId, secondNodeId, secondNodeId }));
        }

        /// <summary>
        ///     解放済みスキルと装備スキルでは、これまでどおり重複を取り除くことを確認します。
        /// </summary>
        [Test]
        public void TryMigrate_DuplicatedSkillIds_RemovesDuplicates()
        {
            int skillId = DataIDHasher.Compute(SKILL_CATEGORY, "skill_01");
            SaveData saveData = new();
            saveData.SkillUnlock.SetUnlockedSkillIds(new[] { 1, skillId });
            saveData.SkillBuild.SetEquipmentSkillIDs(new List<int> { 1, skillId });

            bool isChanged = LegacyDataIdMigration.TryMigrate(saveData);

            Assert.That(isChanged, Is.True);
            Assert.That(saveData.SkillUnlock.UnlockedSkillIds, Is.EqualTo(new[] { skillId }));
            Assert.That(saveData.SkillBuild.EquipmentSkillIDs, Is.EqualTo(new[] { skillId }));
        }

        private const string NODE_CATEGORY = "SkillNode";
        private const string SKILL_CATEGORY = "Skill";
    }
}
