using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using NUnit.Framework;
using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.TestTools;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     クリア結果IDによる二重適用防止と、保存失敗時の巻き戻しを検証します（#2919 C06）。
    /// </summary>
    public sealed class StageProgressSaveDataServiceTests
    {
        /// <summary>
        ///     同じクリア結果IDを再送しても、報酬と進行は一度だけ反映されることを確認します。
        /// </summary>
        [Test]
        public async Task SaveClearAsync_SameId_AppliesOnce()
        {
            InMemorySaveDataStore store = new();
            StageProgressSaveDataService service = new(store);
            ClearResultId clearResultId = ClearResultId.Create();

            bool first = await SaveBattleClearAsync(service, clearResultId);
            bool second = await SaveBattleClearAsync(service, clearResultId);

            Assert.That(first, Is.True);
            Assert.That(second, Is.False);
            Assert.That(store.SaveCount, Is.EqualTo(1));
            Assert.That(GetResearchPoint(store), Is.EqualTo(FIRST_CLEAR_AMOUNT + CLEAR_AMOUNT));
        }

        /// <summary>
        ///     同じクリア結果IDで同時に呼び出しても、報酬は一度だけ付与されることを確認します。
        /// </summary>
        [Test]
        public async Task SaveClearAsync_ConcurrentSameId_AppliesOnce()
        {
            InMemorySaveDataStore store = new();
            StageProgressSaveDataService service = new(store);
            ClearResultId clearResultId = ClearResultId.Create();

            Task<bool> first = SaveBattleClearAsync(service, clearResultId).AsTask();
            Task<bool> second = SaveBattleClearAsync(service, clearResultId).AsTask();
            bool[] results = await Task.WhenAll(first, second);

            Assert.That(Array.FindAll(results, result => result).Length, Is.EqualTo(1));
            Assert.That(GetResearchPoint(store), Is.EqualTo(FIRST_CLEAR_AMOUNT + CLEAR_AMOUNT));
        }

        /// <summary>
        ///     別のクリア結果ID（周回）では、成功報酬だけが毎回付与されることを確認します。
        /// </summary>
        [Test]
        public async Task SaveClearAsync_DifferentIds_GrantsClearRewardEachTime()
        {
            InMemorySaveDataStore store = new();
            StageProgressSaveDataService service = new(store);

            await SaveBattleClearAsync(service, ClearResultId.Create());
            bool second = await SaveBattleClearAsync(service, ClearResultId.Create());

            Assert.That(second, Is.True);
            Assert.That(GetResearchPoint(store), Is.EqualTo(FIRST_CLEAR_AMOUNT + CLEAR_AMOUNT * 2));
        }

        /// <summary>
        ///     保存に失敗したら進行・報酬・反映済みIDが戻り、同じIDで再送すると反映されることを確認します。
        /// </summary>
        [Test]
        public async Task SaveClearAsync_SaveFails_RollsBackAndRetrySucceeds()
        {
            InMemorySaveDataStore store = new();
            StageProgressSaveDataService service = new(store);
            ClearResultId clearResultId = ClearResultId.Create();
            store.FailNextSave();

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("保存に失敗しました"));
            Exception failure = await CatchAsync(() => SaveBattleClearAsync(service, clearResultId));
            Assert.That(failure, Is.InstanceOf<IOException>());

            Assert.That(store.Current.StageProgress.IsStageCleared(STAGE_ID), Is.False);
            Assert.That(store.Current.StageProgress.HasAppliedClearResult(clearResultId), Is.False);
            Assert.That(GetResearchPoint(store), Is.EqualTo(0));

            bool retried = await SaveBattleClearAsync(service, clearResultId);

            Assert.That(retried, Is.True);
            Assert.That(GetResearchPoint(store), Is.EqualTo(FIRST_CLEAR_AMOUNT + CLEAR_AMOUNT));
        }

        /// <summary>
        ///     保存し直したセーブを読み込み直しても、反映済みのクリア結果は無視されることを確認します。
        /// </summary>
        [Test]
        public async Task SaveClearAsync_AfterReload_IgnoresAppliedId()
        {
            InMemorySaveDataStore store = new();
            StageProgressSaveDataService service = new(store);
            ClearResultId clearResultId = ClearResultId.Create();
            await SaveBattleClearAsync(service, clearResultId);

            // JSON を経由して読み込み直した状態を再現する。
            SaveData reloaded = new();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(store.Current), reloaded);

            Assert.That(reloaded.StageProgress.HasAppliedClearResult(clearResultId), Is.True);
        }

        /// <summary>
        ///     未初期化のクリア結果IDは受け付けないことを確認します。
        /// </summary>
        [Test]
        public async Task SaveClearAsync_EmptyId_Throws()
        {
            StageProgressSaveDataService service = new(new InMemorySaveDataStore());

            Exception failure = await CatchAsync(() => SaveBattleClearAsync(service, default));
            Assert.That(failure, Is.InstanceOf<ArgumentException>());
        }

        private const int STAGE_ID = 1001;
        private const int FIRST_CLEAR_AMOUNT = 5;
        private const int CLEAR_AMOUNT = 2;

        /// <summary>
        ///     ミッション評価なしの戦闘クリアを保存します。
        /// </summary>
        /// <param name="service"> 保存するサービス。 </param>
        /// <param name="clearResultId"> クリア結果ID。 </param>
        /// <returns> 保存した場合はtrue。 </returns>
        private static ValueTask<bool> SaveBattleClearAsync(
            StageProgressSaveDataService service,
            ClearResultId clearResultId)
        {
            return service.SaveClearAsync(
                clearResultId,
                new StageId(STAGE_ID),
                CreateReward(FIRST_CLEAR_AMOUNT),
                CreateReward(CLEAR_AMOUNT),
                new MissionEvaluationResult(Array.Empty<MissionEvaluationProgress>()),
                false);
        }

        /// <summary>
        ///     保存を待ち、投げられた例外を返します。
        ///     <para> Assert.ThrowsAsync は同期で待つため、Unity のメインスレッドで止まらないよう await で受け取る。 </para>
        /// </summary>
        /// <param name="save"> 実行する保存。 </param>
        /// <returns> 投げられた例外。投げられなかった場合はnull。 </returns>
        private static async Task<Exception> CatchAsync(Func<ValueTask<bool>> save)
        {
            try
            {
                await save();
                return null;
            }
            catch (Exception exception)
            {
                return exception;
            }
        }

        /// <summary>
        ///     研究ポイントだけの報酬を作ります。
        /// </summary>
        /// <param name="amount"> 研究ポイントの量。 </param>
        /// <returns> 報酬。 </returns>
        private static StageReward CreateReward(int amount)
        {
            return new StageReward(new[] { new GameResourceAmount(GameResourceIds.ResearchPoint, amount) });
        }

        /// <summary>
        ///     現在の研究ポイントを取得します。
        /// </summary>
        /// <param name="store"> セーブデータの保存窓口。 </param>
        /// <returns> 研究ポイント。 </returns>
        private static int GetResearchPoint(InMemorySaveDataStore store)
        {
            return store.Current.ResourceInventory.GetAmount(GameResourceIds.ResearchPoint);
        }
    }
}
