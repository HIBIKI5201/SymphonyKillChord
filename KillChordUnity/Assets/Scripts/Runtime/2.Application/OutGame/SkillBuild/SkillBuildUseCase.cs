using KillChord.Runtime.Domain.OutGame.SkillBuild;
using KillChord.Runtime.Domain.Player;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.OutGame.SkillBuild
{
    /// <summary>
    ///     装備スキル構成の検証、保存、確定を行うユースケース。
    /// </summary>
    public sealed class SkillBuildUseCase
    {
        /// <summary>
        ///     SkillBuildUseCase クラスのコンストラクタ。
        /// </summary>
        /// <param name="skillBuildDefinition"> 装備スキルの定義を表すオブジェクト。 </param>
        /// <param name="skillBuildRepository"> 装備スキル構成リポジトリ。 </param>
        public SkillBuildUseCase(
            SkillBuildDefinition skillBuildDefinition,
            ISkillBuildRepository skillBuildRepository)
        {
            _skillBuildDefinition = skillBuildDefinition
                ?? throw new ArgumentNullException(nameof(skillBuildDefinition));
            _skillBuildRepository = skillBuildRepository
                ?? throw new ArgumentNullException(nameof(skillBuildRepository));
        }

        /// <summary>
        ///     改造画面のセーブデータを非同期で保存するメソッド。
        /// </summary>
        /// <param name="equippedSkills"> 保存する装備スキル構成。 </param>
        /// <returns> 非同期操作の完了を表す Task オブジェクト。 </returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentException"></exception>
        public async Task SaveSkillBuildAsync(IReadOnlyList<EquippedSkill> equippedSkills)
        {
            if (equippedSkills == null)
            {
                throw new ArgumentNullException(nameof(equippedSkills));
            }

            _skillBuildDefinition.ValidateEquipment(equippedSkills);
            EquippedSkill[] newEquippedSkills = CopyEquippedSkills(equippedSkills);
            await _skillBuildRepository.SaveSkillBuildAsync(newEquippedSkills);

            // 永続化に成功した編成だけをドメインの確定状態へ反映する。
            _skillBuildDefinition.UpdateEquippedSkills(newEquippedSkills);
        }

        /// <summary>
        ///     指定したスキルのレベルを1上げ、スキルごとのコスト分の改造Pを消費する。
        ///     レベル上限・コスト・改造Pの残量の判定はここで行い、リポジトリには結果の保存だけを任せる。
        /// </summary>
        /// <param name="skillTemplate"> 対象スキルのテンプレート。 </param>
        /// <returns> レベル上限に達している、または改造Pが不足している場合は false。 </returns>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<bool> LevelUpSkillAsync(SkillTemplate skillTemplate)
        {
            if (skillTemplate == null)
            {
                throw new ArgumentNullException(nameof(skillTemplate));
            }

            int skillId = skillTemplate.Id.Value;
            int currentLevel = await _skillBuildRepository.GetSkillLevelAsync(skillId, skillTemplate.Level.Value);
            if (!skillTemplate.TryGetLevelUpCost(currentLevel, out int cost))
            {
                return false;
            }

            int currentPoint = await _skillBuildRepository.GetSkillLevelupPointAsync();
            if (currentPoint < cost)
            {
                return false;
            }

            await _skillBuildRepository.SaveSkillLevelAsync(skillId, currentLevel + 1, currentPoint - cost);
            return true;
        }

        private readonly SkillBuildDefinition _skillBuildDefinition;
        private readonly ISkillBuildRepository _skillBuildRepository;

        /// <summary>
        ///     装備スキル一覧を配列へコピーする。
        /// </summary>
        /// <param name="equippedSkills"> コピー元の装備スキル一覧。 </param>
        /// <returns> コピーした装備スキル配列。 </returns>
        private EquippedSkill[] CopyEquippedSkills(IReadOnlyList<EquippedSkill> equippedSkills)
        {
            EquippedSkill[] result = new EquippedSkill[equippedSkills.Count];
            for (int i = 0; i < equippedSkills.Count; i++)
            {
                result[i] = equippedSkills[i];
            }

            return result;
        }
    }
}
