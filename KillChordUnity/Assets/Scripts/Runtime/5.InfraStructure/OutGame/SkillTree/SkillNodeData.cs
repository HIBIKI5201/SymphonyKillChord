using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.Persistent.Localization;
using SymphonyFramework.Attribute;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Video;
using KillChord.Runtime.Domain.OutGame.SkillTree.Entity;
using KillChord.Runtime.Domain.OutGame.SkillTree.ValueObject;

namespace KillChord.Runtime.InfraStructure.OutGame.SkillTree
{
    /// <summary>
    ///     スキルノードに関する情報を格納する。
    /// </summary>
    [CreateAssetMenu(fileName = "SkillNodeData", menuName = "SymphonyDev/SkillTree/SkillNodeData")]
    public class SkillNodeData : ScriptableObject
    {
        /// <summary> ノードのIDを取得する。 </summary>
        public SkillNodeId NodeId => new SkillNodeId(_nodeId.Id);

        /// <summary> 親ノード数を取得する。 </summary>
        public int ParentNodeCount => _parentNodeIds == null ? 0 : _parentNodeIds.Length;
        /// <summary> 解放に必要なポイント。 </summary>
        public int UnlockCost => _unlockCost;

        /// <summary> スキル説明文。 </summary>
        public string SkillDetail => _skillDetail;

        /// <summary> スキルプレビュー動画。 </summary>
        public VideoClip PreviewVideoClip => _previewVideoClip;

        [SerializeField, FormerlySerializedAs("UnlockCost"), Tooltip("解放に必要なポイント。")]
        private int _unlockCost;
        [SerializeField, TextArea, FormerlySerializedAs("SkillDetail"), Tooltip("スキル説明文。")]
        private string _skillDetail;
        [SerializeField, FormerlySerializedAs("PreviewVideoClip"), Tooltip("スキルプレビュー動画。")]
        private VideoClip _previewVideoClip;

        [Header("ノードを解放した時の報酬")]
        [SerializeReference, SubclassSelector, Tooltip("ノードを解放した時に獲得するステータスボーナス効果。")]
        private IStatusBonusEffect[] _statusBonusEffects;
        [SerializeField, Tooltip("ノードを解放した時に解放されるスキル")]
        [SourceDataCollection("Skill")]
        private DataID[] _unlockSkills;
        [SerializeField, Tooltip("ノードを解放した時にスキル編成枠を1つ増やすか。")]
        private bool _hasSkillSlotBonus;

        [Header("強化回数")]
        [SerializeField, Min(SkillNodeEntity.DEFAULT_MAX_LEVEL), Tooltip("ノードを解放（強化）できる回数の上限。通常のノードは1。")]
        private int _maxLevel = SkillNodeEntity.DEFAULT_MAX_LEVEL;
        [SerializeField, Tooltip("強化回数の上限を無くすか（無限強化ノード）。trueの場合は強化上限を使わない。")]
        private bool _isUnlimitedLevel;
        [SerializeField, Min(0), Tooltip("強化1回ごとに増える解放コスト。1回目は UnlockCost、n回目は UnlockCost + 増加量 × (n - 1)。")]
        private int _unlockCostIncreasePerLevel;

        [Header("解放条件")]
        [SerializeField, Tooltip("親ノードに加えて、この条件を持たない全ノードの解放を必要とするか。")]
        private bool _requiresAllNodesUnlocked;
        [SerializeField, Tooltip("親ノードに加えて、このステージのクリアを必要とする。未設定なら条件なし。3・6拍子を使うスキルはセカンドチュートリアルを指定する。")]
        [SourceDataCollection("StageAsset")]
        private DataID _requiredClearedStageId;

        /// <summary>
        ///     保持するデータよりEntityを生成する。
        /// </summary>
        /// <returns></returns>
        public SkillNodeEntity ToDomain()
        {
            int unlockSkills = _unlockSkills == null ? 0 : _unlockSkills.Length;
            List<SkillId> skillIds = new List<SkillId>(unlockSkills);
            for (var i = 0; i < unlockSkills; i++)
            {
                if (_unlockSkills[i].Id == 0)
                {
                    continue;
                }

                skillIds.Add(new SkillId(_unlockSkills[i].Id));
            }

            return new SkillNodeEntity(
                NodeId,
                UnlockCost,
                MasterTextLocalizer.Localize(SkillDetail),
                skillIds.ToArray(),
                _statusBonusEffects,
                _hasSkillSlotBonus,
                _maxLevel,
                _isUnlimitedLevel,
                _unlockCostIncreasePerLevel,
                _requiresAllNodesUnlocked,
                new StageId(_requiredClearedStageId.Id));
        }

        /// <summary>
        ///     指定した位置の親ノードIDを取得する。
        /// </summary>
        /// <param name="index"> 親ノード配列の位置。 </param>
        /// <returns> 親ノードID。 </returns>
        public SkillNodeId GetParentNodeId(int index)
        {
            return new SkillNodeId(_parentNodeIds[index].Id);
        }

        [SerializeField, Tooltip("ノードを一意に識別するID。")]
        [SourceDataCollection("SkillNode")]
        private DataID _nodeId;

        [SerializeField, Tooltip("親ノードのID一覧。")]
        [SourceDataCollection("SkillNode")]
        private DataID[] _parentNodeIds;
    }
}
