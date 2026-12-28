using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Tests.EditMode.Savedata;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Achievement
{
    /// <summary>
    ///     実績の進み具合の記録・保存・評価・送信のテスト。
    /// </summary>
    public sealed class AchievementProgressServiceTests
    {
        /// <summary>
        ///     累計は目標値で止まり、解除した実績は1回だけ返ることを確認する。
        /// </summary>
        [Test]
        public void AddCount_ReachesTarget_UnlocksOnlyOnce()
        {
            AchievementProgressService service = CreateService(
                new InMemoryAchievementProgressStore(),
                CreateDefinition("ACH_A", AchievementConditionKind.EnemyDefeatCount, targetCount: 3));

            Assert.That(service.AddCount(AchievementConditionKind.EnemyDefeatCount, 2), Is.Empty);
            Assert.That(service.AddCount(AchievementConditionKind.EnemyDefeatCount, int.MaxValue), Has.Count.EqualTo(1));
            Assert.That(service.AddCount(AchievementConditionKind.EnemyDefeatCount, 1), Is.Empty);
            Assert.That(service.Progresses[0].CurrentCount, Is.EqualTo(3));
            Assert.That(service.UnlockedCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     最大値の記録は、小さい値で下がらず、別の条件の実績を変えないことを確認する。
        /// </summary>
        [Test]
        public void RecordValue_KeepsMaximum_AndIgnoresOtherConditions()
        {
            AchievementProgressService service = CreateService(
                new InMemoryAchievementProgressStore(),
                CreateDefinition("ACH_A", AchievementConditionKind.MaxCombo, targetCount: 20),
                CreateDefinition("ACH_B", AchievementConditionKind.JustDodgeCount, targetCount: 50));

            service.RecordValue(AchievementConditionKind.MaxCombo, 12);
            service.RecordValue(AchievementConditionKind.MaxCombo, 5);

            Assert.That(service.Progresses[0].CurrentCount, Is.EqualTo(12));
            Assert.That(service.Progresses[1].CurrentCount, Is.Zero);
        }

        /// <summary>
        ///     保存に失敗した変更が残り、次の保存で書き込まれることを確認する。
        /// </summary>
        [Test]
        public async Task SaveIfChangedAsync_AfterFailure_RetriesOnNextSave()
        {
            InMemoryAchievementProgressStore store = new();
            AchievementProgressService service = CreateService(
                store, CreateDefinition("ACH_A", AchievementConditionKind.JustDodgeCount, targetCount: 1));
            service.AddCount(AchievementConditionKind.JustDodgeCount, 1);
            store.FailNextSave();

            bool isFailed = false;
            try
            {
                await service.SaveIfChangedAsync();
            }
            catch (IOException)
            {
                isFailed = true;
            }

            Assert.That(isFailed, Is.True);
            Assert.That(await service.SaveIfChangedAsync(), Is.True);
            Assert.That(await service.SaveIfChangedAsync(), Is.False);
            Assert.That(store.SaveCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     保存した進み具合が、読み直した後も同じであることを確認する。
        /// </summary>
        [Test]
        public async Task LoadAsync_RestoresSavedProgress()
        {
            InMemoryAchievementProgressStore store = new();
            AchievementDefinition[] definitions =
            {
                CreateDefinition("ACH_A", AchievementConditionKind.JustDodgeCount, targetCount: 1),
                CreateDefinition("ACH_B", AchievementConditionKind.JustDodgeCount, targetCount: 50),
            };
            AchievementProgressService service = CreateService(store, definitions);
            service.AddCount(AchievementConditionKind.JustDodgeCount, 7);
            service.MarkSynced(service.Progresses[0]);
            await service.SaveIfChangedAsync();

            AchievementProgressService reloaded = CreateService(store, definitions);

            Assert.That(reloaded.Progresses[0].IsUnlocked, Is.True);
            Assert.That(reloaded.Progresses[0].IsSyncedToPlatform, Is.True);
            Assert.That(reloaded.Progresses[1].CurrentCount, Is.EqualTo(7));
            Assert.That(reloaded.Progresses[1].IsUnlocked, Is.False);
        }

        /// <summary>
        ///     セーブデータから求める4種類の条件が、達成済みの内容で解除されることを確認する。
        /// </summary>
        [Test]
        public async Task Evaluate_SaveDataConditions_UnlocksAchieved()
        {
            InMemorySaveDataStore saveDataStore = new();
            SaveData saveData = saveDataStore.Current;
            saveData.StageProgress.RecordClear(101, new[] { "a", "b", "c" });
            saveData.StageProgress.RecordClear(102, new[] { "a" });
            saveData.SkillBuild.SetSkillLevel(1, 10);
            saveData.SkillUnlock.SetUnlockedSkillNodeIds(new[] { 1, 2, 2, 2 });
            AchievementProgressService service = CreateService(
                new InMemoryAchievementProgressStore(),
                CreateDefinition("ACH_CLEARED", AchievementConditionKind.StageClear, stageId: 101),
                CreateDefinition("ACH_NOT_CLEARED", AchievementConditionKind.StageClear, stageId: 103),
                CreateDefinition("ACH_S", AchievementConditionKind.SRankStageCount, targetCount: 2),
                CreateDefinition("ACH_LV", AchievementConditionKind.HighestSkillLevel, targetCount: 10),
                CreateDefinition("ACH_NODE", AchievementConditionKind.UnlockedSkillNodeCount, targetCount: 3));
            EvaluateAchievementUseCase useCase = new(service, saveDataStore);

            IReadOnlyList<AchievementProgressEntity> unlocked = await useCase.ExecuteAsync();

            Assert.That(unlocked, Is.EquivalentTo(new[] { service.Progresses[0], service.Progresses[3] }));
            Assert.That(service.Progresses[2].CurrentCount, Is.EqualTo(1));
            Assert.That(service.Progresses[4].CurrentCount, Is.EqualTo(2));
            Assert.That(await useCase.ExecuteAsync(), Is.Empty);
        }

        /// <summary>
        ///     送信に失敗した実績だけが未送信で残り、次の送信で送られることを確認する。
        /// </summary>
        [Test]
        public async Task Sync_ResendsOnlyFailedAchievement()
        {
            AchievementProgressService service = CreateService(
                new InMemoryAchievementProgressStore(),
                CreateDefinition("ACH_A", AchievementConditionKind.JustDodgeCount),
                CreateDefinition("ACH_B", AchievementConditionKind.JustDodgeCount),
                CreateDefinition("ACH_LOCKED", AchievementConditionKind.MaxCombo));
            service.AddCount(AchievementConditionKind.JustDodgeCount, 1);
            StubPlatformGateway gateway = new() { FailingId = "ACH_B" };
            SyncAchievementUseCase useCase = new(service, gateway);

            Assert.That(await useCase.ExecuteAsync(), Is.EqualTo(1));
            gateway.FailingId = null;
            Assert.That(await useCase.ExecuteAsync(), Is.EqualTo(1));
            Assert.That(await useCase.ExecuteAsync(), Is.Zero);
            Assert.That(gateway.SentIds, Is.EqualTo(new[] { "ACH_A", "ACH_B", "ACH_B" }));
        }

        /// <summary>
        ///     同じ実績IDの定義を受け付けないことを確認する。
        /// </summary>
        [Test]
        public void Constructor_DuplicatedId_Throws()
        {
            AchievementDefinition definition = CreateDefinition("ACH_A", AchievementConditionKind.MaxCombo);

            Assert.That(
                () => new AchievementProgressService(
                    new[] { definition, definition }, new InMemoryAchievementProgressStore()),
                Throws.TypeOf<ArgumentException>());
        }

        /// <summary>
        ///     保存データを読み込んだサービスを作る。
        /// </summary>
        /// <param name="store"> 保存先。 </param>
        /// <param name="definitions"> 実績の定義。 </param>
        /// <returns> 読み込み済みのサービス。 </returns>
        private static AchievementProgressService CreateService(
            InMemoryAchievementProgressStore store,
            params AchievementDefinition[] definitions)
        {
            AchievementProgressService service = new(definitions, store);
            service.LoadAsync().GetAwaiter().GetResult();
            return service;
        }

        /// <summary>
        ///     テスト用の定義を作る。
        /// </summary>
        /// <param name="id"> 実績ID。 </param>
        /// <param name="conditionKind"> 条件に使う値の種類。 </param>
        /// <param name="targetCount"> 目標値。 </param>
        /// <param name="stageId"> 対象のステージID。 </param>
        /// <returns> 実績の定義。 </returns>
        private static AchievementDefinition CreateDefinition(
            string id,
            AchievementConditionKind conditionKind,
            int targetCount = 1,
            int stageId = 0)
        {
            return new AchievementDefinition(
                new AchievementId(id), AchievementCategory.Story, id, id, conditionKind, stageId, targetCount, false, false);
        }

        /// <summary>
        ///     送った実績IDを記録し、指定したIDの送信だけを失敗させる送信先。
        /// </summary>
        private sealed class StubPlatformGateway : IAchievementPlatformGateway
        {
            /// <summary> 送信に失敗させる実績ID。 </summary>
            public string FailingId { get; set; }

            /// <summary> 送信を試みた実績ID。 </summary>
            public List<string> SentIds { get; } = new();

            /// <summary> 常に送信できる。 </summary>
            public bool IsAvailable => true;

            /// <summary>
            ///     送信を記録し、結果を返す。
            /// </summary>
            /// <param name="achievementId"> 実績ID。 </param>
            /// <param name="cancellationToken"> キャンセルトークン。 </param>
            /// <returns> 成功した場合はtrue。 </returns>
            public ValueTask<bool> UnlockAsync(
                AchievementId achievementId,
                CancellationToken cancellationToken = default)
            {
                SentIds.Add(achievementId.Value);
                return new ValueTask<bool>(achievementId.Value != FailingId);
            }
        }
    }
}
