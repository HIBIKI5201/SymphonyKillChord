using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.Domain.OutGame.SkillTree.Entity;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.InfraStructure.OutGame.Skill;
using KillChord.Runtime.InfraStructure.OutGame.SkillTree;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.View.InGame.Skill.SkillUI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace KillChord.Runtime.Composition.OutGame.SkillTree
{
    /// <summary>
    ///     スキルツリー画面で使うアセット・アイコン・動画・拍子色の対応表を組み立てるクラス。
    /// </summary>
    internal sealed class SkillTreeAssetMapAssembler
    {
        /// <summary>
        ///     スキルノードのIDとプレビュー動画の紐づきを作成します。
        /// </summary>
        /// <param name="skillNodeDataRepo"> スキルノード定義リポジトリ。 </param>
        /// <returns> ノードIDとプレビュー動画の対応表。 </returns>
        public Dictionary<int, VideoClip> BuildVideoClipDict(SkillNodeDataRepository skillNodeDataRepo)
        {
            Dictionary<int, VideoClip> skillPreviewVideos = new();
            foreach (SkillNodeData node in skillNodeDataRepo.SkillNodes)
            {
                if (node.PreviewVideoClip != null)
                {
                    skillPreviewVideos.Add(node.NodeId.Id, node.PreviewVideoClip);
                }
            }

            return skillPreviewVideos;
        }

        /// <summary>
        ///     ステータスボーナス効果種別とアイコンの紐づきを作成します。
        /// </summary>
        /// <param name="statusBonusEffectIconCatalog"> ステータスボーナス効果アイコンカタログ。読み込みに失敗している場合はnull。 </param>
        /// <returns> ステータスボーナス効果種別とアイコンの対応表。 </returns>
        public Dictionary<StatusBonusEffectKind, Sprite> BuildStatusBonusEffectIconMap(
            StatusBonusEffectIconCatalogAsset statusBonusEffectIconCatalog)
        {
            Dictionary<StatusBonusEffectKind, Sprite> statusBonusEffectIcons = new();
            if (statusBonusEffectIconCatalog == null)
            {
                return statusBonusEffectIcons;
            }

            foreach (StatusBonusEffectIconCatalogEntry entry in statusBonusEffectIconCatalog.Entries)
            {
                if (entry.Icon != null)
                {
                    statusBonusEffectIcons[entry.Kind] = entry.Icon;
                }
            }

            return statusBonusEffectIcons;
        }

        /// <summary>
        ///     ノードに表示するアイコンを取得します。スキルを解放するノードは対応スキルのアイコンを優先し、
        ///     それ以外はステータスボーナス効果のアイコンにフォールバックします。
        /// </summary>
        /// <param name="nodeEntity"> 対象のノードEntity。 </param>
        /// <param name="skillRepository"> スキル名・アイコンの名前解決に使うリポジトリ。読み込みに失敗している場合はnull。 </param>
        /// <param name="statusBonusEffectIcons"> ステータスボーナス効果種別とアイコンの対応表。 </param>
        /// <returns> 対応するアイコン。取得できない場合はnull。 </returns>
        public Sprite GetNodeIcon(
            SkillNodeEntity nodeEntity,
            SkillRepository skillRepository,
            Dictionary<StatusBonusEffectKind, Sprite> statusBonusEffectIcons)
        {
            Sprite skillIcon = GetUnlockSkillIcon(nodeEntity, skillRepository);
            if (skillIcon != null)
            {
                return skillIcon;
            }

            if (nodeEntity.StatusBonusEffects.Count == 0 || statusBonusEffectIcons == null)
            {
                return null;
            }

            StatusBonusEffectKind kind = nodeEntity.StatusBonusEffects[0].Kind;
            return statusBonusEffectIcons.TryGetValue(kind, out Sprite icon) ? icon : null;
        }

        /// <summary>
        ///     ノードが解放するスキルに設定されたアイコンを取得します。
        /// </summary>
        /// <param name="nodeEntity"> 対象のノードEntity。 </param>
        /// <param name="skillRepository"> スキル名・アイコンの名前解決に使うリポジトリ。読み込みに失敗している場合はnull。 </param>
        /// <returns> 最初に解決できたスキルのアイコン。解決できない場合はnull。 </returns>
        public Sprite GetUnlockSkillIcon(SkillNodeEntity nodeEntity, SkillRepository skillRepository)
        {
            if (skillRepository == null || nodeEntity.UnlockSkillIds.Length == 0)
            {
                return null;
            }

            for (int i = 0; i < nodeEntity.UnlockSkillIds.Length; i++)
            {
                if (skillRepository.TryGetSkill(nodeEntity.UnlockSkillIds[i], out SkillTemplate skillData)
                    && skillData.Icon != null)
                {
                    return skillData.Icon;
                }
            }

            return null;
        }

        /// <summary>
        ///     ステータス種別に対応するアイコンを取得します。
        /// </summary>
        /// <param name="kind"> 対象のステータス種別。 </param>
        /// <param name="statusBonusEffectIcons"> ステータスボーナス効果種別とアイコンの対応表。 </param>
        /// <returns> 対応するアイコン。見つからない場合はnull。 </returns>
        public Sprite GetStatusIcon(
            StatusBonusEffectKind kind,
            Dictionary<StatusBonusEffectKind, Sprite> statusBonusEffectIcons)
        {
            if (statusBonusEffectIcons == null)
            {
                return null;
            }

            return statusBonusEffectIcons.TryGetValue(kind, out Sprite icon) ? icon : null;
        }

        /// <summary>
        ///     スキルジャンルとアイコンの紐づきを作成します。
        /// </summary>
        /// <param name="skillGenreIconCatalog"> スキルジャンルアイコンカタログ。読み込みに失敗している場合はnull。 </param>
        /// <returns> スキルジャンルとアイコンの対応表。 </returns>
        public Dictionary<SkillType, Sprite> BuildSkillGenreIconMap(SkillGenreIconCatalogAsset skillGenreIconCatalog)
        {
            Dictionary<SkillType, Sprite> skillGenreIcons = new();
            if (skillGenreIconCatalog == null)
            {
                return skillGenreIcons;
            }

            foreach (SkillGenreIconCatalogEntry entry in skillGenreIconCatalog.Entries)
            {
                if (entry.Icon != null)
                {
                    skillGenreIcons[entry.Genre] = entry.Icon;
                }
            }

            return skillGenreIcons;
        }

        /// <summary>
        ///     発動コマンドの拍子(BeatType)と色の対応表を構築します。
        ///     実際のインゲーム入力進行UIと同じ色設定(SkillInputProgressUIConfig)を流用します。
        /// </summary>
        /// <param name="skillInputProgressUIConfig"> 発動コマンドの拍子ごとの色設定。読み込みに失敗している場合はnull。 </param>
        /// <returns> 拍子(BeatType)の数値表現と色の対応表。 </returns>
        public Dictionary<int, Color> BuildSkillBeatColorMap(SkillInputProgressUIConfig skillInputProgressUIConfig)
        {
            Dictionary<int, Color> skillBeatColors = new();
            if (skillInputProgressUIConfig == null)
            {
                return skillBeatColors;
            }

            SkillInputProgressViewSetting viewSetting = skillInputProgressUIConfig.Create();
            foreach (BeatType beatType in System.Enum.GetValues(typeof(BeatType)))
            {
                try
                {
                    SkillBeatVisualSetting setting = viewSetting.GetSetting((int)beatType);
                    skillBeatColors[(int)beatType] = setting.NormalColor;
                }
                catch (System.InvalidOperationException)
                {
                    // 該当する拍子の設定が存在しない場合はスキップする。
                }
            }

            return skillBeatColors;
        }
    }
}
