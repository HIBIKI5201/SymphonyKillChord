using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.Utility.Diagnostics;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Runtime.Application.Persistent.Savedata
{
    /// <summary>
    ///     ステージ進行状況の保存と読み込みを行うサービス。
    ///     <para>
    ///         クリア結果は <see cref="ClearResultId"/> ごとに一度だけ反映する。
    ///         進行の更新・報酬の付与・反映済みIDの記録は、1回の保存でまとめて反映する。
    ///     </para>
    /// </summary>
    public class StageProgressSaveDataService
    {
        /// <summary>
        ///     保存の窓口を受け取って初期化する。
        /// </summary>
        /// <param name="saveDataStore"> セーブデータの保存窓口。 </param>
        /// <exception cref="ArgumentNullException"> <paramref name="saveDataStore"/> がnullの場合。 </exception>
        public StageProgressSaveDataService(ISaveDataStore saveDataStore)
        {
            _saveDataStore = saveDataStore ?? throw new ArgumentNullException(nameof(saveDataStore));
        }

        /// <summary>
        ///     ステージクリア結果を保存する。
        /// </summary>
        /// <param name="clearResultId"> 今回のクリア結果ID。同じIDの再送は無視する。 </param>
        /// <param name="stageId"> クリアしたステージId。 </param>
        /// <param name="firstClearReward"> 初回クリア時にのみ付与する報酬。 </param>
        /// <param name="clearReward"> クリアするたびに付与する成功報酬。 </param>
        /// <param name="result"> 今回のサブミッション評価結果。 </param>
        /// <param name="isTutorial"> チュートリアルステージの場合はtrueです。 </param>
        /// <returns> セーブ内容が変化した場合はtrue。反映済みのクリア結果IDの場合はfalse。 </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="result"/> がnullの場合。 </exception>
        /// <exception cref="ArgumentException"> <paramref name="clearResultId"/> が未初期化の場合。 </exception>
        public ValueTask<bool> SaveClearAsync(
            ClearResultId clearResultId,
            StageId stageId,
            StageReward firstClearReward,
            StageReward clearReward,
            MissionEvaluationResult result,
            bool isTutorial)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            List<string> achievedEvaluationIds = BuildAchievedEvaluationIds(result);
            return SaveClearCoreAsync(
                clearResultId,
                stageId,
                firstClearReward,
                clearReward,
                saveData =>
                {
                    bool stageProgressChanged =
                        saveData.StageProgress.RecordClear(stageId.Value, achievedEvaluationIds);
                    bool tutorialChanged = isTutorial && saveData.Tutorial.CompleteBattle();
                    return stageProgressChanged || tutorialChanged;
                });
        }

        /// <summary>
        ///     ミッション評価を持たないステージのクリア結果を保存する。
        /// </summary>
        /// <param name="clearResultId"> 今回のクリア結果ID。同じIDの再送は無視する。 </param>
        /// <param name="stageId"> クリアしたステージID。 </param>
        /// <param name="firstClearReward"> 初回クリア時にのみ付与する報酬。 </param>
        /// <param name="clearReward"> クリアするたびに付与する成功報酬。 </param>
        /// <param name="completesOpeningScenario"> オープニングチュートリアルを完了する場合はtrueです。 </param>
        /// <returns> セーブ内容が変化した場合はtrue。反映済みのクリア結果IDの場合はfalse。 </returns>
        /// <exception cref="ArgumentException"> <paramref name="clearResultId"/> が未初期化の場合。 </exception>
        public ValueTask<bool> SaveClearAsync(
            ClearResultId clearResultId,
            StageId stageId,
            StageReward firstClearReward,
            StageReward clearReward,
            bool completesOpeningScenario)
        {
            return SaveClearCoreAsync(
                clearResultId,
                stageId,
                firstClearReward,
                clearReward,
                saveData =>
                {
                    bool stageProgressChanged =
                        saveData.StageProgress.RecordClear(stageId.Value, Array.Empty<string>());
                    bool tutorialChanged = completesOpeningScenario
                        && saveData.Tutorial.Phase == TutorialPhase.NotStarted
                        && saveData.Tutorial.CompleteOpeningScenario();
                    return stageProgressChanged || tutorialChanged;
                });
        }

        /// <summary>
        ///     保存済みのステージ進行状況を読み込む。
        ///     現時点では呼び出し元を作成しない。
        /// </summary>
        public async ValueTask<StageProgressData> LoadAsync()
        {
            SaveData saveData = await _saveDataStore.LoadAsync();
            return saveData.StageProgress;
        }

        private readonly ISaveDataStore _saveDataStore;

        /// <summary>
        ///     クリア結果IDの確認、進行の記録、報酬の付与、反映済みIDの記録を1回の保存で行う。
        ///     初回クリア時は初回クリア報酬と成功報酬の両方、2回目以降は成功報酬のみを付与する。
        /// </summary>
        /// <param name="clearResultId"> 今回のクリア結果ID。 </param>
        /// <param name="stageId"> クリアしたステージID。 </param>
        /// <param name="firstClearReward"> 初回クリア時にのみ付与する報酬。 </param>
        /// <param name="clearReward"> クリアするたびに付与する成功報酬。 </param>
        /// <param name="recordProgress"> 進行を記録する処理。進行が変わった場合はtrueを返す。 </param>
        /// <returns> セーブ内容が変化した場合はtrue。 </returns>
        private async ValueTask<bool> SaveClearCoreAsync(
            ClearResultId clearResultId,
            StageId stageId,
            StageReward firstClearReward,
            StageReward clearReward,
            Func<SaveData, bool> recordProgress)
        {
            if (clearResultId.IsEmpty)
            {
                throw new ArgumentException("クリア結果IDが未初期化です。", nameof(clearResultId));
            }

            bool isFirstClear = false;
            bool isAlreadyApplied = false;
            bool isSaved;
            try
            {
                isSaved = await _saveDataStore.UpdateAsync(saveData =>
                {
                    // 反映済みのクリア結果は、再送・同時呼び出しでも二重に付与しない。
                    if (saveData.StageProgress.HasAppliedClearResult(clearResultId))
                    {
                        isAlreadyApplied = true;
                        return false;
                    }

                    isFirstClear = !saveData.StageProgress.IsStageCleared(stageId.Value);
                    bool progressChanged = recordProgress(saveData);

                    // 成功報酬は毎回付与するため、進行状況に変化が無くても報酬があれば保存する。
                    if (!progressChanged && !isFirstClear && clearReward.IsEmpty)
                    {
                        return false;
                    }

                    ResourceInventoryData inventory = saveData.ResourceInventory;
                    if (isFirstClear)
                    {
                        GrantReward(inventory, firstClearReward);
                    }

                    GrantReward(inventory, clearReward);
                    saveData.StageProgress.RecordAppliedClearResult(clearResultId);
                    return true;
                });
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"[{nameof(StageProgressSaveDataService)}] ステージクリア報酬の付与または保存に失敗しました。"
                    + $" StageId: {stageId.Value} / {exception}");
                throw;
            }

            if (isAlreadyApplied)
            {
                DevLog.Log(
                    $"[{nameof(StageProgressSaveDataService)}] 反映済みのクリア結果のため保存しませんでした。"
                    + $" StageId: {stageId.Value}, ClearResultId: {clearResultId.Value}");
                return false;
            }

            if (isSaved)
            {
                DevLog.Log(
                    $"<color=#FFFF00>[{nameof(StageProgressSaveDataService)}] "
                    + "ステージクリア報酬の付与に成功しました。"
                    + $" StageId: {stageId.Value},"
                    + $" FirstClearReward: {(isFirstClear ? FormatReward(firstClearReward) : "対象外")},"
                    + $" ClearReward: {FormatReward(clearReward)}</color>");
            }

            return isSaved;
        }

        /// <summary>
        ///     達成済みのサブミッションIDを抽出する。
        /// </summary>
        private static List<string> BuildAchievedEvaluationIds(MissionEvaluationResult evaluationResult)
        {
            List<string> achievedEvaluationIds = new();
            MissionEvaluationProgress[] progresses = evaluationResult.Progresses;

            for (int i = 0; i < progresses.Length; i++)
            {
                MissionEvaluationProgress progress = progresses[i];

                if (!progress.IsSucceeded)
                {
                    continue;
                }

                string evaluationId = progress.EvaluationId.Value;

                if (string.IsNullOrWhiteSpace(evaluationId)
                    || achievedEvaluationIds.Contains(evaluationId))
                {
                    continue;
                }

                achievedEvaluationIds.Add(
                    evaluationId);
            }

            return achievedEvaluationIds;
        }

        /// <summary>
        ///     報酬のリソースを所持数へ加算します。
        /// </summary>
        /// <param name="inventory"> 報酬を加算するリソースの所持数。</param>
        /// <param name="reward"> 加算するステージ報酬。</param>
        private static void GrantReward(ResourceInventoryData inventory, StageReward reward)
        {
            IReadOnlyList<GameResourceAmount> items = reward.Items;
            for (int i = 0; i < items.Count; i++)
            {
                inventory.Add(items[i].ResourceId, items[i].Amount);
            }
        }

        /// <summary>
        ///     ログ出力用に報酬の内容を文字列へ変換します。
        /// </summary>
        /// <param name="reward"> 変換する報酬。</param>
        /// <returns> 「リソースID:+数量」をカンマ区切りで並べた文字列。報酬なしの場合は「なし」。</returns>
        private static string FormatReward(StageReward reward)
        {
            if (reward.IsEmpty)
            {
                return "なし";
            }

            IReadOnlyList<GameResourceAmount> items = reward.Items;
            StringBuilder builder = new();
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(items[i].ResourceId.Value);
                builder.Append(":+");
                builder.Append(items[i].Amount);
            }

            return builder.ToString();
        }
    }
}
