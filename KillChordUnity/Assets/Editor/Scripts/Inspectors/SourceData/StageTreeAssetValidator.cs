using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Editor.Inspectors.SourceData
{
    /// <summary>
    ///     StageTreeAssetのステージと接続の入力内容を検証するクラス。
    ///     ランタイムのアセットに検証処理を持たせないよう、エディタ側に置く。
    /// </summary>
    internal static class StageTreeAssetValidator
    {
        /// <summary>
        ///     ステージと接続の入力内容を検証し、問題をコンソールへ出す。
        /// </summary>
        /// <param name="asset"> 検証するステージツリー。</param>
        public static void Validate(StageTreeAsset asset)
        {
            if (asset == null)
            {
                return;
            }

            Dictionary<int, StageAssetBase> registeredStages = ValidateStageAssets(asset);
            ValidateBindAssets(asset, registeredStages);
        }

        /// <summary>
        ///     ステージアセット一覧を検証する。
        /// </summary>
        /// <param name="asset"> 検証するステージツリー。</param>
        /// <returns> StageIdをキーとした登録済みステージアセットの辞書。</returns>
        private static Dictionary<int, StageAssetBase> ValidateStageAssets(StageTreeAsset asset)
        {
            Dictionary<int, StageAssetBase> registeredStages = new();
            int tutorialCount = 0;

            // 未設定・ID 未設定・ID 重複のステージを除いて登録する。
            for (int i = 0; i < asset.StageAssets.Count; i++)
            {
                StageAssetBase stageAsset = asset.StageAssets[i];
                if (stageAsset == null)
                {
                    Debug.LogError(
                        $"[{nameof(StageTreeAsset)}] ステージアセットが未設定です。Index: {i}",
                        asset);
                    continue;
                }

                if (stageAsset.StageIdValue == 0)
                {
                    Debug.LogError(
                        $"[{nameof(StageTreeAsset)}] StageIdが未設定です。Asset: {stageAsset.name}",
                        asset);
                    continue;
                }

                if (!registeredStages.TryAdd(stageAsset.StageIdValue, stageAsset))
                {
                    Debug.LogError(
                        $"[{nameof(StageTreeAsset)}] StageIdが重複しています。StageId: {stageAsset.StageIdValue}",
                        asset);
                    continue;
                }

                if (stageAsset.IsTutorial)
                {
                    tutorialCount++;
                }
            }

            // チュートリアルステージは1つまで。
            if (tutorialCount > 1)
            {
                Debug.LogError(
                    $"[{nameof(StageTreeAsset)}] チュートリアルステージが複数設定されています。",
                    asset);
            }

            return registeredStages;
        }

        /// <summary>
        ///     Bindアセット一覧を検証する。
        /// </summary>
        /// <param name="asset"> 検証するステージツリー。</param>
        /// <param name="registeredStages"> StageIdをキーとした登録済みステージアセットの辞書。</param>
        private static void ValidateBindAssets(StageTreeAsset asset, Dictionary<int, StageAssetBase> registeredStages)
        {
            HashSet<(int FromStageId, int ToStageId)> connections = new();
            HashSet<int> autoAdvanceFromIds = new();
            Dictionary<int, int> incomingCounts = new();
            Dictionary<int, List<int>> outgoingStages = new();

            // 各ステージの入ってくる接続の数と、出ていく接続先を用意する。
            foreach (int stageId in registeredStages.Keys)
            {
                incomingCounts.Add(stageId, 0);
                outgoingStages.Add(stageId, new List<int>());
            }

            // 未設定・参照先が不正・重複の接続を除いて集計する。
            for (int i = 0; i < asset.BindAssets.Count; i++)
            {
                StageBindAsset bindAsset = asset.BindAssets[i];
                if (bindAsset == null)
                {
                    Debug.LogError(
                        $"[{nameof(StageTreeAsset)}] Bindアセットが未設定です。Index: {i}",
                        asset);
                    continue;
                }

                if (!ValidateBindReferences(asset, bindAsset, registeredStages))
                {
                    continue;
                }

                int fromStageId = bindAsset.FromStageIdValue;
                int toStageId = bindAsset.ToStageIdValue;
                if (!connections.Add((fromStageId, toStageId)))
                {
                    Debug.LogError(
                        $"[{nameof(StageTreeAsset)}] Bindが重複しています。Asset: {bindAsset.name}",
                        asset);
                    continue;
                }

                outgoingStages[fromStageId].Add(toStageId);
                incomingCounts[toStageId]++;

                // 同じ接続元から自動遷移できる先は1つまで。
                if (bindAsset.AdvanceMode == StageAdvanceMode.AutoAdvance
                    && !autoAdvanceFromIds.Add(fromStageId))
                {
                    Debug.LogError(
                        $"[{nameof(StageTreeAsset)}] 同じ接続元から複数の自動遷移は設定できません。" +
                        $"FromStage: {registeredStages[fromStageId].name}",
                        asset);
                }
            }

            // 集計した接続から、起点と循環を検証する。
            ValidateTopology(asset, registeredStages, incomingCounts, outgoingStages);
        }

        /// <summary>
        ///     起点数と循環の有無を検証する。
        /// </summary>
        /// <param name="asset"> 検証するステージツリー。</param>
        /// <param name="registeredStages"> StageIdをキーとした登録済みステージアセットの辞書。</param>
        /// <param name="incomingCounts"> StageId別の入力接続数。</param>
        /// <param name="outgoingStages"> StageId別の後続StageId一覧。</param>
        private static void ValidateTopology(
            StageTreeAsset asset,
            Dictionary<int, StageAssetBase> registeredStages,
            Dictionary<int, int> incomingCounts,
            Dictionary<int, List<int>> outgoingStages)
        {
            if (registeredStages.Count == 0)
            {
                return;
            }

            // 入ってくる接続が無いステージを起点とする。
            Queue<int> processingQueue = new();
            foreach (int stageId in registeredStages.Keys)
            {
                if (incomingCounts[stageId] == 0)
                {
                    processingQueue.Enqueue(stageId);
                }
            }

            // 起点が無い場合は循環している。複数ある場合は警告する。
            int rootCount = processingQueue.Count;
            if (rootCount == 0)
            {
                Debug.LogError(
                    $"[{nameof(StageTreeAsset)}] 起点ステージがありません。Bindの循環を確認してください。",
                    asset);
            }
            else if (rootCount > 1)
            {
                Debug.LogWarning(
                    $"[{nameof(StageTreeAsset)}] 起点ステージが{rootCount}個あります。" +
                    "作戦画面の左端に複数配置されます。",
                    asset);
            }

            // 起点から順にたどり、たどり着けないステージがあれば循環している。
            int processedCount = 0;
            while (processingQueue.Count > 0)
            {
                int currentStageId = processingQueue.Dequeue();
                processedCount++;
                List<int> nextStageIds = outgoingStages[currentStageId];
                for (int i = 0; i < nextStageIds.Count; i++)
                {
                    int nextStageId = nextStageIds[i];
                    incomingCounts[nextStageId]--;
                    if (incomingCounts[nextStageId] == 0)
                    {
                        processingQueue.Enqueue(nextStageId);
                    }
                }
            }

            if (processedCount != registeredStages.Count)
            {
                Debug.LogError(
                    $"[{nameof(StageTreeAsset)}] Bind設定に循環があります。作戦画面を自動配置できません。",
                    asset);
            }
        }

        /// <summary>
        ///     Bindの参照先を検証する。
        /// </summary>
        /// <param name="asset"> 検証するステージツリー。</param>
        /// <param name="bindAsset"> 検証するBindアセット。</param>
        /// <param name="registeredStages"> StageIdをキーとした登録済みステージアセットの辞書。</param>
        /// <returns> 有効な場合はtrue。</returns>
        private static bool ValidateBindReferences(
            StageTreeAsset asset,
            StageBindAsset bindAsset,
            Dictionary<int, StageAssetBase> registeredStages)
        {
            if (bindAsset.FromStageIdValue == 0 || bindAsset.ToStageIdValue == 0)
            {
                Debug.LogError(
                    $"[{nameof(StageTreeAsset)}] BindのFromStageまたはToStageが未設定です。Asset: {bindAsset.name}",
                    asset);
                return false;
            }

            if (bindAsset.FromStageIdValue == bindAsset.ToStageIdValue)
            {
                Debug.LogError(
                    $"[{nameof(StageTreeAsset)}] 自己接続は設定できません。Asset: {bindAsset.name}",
                    asset);
                return false;
            }

            if (!registeredStages.ContainsKey(bindAsset.FromStageIdValue)
                || !registeredStages.ContainsKey(bindAsset.ToStageIdValue))
            {
                Debug.LogError(
                    $"[{nameof(StageTreeAsset)}] StageTreeに未登録のステージがBindから参照されています。" +
                    $"Asset: {bindAsset.name}",
                    asset);
                return false;
            }

            return true;
        }
    }
}
