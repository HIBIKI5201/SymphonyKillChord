using KillChord.Runtime.Application.OutGame.SkillBuild;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.OutGame.SkillBuild;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.InfraStructure.Player;
using KillChord.Runtime.Utility.Constant;
using SymphonyFramework.ManuscriptModule;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.OutGame.SkillBuild
{
    /// <summary>
    ///     プレイヤーの装備スキルに関するデータの永続化や取得を担当するリポジトリの実装クラス。
    /// </summary>
    [CreateAssetMenu(fileName = nameof(SkillBuildRepository),
        menuName = PathConst.CREATE_ASSET_MENU_PATH + "SkillBuild/" + nameof(SkillBuildRepository))]
    /// <summary>
    ///     スキルビルドの装備内容を管理するリポジトリ。
    /// </summary>
    public class SkillBuildRepository : ScriptableObject, ISkillBuildRepository
    {
        private const int EMPTY_SKILL_ID = -1;

        /// <summary>
        ///     プレイヤーの装備スキルのリストを非同期で取得する。
        /// </summary>
        /// <returns></returns>
        public async ValueTask<IReadOnlyList<EquippedSkill>> GetEquippedSkills()
        {
            if (_equippedSkills == null)
            {
                await LoadSkillBuild();
            }

            return _equippedSkills.AsReadOnly();
        }

        /// <summary>
        ///     プレイヤーの装備スキルのリストを非同期でロードする。
        /// </summary>
        /// <returns></returns>
        /// <exception cref="System.InvalidOperationException"></exception>
        public async ValueTask<IReadOnlyList<EquippedSkill>> LoadSkillBuild()
        {
            ValidateDependencies();
            SaveData saveData = Manuscript.IsLoaded<SaveData>()
                ? Manuscript.Get<SaveData>()
                : await Manuscript.LoadAsync<SaveData>();
            BuildEquippedSkills(saveData.SkillBuild.EquipmentSkillIDs);
            return _equippedSkills.AsReadOnly();
        }

        /// <summary>
        ///     スキル ID の一覧から装備スキル構成を作る。保存データとキャッシュは変えない。
        /// </summary>
        /// <param name="skillIds"> 装備するスキル ID の一覧。 </param>
        /// <returns> 作成した装備スキル構成。解決できない ID は空のスロットになる。 </returns>
        public IReadOnlyList<EquippedSkill> CreateEquippedSkills(IReadOnlyList<int> skillIds)
        {
            ValidateDependencies();
            if (skillIds == null)
            {
                return Array.Empty<EquippedSkill>();
            }

            EquippedSkill[] equippedSkills = new EquippedSkill[skillIds.Count];
            for (int i = 0; i < skillIds.Count; i++)
            {
                if (skillIds[i] != EMPTY_SKILL_ID
                    && _skillRepository.TryGetSkill(new SkillId(skillIds[i]), out SkillTemplate skillData))
                {
                    equippedSkills[i] = new EquippedSkill(skillData);
                }
            }

            return equippedSkills;
        }

        /// <summary>
        ///     プレイヤーの装備スキル構成を保存する。
        /// </summary>
        /// <param name="equippedSkills"> 保存する装備スキル構成。 </param>
        /// <exception cref="System.ArgumentNullException"></exception>
        public async Task SaveSkillBuildAsync(IReadOnlyList<EquippedSkill> equippedSkills)
        {
            if (equippedSkills == null)
            {
                throw new System.ArgumentNullException(nameof(equippedSkills));
            }

            List<int> skillIds = BuildSkillIds(equippedSkills);
            SaveData saveData = Manuscript.IsLoaded<SaveData>()
                ? Manuscript.Get<SaveData>()
                : await Manuscript.LoadAsync<SaveData>();
            List<int> previousSkillIds = new(saveData.SkillBuild.EquipmentSkillIDs);

            saveData.SkillBuild.SetEquipmentSkillIDs(skillIds);
            try
            {
                await Manuscript.SaveAsync<SaveData>();
            }
            catch
            {
                // SaveStore は同一インスタンスをキャッシュするため、
                // 書き込み失敗時はキャッシュ上の値も保存前へ戻す。
                saveData.SkillBuild.SetEquipmentSkillIDs(previousSkillIds);
                throw;
            }

            _equippedSkills = new List<EquippedSkill>(equippedSkills);
        }

        /// <summary>
        ///     保存記録があるスキルの現在レベル一覧を取得する(スキルID→レベル)。
        /// </summary>
        public async ValueTask<IReadOnlyDictionary<int, int>> GetSkillLevelsAsync()
        {
            SaveData saveData = Manuscript.IsLoaded<SaveData>()
                ? Manuscript.Get<SaveData>()
                : await Manuscript.LoadAsync<SaveData>();

            Dictionary<int, int> result = new();
            foreach (SkillLevelEntry entry in saveData.SkillBuild.SkillLevels)
            {
                if (entry != null)
                {
                    result[entry.SkillId] = entry.Level;
                }
            }

            return result;
        }

        /// <summary>
        ///     指定したスキルの現在レベルを取得する。
        /// </summary>
        /// <param name="skillId"> 対象スキルID。 </param>
        /// <param name="baseLevel"> 保存記録が無い場合の基準レベル(テンプレートの初期レベル)。 </param>
        /// <returns> 現在のレベル。 </returns>
        public async ValueTask<int> GetSkillLevelAsync(int skillId, int baseLevel)
        {
            SaveData saveData = await GetSaveDataAsync();
            return saveData.SkillBuild.GetSkillLevel(skillId, baseLevel);
        }

        /// <summary>
        ///     所持している改造Pを取得する。
        /// </summary>
        /// <returns> 改造Pの所持数。 </returns>
        public async ValueTask<int> GetSkillLevelupPointAsync()
        {
            SaveData saveData = await GetSaveDataAsync();
            return saveData.ResourceInventory.GetAmount(GameResourceIds.SkillLevelupPoint);
        }

        /// <summary>
        ///     スキルのレベルと改造Pの残りをまとめて保存する。保存に失敗した場合は保存前の値へ戻す。
        /// </summary>
        /// <param name="skillId"> 対象スキルID。 </param>
        /// <param name="level"> 保存するレベル。 </param>
        /// <param name="remainingSkillLevelupPoint"> 保存する改造Pの残り。 </param>
        public async Task SaveSkillLevelAsync(int skillId, int level, int remainingSkillLevelupPoint)
        {
            SaveData saveData = await GetSaveDataAsync();
            int previousPoint = saveData.ResourceInventory.GetAmount(GameResourceIds.SkillLevelupPoint);
            // 保存記録が無いスキルは、保存前のレベルを今回の1つ下とみなして戻す。
            int previousLevel = saveData.SkillBuild.GetSkillLevel(skillId, level - 1);

            saveData.SkillBuild.SetSkillLevel(skillId, level);
            saveData.ResourceInventory.SetAmount(GameResourceIds.SkillLevelupPoint, remainingSkillLevelupPoint);
            try
            {
                await Manuscript.SaveAsync<SaveData>();
            }
            catch
            {
                // Manuscript は同一インスタンスをキャッシュするため、
                // 書き込み失敗時はキャッシュ上の値も保存前へ戻す。
                saveData.SkillBuild.SetSkillLevel(skillId, previousLevel);
                saveData.ResourceInventory.SetAmount(GameResourceIds.SkillLevelupPoint, previousPoint);
                throw;
            }
        }

        [SerializeField, Tooltip("スキル ID から SkillTemplate を取得するリポジトリ。")]
        private SkillRepository _skillRepository;

        private List<EquippedSkill> _equippedSkills;

        /// <summary>
        ///    依存関係が設定されているか確認する。
        /// </summary>
        /// <exception cref="System.InvalidOperationException"></exception>
        private void ValidateDependencies()
        {
            if (_skillRepository == null)
            {
                throw new System.InvalidOperationException("SkillRepository が設定されていません。");
            }
        }

        /// <summary>
        ///     セーブデータを取得する。未ロードの場合はロードする。
        /// </summary>
        /// <returns> セーブデータ。 </returns>
        private static async ValueTask<SaveData> GetSaveDataAsync()
        {
            return Manuscript.IsLoaded<SaveData>()
                ? Manuscript.Get<SaveData>()
                : await Manuscript.LoadAsync<SaveData>();
        }

        /// <summary>
        ///   指定されたスキル ID のリストから EquippedSkill のリストを構築する。
        /// </summary>
        /// <param name="skillIds"></param>
        private void BuildEquippedSkills(IReadOnlyList<int> skillIds)
        {
            ValidateDependencies();
            _equippedSkills ??= new List<EquippedSkill>();
            _equippedSkills.Clear();
            for (int i = 0; i < skillIds.Count; i++)
            {
                int skillId = skillIds[i];
                if (skillId == EMPTY_SKILL_ID)
                {
                    _equippedSkills.Add(default);
                    continue;
                }

                if (!_skillRepository.TryGetSkill(new SkillId(skillId), out var skillData))
                {
#if UNITY_EDITOR
                    Debug.LogWarning($"スキル ID '{skillId}' に対応する SkillTemplate が見つかりませんでした。");
#endif
                    _equippedSkills.Add(default);
                    continue;
                }

                _equippedSkills.Add(new EquippedSkill(skillData));
            }
        }

        /// <summary>
        ///     装備スキル構成から保存用スキル ID 一覧を構築する。
        /// </summary>
        /// <param name="equippedSkills"> 装備スキル構成。 </param>
        /// <returns> 保存用スキル ID 一覧。 </returns>
        private List<int> BuildSkillIds(IReadOnlyList<EquippedSkill> equippedSkills)
        {
            List<int> result = new List<int>(equippedSkills.Count);
            for (int i = 0; i < equippedSkills.Count; i++)
            {
                EquippedSkill equippedSkill = equippedSkills[i];
                result.Add(
                    equippedSkill.HasSkill
                        ? equippedSkill.SkillTemplate.Id.Value
                        : EMPTY_SKILL_ID);
            }

            return result;
        }
    }
}

