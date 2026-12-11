using KillChord.Runtime.Application.InGame.Enemy;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Utility.Constant;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.OutGame.StageSelect
{
    /// <summary>
    ///     ステージツリー全体の定義を保持するアセットクラス。
    /// </summary>
    [CreateAssetMenu(
        fileName = nameof(StageTreeAsset),
        menuName = PathConst.CREATE_ASSET_MENU_PATH + "StageSelect/" + nameof(StageTreeAsset))]
    /// <summary>
    ///     ステージのつながりをまとめたツリーのデータ。
    /// </summary>
    public sealed class StageTreeAsset : ScriptableObject
    {
        /// <summary> このツリーに含まれるステージアセットの一覧。エディタの検証に使う。 </summary>
        public IReadOnlyList<StageAssetBase> StageAssets => _stageAssets;

        /// <summary> このツリーに含まれるステージ間Bindアセットの一覧。エディタの検証に使う。 </summary>
        public IReadOnlyList<StageBindAsset> BindAssets => _bindAssets;

        /// <summary>
        ///     ステージツリーを生成する。
        /// </summary>
        /// <param name="waveDefinitionRepository"> バトルシーン名の解決に使う敵Wave定義リポジトリ。</param>
        /// <returns> 生成したステージツリー。</returns>
        public StageTree Create(IEnemyWaveDefinitionRepository waveDefinitionRepository)
        {
            List<StageNode> nodes = new(_stageAssets.Count);
            for (int i = 0; i < _stageAssets.Count; i++)
            {
                StageAssetBase stageAsset = _stageAssets[i];
                if (stageAsset == null)
                {
                    throw new System.InvalidOperationException(
                        $"[{nameof(StageTreeAsset)}] ステージアセットが未設定です。Index: {i}");
                }

                nodes.Add(stageAsset.Create(waveDefinitionRepository));
            }

            List<StageNodeConnection> connections = new(_bindAssets.Count);
            for (int i = 0; i < _bindAssets.Count; i++)
            {
                StageBindAsset bindAsset = _bindAssets[i];
                if (bindAsset == null)
                {
                    throw new System.InvalidOperationException(
                        $"[{nameof(StageTreeAsset)}] Bindアセットが未設定です。Index: {i}");
                }

                connections.Add(bindAsset.Create());
            }

            return new StageTree(nodes, connections);
        }

        [Header("ステージ一覧")]
        [SerializeField, Tooltip("このツリーに含まれるBattleまたはScenarioステージアセットの一覧。")]
        private List<StageAssetBase> _stageAssets = new();

        [Header("接続一覧")]
        [SerializeField, Tooltip("このツリーに含まれるステージ間Bindアセットの一覧。")]
        private List<StageBindAsset> _bindAssets = new();
    }
}
