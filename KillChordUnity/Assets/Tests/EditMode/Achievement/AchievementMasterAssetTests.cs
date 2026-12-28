using KillChord.Runtime.Domain.Persistent.Achievement;
using KillChord.Runtime.InfraStructure.Persistent.Achievement;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace KillChord.Tests.EditMode.Achievement
{
    /// <summary>
    ///     実績のマスターデータの内容のテスト。
    /// </summary>
    public sealed class AchievementMasterAssetTests
    {
        /// <summary>
        ///     15件の実績が、重複しないIDで読み込めることを確認する。
        /// </summary>
        [Test]
        public void CreateDefinitions_ReturnsAllAchievements()
        {
            AchievementMasterAsset master = AssetDatabase.LoadAssetAtPath<AchievementMasterAsset>(MASTER_PATH);
            Assert.That(master, Is.Not.Null);

            IReadOnlyList<AchievementDefinition> definitions = master.CreateDefinitions();
            Assert.That(definitions, Has.Count.EqualTo(15));
            Assert.That(definitions.Select(definition => definition.Id.Value), Is.Unique);
            Assert.That(
                definitions.Where(definition => definition.ConditionKind == AchievementConditionKind.StageClear),
                Has.All.Property(nameof(AchievementDefinition.StageId)).Not.Zero);
        }

        private const string MASTER_PATH = "Assets/Level/Data/Master/Persistent/AchievementMasterAsset.asset";
    }
}
