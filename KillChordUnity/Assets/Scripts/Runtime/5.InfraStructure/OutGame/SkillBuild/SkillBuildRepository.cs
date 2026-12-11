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
        ///     指定したスキルのレベルを1上げ、スキルのマスターデータで決まるコスト分の改造Pを消費する。
        /// </summary>
        /// <param name="skillId"> 対象スキルID。 </param>
        /// <param name="baseLevel"> 保存記録が無い場合の基準レベル(テンプレートの初期レベル)。 </param>
        /// <returns> 改造Pが不足している等の理由で実行できなかった場合は false。 </returns>
        public async Task<bool> TryLevelUpSkillAsync(int skillId, int baseLevel)
        {
            SaveData saveData = Manuscript.IsLoaded<SaveData>()
                ? Manuscript.Get<SaveData>()
                : await Manuscript.LoadAsync<SaveData>();

            int previousPoint = saveData.ResourceInventory.GetAmount(GameResourceIds.SkillLevelupPoint);
            int previousLevel = saveData.SkillBuild.GetSkillLevel(skillId, baseLevel);
            if (!TryGetLevelUpCost(skillId, previousLevel, out int cost) || previousPoint < cost)
            {
                return false;
            }

            saveData.SkillBuild.SetSkillLevel(skillId, previousLevel + 1);
            if (!saveData.ResourceInventory.TryConsume(GameResourceIds.SkillLevelupPoint, cost))
            {
                saveData.SkillBuild.SetSkillLevel(skillId, previousLevel);
                return false;
            }

            try
            {
                await Manuscript.SaveAsync<SaveData>();
            }
            catch
            {
                // SaveStore は同一インスタンスをキャッシュするため、
                // 書き込み失敗時はキャッシュ上の値も保存前へ戻す。
                saveData.SkillBuild.SetSkillLevel(skillId, previousLevel);
                saveData.ResourceInventory.SetAmount(GameResourceIds.SkillLevelupPoint, previousPoint);
                throw;
            }

            return true;
        }

        private const int FALLBACK_LEVEL_UP_COST = 1;
        private const int FALLBACK_MAX_LEVEL = 10;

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
        ///     指定したスキルを現在レベルから1つ上げるときのコストの取得を試みる。
        ///     スキルのマスターデータが見つからない場合は、1回1・上限10として扱う。
        /// </summary>
        /// <param name="skillId"> 対象スキルID。 </param>
        /// <param name="currentLevel"> 現在のレベル。 </param>
        /// <param name="cost"> 取得したコスト。 </param>
        /// <returns> レベル上限に達していない場合は true。 </returns>
        private bool TryGetLevelUpCost(int skillId, int currentLevel, out int cost)
        {
            if (_skillRepository != null && _skillRepository.TryGetSkill(new SkillId(skillId), out SkillTemplate template))
            {
                return template.TryGetLevelUpCost(currentLevel, out cost);
            }

            cost = FALLBACK_LEVEL_UP_COST;
            return currentLevel < FALLBACK_MAX_LEVEL;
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

