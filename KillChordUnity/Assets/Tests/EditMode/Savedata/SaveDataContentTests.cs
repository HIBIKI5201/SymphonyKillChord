using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using NUnit.Framework;
using UnityEngine;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     保存用の型とセーブデータの変換と、旧形式のポイントの移行を検証します（#3159）。
    /// </summary>
    public sealed class SaveDataContentTests
    {
        /// <summary>
        ///     移行フラグの無い旧形式を読むと、ポイントがリソースの所持数へ引き継がれることを確認します。
        /// </summary>
        [Test]
        public void Load_LegacyJson_MovesPointsToInventory()
        {
            SaveData saveData = Load(new SaveDataContent(), LEGACY_JSON).Data;

            Assert.That(GetSkillLevelupPoint(saveData), Is.EqualTo(7));
            Assert.That(GetResearchPoint(saveData), Is.EqualTo(12));
            Assert.That(saveData.SkillBuild.SkillLevelupPoint, Is.EqualTo(0));
            Assert.That(saveData.SkillUnlock.ResearchPoint, Is.EqualTo(0));
            Assert.That(saveData.SkillUnlock.UnlockedSkillIds, Is.EqualTo(new[] { 101, 102 }));
        }

        /// <summary>
        ///     すでに所持数の記録がある旧形式では、旧ポイントが所持数へ足されることを確認します。
        /// </summary>
        [Test]
        public void Load_NotMigratedJsonWithInventory_AddsPoints()
        {
            string json = "{\"_skillUnlock\":{\"_researchPoint\":5},\"_resourceInventory\":{\"_entries\":[{\"_resourceId\":"
                + GameResourceIds.ResearchPoint.Value
                + ",\"_amount\":3}]},\"_isLegacyPointMigrated\":false}";

            SaveData saveData = Load(new SaveDataContent(), json).Data;

            Assert.That(GetResearchPoint(saveData), Is.EqualTo(8));
        }

        /// <summary>
        ///     移行した内容を保存して読み直しても、ポイントが二重に足されないことを確認します。
        /// </summary>
        [Test]
        public void SaveAndLoad_AfterMigration_KeepsPoints()
        {
            SaveDataContent content = Load(new SaveDataContent(), LEGACY_JSON);
            string savedJson = JsonUtility.ToJson(content);

            SaveData reloaded = Load(new SaveDataContent(), savedJson).Data;

            Assert.That(savedJson, Does.Contain("\"_isLegacyPointMigrated\":true"));
            Assert.That(GetSkillLevelupPoint(reloaded), Is.EqualTo(7));
            Assert.That(GetResearchPoint(reloaded), Is.EqualTo(12));
        }

        /// <summary>
        ///     移行済みの印がある内容では、残っている旧ポイントを足さないことを確認します。
        /// </summary>
        [Test]
        public void Load_MigratedJson_IgnoresLegacyPoints()
        {
            SaveData saveData = Load(
                new SaveDataContent(),
                "{\"_skillUnlock\":{\"_researchPoint\":5},\"_isLegacyPointMigrated\":true}").Data;

            Assert.That(GetResearchPoint(saveData), Is.EqualTo(0));
        }

        /// <summary>
        ///     破損して負になった旧ポイントは、0として扱うことを確認します。
        /// </summary>
        [Test]
        public void Load_NegativeLegacyPoint_IsTreatedAsZero()
        {
            SaveData saveData = Load(
                new SaveDataContent(),
                "{\"_skillUnlock\":{\"_researchPoint\":-5},\"_skillBuild\":{\"_skillLevelupPoint\":-1}}").Data;

            Assert.That(GetResearchPoint(saveData), Is.EqualTo(0));
            Assert.That(GetSkillLevelupPoint(saveData), Is.EqualTo(0));
        }

        /// <summary>
        ///     セーブデータへの変更が保存内容に入り、読み直しても同じインスタンスで見えることを確認します。
        /// </summary>
        [Test]
        public void SaveAndReload_KeepsInstanceAndChanges()
        {
            SaveDataContent content = Load(new SaveDataContent(), LEGACY_JSON);
            SaveData saveData = content.Data;
            saveData.ResourceInventory.SetAmount(GameResourceIds.ResearchPoint, 40);
            string savedJson = JsonUtility.ToJson(content);
            saveData.ResourceInventory.SetAmount(GameResourceIds.ResearchPoint, 1);

            Load(content, savedJson);

            Assert.That(content.Data, Is.SameAs(saveData));
            Assert.That(GetResearchPoint(saveData), Is.EqualTo(40));
        }

        /// <summary>
        ///     保存用の型が、配布済みのセーブデータと同じファイル名とキーを使うことを確認します。
        /// </summary>
        [Test]
        public void StorageNames_SaveDataContent_KeepsPreviousNames()
        {
            Assert.That(SaveDataStorageNames.GetFileName(typeof(SaveDataContent)), Is.EqualTo("SaveData"));
            Assert.That(
                SaveDataStorageNames.GetLegacyKey(typeof(SaveDataContent)),
                Is.EqualTo("KillChord.Runtime.Domain.Persistent.Savedata.SaveData"));
            Assert.That(SaveDataStorageNames.GetFileName(typeof(PlaySessionData)), Is.EqualTo(nameof(PlaySessionData)));
            Assert.That(
                SaveDataStorageNames.GetLegacyKey(typeof(PlaySessionData)),
                Is.EqualTo(typeof(PlaySessionData).FullName));
        }

        private const string LEGACY_JSON =
            "{\"SaveDate\":\"2026-10-01T00:00:00.0000000+09:00\","
            + "\"_skillUnlock\":{\"_researchPoint\":12,\"_unlockedSkillNodeIds\":[],\"_unlockedSkillIds\":[101,102]},"
            + "\"_skillBuild\":{\"_equipmentSkillIDs\":[],\"_skillLevelupPoint\":7,\"_skillLevels\":[]}}";

        /// <summary>
        ///     Manuscript と同じく、既定値で上書きしてから保存内容で上書きします。
        /// </summary>
        private static SaveDataContent Load(SaveDataContent content, string json)
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SaveDataContent()), content);
            JsonUtility.FromJsonOverwrite(json, content);
            return content;
        }

        /// <summary>
        ///     研究ポイントの所持数を取得します。
        /// </summary>
        private static int GetResearchPoint(SaveData saveData)
        {
            return saveData.ResourceInventory.GetAmount(GameResourceIds.ResearchPoint);
        }

        /// <summary>
        ///     改造ポイントの所持数を取得します。
        /// </summary>
        private static int GetSkillLevelupPoint(SaveData saveData)
        {
            return saveData.ResourceInventory.GetAmount(GameResourceIds.SkillLevelupPoint);
        }
    }
}
