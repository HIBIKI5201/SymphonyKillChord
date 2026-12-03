using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using System;
using System.Collections.Generic;

namespace KillChord.DebugWorld.Scenario
{
    /// <summary>
    ///     裏世界から再生できるシナリオステージの一覧をまとめるクラスです。
    /// </summary>
    public sealed class DebugScenarioCatalog
    {
        /// <summary>
        ///     シナリオステージアセット一覧またはフォールバックのステージツリーから、一覧を作ります。
        /// </summary>
        /// <param name="scenarioStageAssets"> 優先して使うシナリオステージアセットの一覧です。 </param>
        /// <param name="fallbackStageTree"> アセット一覧が空のときに使うステージツリーです。 </param>
        public DebugScenarioCatalog(
            IReadOnlyList<ScenarioStageAsset> scenarioStageAssets,
            StageTree fallbackStageTree)
        {
            CollectFromAssets(scenarioStageAssets);
            if (_scenarios.Count == 0 && fallbackStageTree != null)
            {
                CollectFromStageTree(fallbackStageTree);
            }
        }

        /// <summary> 再生できるシナリオが1件以上ある場合はtrueです。 </summary>
        public bool HasScenarios => _scenarios.Count > 0;

        /// <summary> 選べるシナリオの表示名の一覧です。 </summary>
        public IReadOnlyList<string> ScenarioNames => _scenarioNames;

        /// <summary>
        ///     一覧の位置からシナリオステージ定義を取得します。
        /// </summary>
        /// <param name="index"> 一覧の位置です。 </param>
        /// <param name="scenarioStage"> 取得したシナリオステージ定義です。 </param>
        /// <returns> 位置が範囲内の場合はtrueです。 </returns>
        public bool TryGetScenario(int index, out ScenarioStageDefinition scenarioStage)
        {
            if (index < 0 || index >= _scenarios.Count)
            {
                scenarioStage = null;
                return false;
            }

            scenarioStage = _scenarios[index];
            return true;
        }

        private readonly List<ScenarioStageDefinition> _scenarios = new();
        private readonly List<string> _scenarioNames = new();

        /// <summary>
        ///     指定されたシナリオステージアセット一覧から定義を収集します。
        /// </summary>
        /// <param name="scenarioStageAssets"> 収集元のアセット一覧です。 </param>
        private void CollectFromAssets(IReadOnlyList<ScenarioStageAsset> scenarioStageAssets)
        {
            if (scenarioStageAssets == null)
            {
                return;
            }

            for (int i = 0; i < scenarioStageAssets.Count; i++)
            {
                ScenarioStageAsset asset = scenarioStageAssets[i];
                if (asset == null)
                {
                    continue;
                }

                if (asset.Create(null)?.Definition is ScenarioStageDefinition definition)
                {
                    AddScenario(definition);
                }
            }
        }

        /// <summary>
        ///     ステージツリー内のノードからシナリオステージ定義を収集します。
        /// </summary>
        /// <param name="stageTree"> 収集元のステージツリーです。 </param>
        private void CollectFromStageTree(StageTree stageTree)
        {
            IReadOnlyList<StageNode> nodes = stageTree.Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Definition is ScenarioStageDefinition definition)
                {
                    AddScenario(definition);
                }
            }
        }

        /// <summary>
        ///     重複しないようにシナリオ定義と表示名を登録します。
        /// </summary>
        /// <param name="definition"> 登録するシナリオステージ定義です。 </param>
        private void AddScenario(ScenarioStageDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            for (int i = 0; i < _scenarios.Count; i++)
            {
                if (_scenarios[i].StageId.Value == definition.StageId.Value)
                {
                    return;
                }
            }

            string displayName = string.IsNullOrWhiteSpace(definition.StageName)
                ? definition.ScenarioId
                : definition.StageName.Trim();
            _scenarios.Add(definition);
            _scenarioNames.Add(displayName);
        }
    }
}
