using KillChord.Runtime.Domain.OutGame.SkillBuild;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.OutGame.SkillBuild
{
    /// <summary>
    ///     プレイヤーの装備スキルに関するデータの永続化や取得を担当するリポジトリインターフェース。
    /// </summary>
    public interface ISkillBuildRepository
    {
        /// <summary> プレイヤーの装備スキル構成を読み込む。 </summary>
        ValueTask<IReadOnlyList<EquippedSkill>> LoadSkillBuild();

        /// <summary> プレイヤーの装備スキルのリストを取得する。 </summary>
        ValueTask<IReadOnlyList<EquippedSkill>> GetEquippedSkills();

        /// <summary>
        ///     プレイヤーの装備スキル構成を保存する。
        /// </summary>
        /// <param name="equippedSkills"> 保存する装備スキル構成。 </param>
        Task SaveSkillBuildAsync(IReadOnlyList<EquippedSkill> equippedSkills);

        /// <summary>
        ///     保存記録があるスキルの現在レベル一覧を取得する(スキルID→レベル)。
        ///     記録が無いスキルはこの結果に含まれない。
        /// </summary>
        ValueTask<IReadOnlyDictionary<int, int>> GetSkillLevelsAsync();

        /// <summary>
        ///     指定したスキルの現在レベルを取得する。
        /// </summary>
        /// <param name="skillId"> 対象スキルID。 </param>
        /// <param name="baseLevel"> 保存記録が無い場合の基準レベル(テンプレートの初期レベル)。 </param>
        /// <returns> 現在のレベル。 </returns>
        ValueTask<int> GetSkillLevelAsync(int skillId, int baseLevel);

        /// <summary>
        ///     所持している改造Pを取得する。
        /// </summary>
        /// <returns> 改造Pの所持数。 </returns>
        ValueTask<int> GetSkillLevelupPointAsync();

        /// <summary>
        ///     スキルのレベルと改造Pの残りをまとめて保存する。保存に失敗した場合は保存前の値へ戻す。
        /// </summary>
        /// <param name="skillId"> 対象スキルID。 </param>
        /// <param name="level"> 保存するレベル。 </param>
        /// <param name="remainingSkillLevelupPoint"> 保存する改造Pの残り。 </param>
        Task SaveSkillLevelAsync(int skillId, int level, int remainingSkillLevelupPoint);
    }
}
