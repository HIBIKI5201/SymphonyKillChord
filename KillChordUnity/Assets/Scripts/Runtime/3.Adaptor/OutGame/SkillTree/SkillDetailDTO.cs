using UnityEngine;

namespace KillChord.Runtime.Adaptor.OutGame.SkillTree
{
    /// <summary>
    ///     スキル詳細にデータを渡すためのDTO。
    /// </summary>
    public readonly ref struct SkillDetailDTO
    {
        /// <summary>
        ///     表示するスキル詳細を指定して生成する。
        /// </summary>
        public SkillDetailDTO(
            int skillnodeId,
            bool hasSkill,
            string skillName,
            string skillCommand,
            string skillGenre,
            Sprite skillGenreIcon,
            Sprite skillIcon,
            string skillDetail,
            int unlockCost,
            bool canUnlock,
            bool unlocked,
            bool hasPreviewVideo,
            Color[] comboStepColors,
            bool hasLevel = false,
            int level = 0,
            bool isDemoLocked = false)
        {
            SkillNodeId = skillnodeId;
            HasSkill = hasSkill;
            SkillName = skillName == null ? "" : skillName;
            SkillCommand = skillCommand == null ? "" : skillCommand;
            SkillGenre = skillGenre == null ? "" : skillGenre;
            SkillGenreIcon = skillGenreIcon;
            SkillIcon = skillIcon;
            SkillDetail = skillDetail == null ? "" : skillDetail;
            UnlockCost = unlockCost;
            CanUnlock = canUnlock;
            Unlocked = unlocked;
            HasPreviewVideo = hasPreviewVideo;
            ComboStepColors = comboStepColors;
            HasLevel = hasLevel;
            Level = level;
            IsDemoLocked = isDemoLocked;
        }
        /// <summary> スキルノードのID </summary>
        public readonly int SkillNodeId;
        /// <summary> ノードがスキルを解放するか(falseの場合はステータス強化のみのノード) </summary>
        public readonly bool HasSkill;
        /// <summary> ノードが解放するスキルの名前 </summary>
        public readonly string SkillName;
        /// <summary> ノードが解放するスキルの発動コマンド </summary>
        public readonly string SkillCommand;
        /// <summary> ノードが解放するスキルのジャンル表示文 </summary>
        public readonly string SkillGenre;
        /// <summary> ノードが解放するスキルのジャンルアイコン </summary>
        public readonly Sprite SkillGenreIcon;
        /// <summary> ノードが解放するスキル固有のアイコン </summary>
        public readonly Sprite SkillIcon;
        /// <summary> スキルの詳細文 </summary>
        public readonly string SkillDetail;
        /// <summary> 解放するための必要ポイント </summary>
        public readonly int UnlockCost;
        /// <summary> 解放可否 </summary>
        public readonly bool CanUnlock;
        /// <summary> 解放済みか </summary>
        public readonly bool Unlocked;
        /// <summary> プレビュー動画があるか </summary>
        public readonly bool HasPreviewVideo;
        /// <summary> 発動コマンドの入力順に並んだ、拍子に対応する色一覧 </summary>
        public readonly Color[] ComboStepColors;
        /// <summary> 強化回数を表示するノードか(複数回強化できるノード) </summary>
        public readonly bool HasLevel;
        /// <summary> 現在の強化回数 </summary>
        public readonly int Level;
        /// <summary> 体験版などの範囲制限によって解放禁止されているか </summary>
        public readonly bool IsDemoLocked;
    }
}
