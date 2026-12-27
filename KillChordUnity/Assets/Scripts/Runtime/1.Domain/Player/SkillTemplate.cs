using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.Domain.Player
{
    /// <summary>
    ///     スキルの設定データを保持するドメインクラス。
    /// </summary>
    public class SkillTemplate
    {
        /// <summary> スキルIDです。 </summary>
        public SkillId Id { get; }

        /// <summary> 一覧で並べる順番に使うスキル番号です。表示名や翻訳には左右されません。 </summary>
        public int SkillNumber { get; }

        /// <summary> マスターデータの日本語のスキル表示名です。表示するときに選択中の言語へ訳します。 </summary>
        public string DisplayName { get; }

        /// <summary> マスターデータの日本語のスキル詳細です。表示するときに選択中の言語へ訳します。 </summary>
        public string SkillDetail { get; }

        /// <summary> 改造画面に表示する、マスターデータの日本語のスキルTipsです。表示するときに選択中の言語へ訳します。 </summary>
        public string Tips { get; }

        /// <summary> アウトゲーム画面で表示するスキルアイコンです。 </summary>
        public Sprite Icon { get; }

        /// <summary> アウトゲーム画面でのスキル効果表示モードです。 </summary>
        public SkillEffectDisplayMode EffectDisplayMode { get; }

        /// <summary> 入力パターンです。 </summary>
        public BeatType[] Pattern { get; }

        /// <summary> クールダウンの小節比率です。 </summary>
        public double CooldownBarRatio { get; }

        /// <summary> スキルの種類です。 </summary>
        public SkillType[] Type { get; }

        /// <summary> スキルのレベルです。 </summary>
        public SkillLevel Level { get; }

        /// <summary> 効果定義です。 </summary>
        public SkillEffectSpec EffectSpec { get; }

        /// <summary> レベルアップ時の効果パラメータ成長設定一覧です。 </summary>
        public IReadOnlyList<SkillEffectParameterGrowth> EffectParameterGrowths { get; }

        /// <summary> レベルアップ1回ごとの改造Pのコスト一覧です。先頭が基準レベルから1つ上げるときのコストです。 </summary>
        public IReadOnlyList<int> LevelUpCosts { get; }

        /// <summary>
        ///     このスキルのレベル上限です。
        ///     <para> コスト一覧があれば「基準レベル＋コストの件数」、無ければ成長ステップの件数から決まり、どちらも無ければ既定値になります。 </para>
        /// </summary>
        public int MaxLevel => ComputeMaxLevel();

        /// <summary> 再生するアニメーションキーです。 </summary>
        public string AnimationKey { get; }

        /// <summary> スキル発動時の攻撃硬直（拍数）です。 </summary>
        public AttackRecoveryBeats RecoveryBeats { get; }

        /// <summary> スキル入力のJustの割合で効果を強くする設定です。 </summary>
        public SkillJustBonus JustBonus { get; }

        /// <summary>
        ///     スキルテンプレートを初期化します。
        /// </summary>
        /// <param name="id"> スキルIDです。 </param>
        /// <param name="pattern"> 入力パターンです。 </param>
        /// <param name="type"> スキルの種類です。 </param>
        /// <param name="level"> スキルのレベルです。 </param>
        /// <param name="cooldownNumerator"> クールダウン分子です。 </param>
        /// <param name="cooldownDenominator"> クールダウン分母です。 </param>
        /// <param name="effectSpec"> 効果定義です。 </param>
        /// <param name="effectParameterGrowths"> レベルアップ時の効果パラメータ成長設定一覧です。未指定時は成長しません。 </param>
        /// <param name="levelUpCosts"> レベルアップ1回ごとの改造Pのコスト一覧です。未指定時は1回あたり既定値です。 </param>
        /// <param name="animationKey"> アニメーションキーです。 </param>
        /// <param name="displayName"> スキルの表示名です </param>
        /// <param name="skillDetail"> スキルの詳細です </param>
        /// <param name="tips"> 改造画面に表示するスキルTipsです。 </param>
        /// <param name="icon"> アウトゲーム画面で表示するアイコンです。 </param>
        /// <param name="effectDisplayMode"> アウトゲーム画面でのスキル効果表示モードです。 </param>
        /// <param name="recoveryBeats"> スキル発動時の攻撃硬直（拍数）です。 </param>
        /// <param name="justBonus"> スキル入力のJustの割合で効果を強くする設定です。nullの場合は既定値です。 </param>
        /// <param name="skillNumber"> 一覧で並べる順番に使うスキル番号です。 </param>
        public SkillTemplate(
            SkillId id,
            BeatType[] pattern,
            SkillType[] type,
            SkillLevel level,
            int cooldownNumerator,
            int cooldownDenominator,
            SkillEffectSpec effectSpec,
            IReadOnlyList<SkillEffectParameterGrowth> effectParameterGrowths,
            IReadOnlyList<int> levelUpCosts,
            string animationKey,
            string displayName,
            string skillDetail,
            string tips,
            Sprite icon,
            SkillEffectDisplayMode effectDisplayMode,
            AttackRecoveryBeats recoveryBeats,
            SkillJustBonus justBonus = null,
            int skillNumber = 0)
        {
            if (cooldownDenominator <= 0)
            {
                throw new ArgumentException("クールダウン時間の分母は0以下では設定できません。");
            }

            if (cooldownNumerator < 0)
            {
                throw new ArgumentException("クールダウンの分子は0未満では設定できません。");
            }

            Id = id;
            Pattern = pattern;
            CooldownBarRatio = (double)cooldownNumerator / cooldownDenominator;
            Type = type;
            Level = level;
            EffectSpec = effectSpec;
            EffectParameterGrowths = CopyEffectParameterGrowths(effectParameterGrowths);
            LevelUpCosts = CopyLevelUpCosts(levelUpCosts);
            AnimationKey = animationKey;
            DisplayName = displayName;
            SkillDetail = skillDetail;
            Tips = tips ?? string.Empty;
            Icon = icon;
            EffectDisplayMode = effectDisplayMode;
            RecoveryBeats = recoveryBeats;
            JustBonus = justBonus ?? SkillJustBonus.CreateDefault();
            SkillNumber = skillNumber;
        }

        /// <summary>
        ///     SkillDefinitionに変換する。
        /// </summary>
        /// <param name="bpm"> 変換時に使用するBPMです。 </param>
        /// <param name="currentLevel"> 反映する現在のスキルレベルです。未指定時はテンプレートの基準レベルのまま変化しません。 </param>
        /// <returns> 変換後のスキル定義です。 </returns>
        public SkillDefinition ToSkillDefinition(double bpm, int? currentLevel = null)
        {
            return new SkillDefinition(
                Id,
                new SkillPattern(new(Pattern)),
                Type,
                currentLevel.HasValue ? new SkillLevel(currentLevel.Value) : Level,
                CooldownBarRatio,
                GetEffectSpec(currentLevel),
                bpm,
                AnimationKey,
                RecoveryBeats,
                JustBonus);
        }

        /// <summary>
        ///     現在レベルに応じて成長させた効果定義を取得する。
        /// </summary>
        /// <param name="currentLevel"> 反映する現在のスキルレベルです。未指定時はテンプレートの基準レベルのまま変化しません。 </param>
        /// <returns> 成長後の効果定義です。 </returns>
        public SkillEffectSpec GetEffectSpec(int? currentLevel = null)
        {
            return BuildScaledEffectSpec(currentLevel);
        }

        /// <summary>
        ///     現在レベルから1つ上げるときの改造Pのコストの取得を試みる。
        /// </summary>
        /// <param name="currentLevel"> 現在のスキルレベルです。 </param>
        /// <param name="cost"> 取得したコストです。 </param>
        /// <returns> レベル上限に達していない場合はtrue。 </returns>
        public bool TryGetLevelUpCost(int currentLevel, out int cost)
        {
            if (currentLevel >= MaxLevel)
            {
                cost = 0;
                return false;
            }

            if (LevelUpCosts.Count == 0)
            {
                cost = DEFAULT_LEVEL_UP_COST;
                return true;
            }

            int index = Math.Max(0, currentLevel - Level.Value);
            cost = LevelUpCosts[index];
            return true;
        }

        /// <summary> 成長ステップが未設定の場合に適用するレベル上限の既定値です。 </summary>
        private const int DEFAULT_MAX_LEVEL = 10;

        /// <summary> コスト一覧が未設定の場合に適用する、レベルアップ1回あたりのコストです。 </summary>
        private const int DEFAULT_LEVEL_UP_COST = 1;

        /// <summary>
        ///     現在レベルに応じて効果パラメータを成長させた効果定義を構築する。
        ///     <para> 成長設定があるパラメータは、基準レベルからのレベルアップ回数分だけStepsを先頭から順に適用する。 </para>
        ///     <para> レベルアップ回数がそのパラメータのStep数を超える場合、超えた分は値を据え置く。 </para>
        /// </summary>
        /// <param name="currentLevel"> 現在のスキルレベルです。 </param>
        /// <returns> 成長後の効果定義です。基準レベル以下の場合は元の効果定義をそのまま返します。 </returns>
        private SkillEffectSpec BuildScaledEffectSpec(int? currentLevel)
        {
            if (!currentLevel.HasValue || currentLevel.Value <= Level.Value)
            {
                return EffectSpec;
            }

            IReadOnlyList<SkillEffectParameter> parameters = EffectSpec.Parameters;
            SkillEffectParameter[] scaledParameters = new SkillEffectParameter[parameters.Count];
            for (int i = 0; i < parameters.Count; i++)
            {
                SkillEffectParameter parameter = parameters[i];
                double value = TryGetGrowth(parameter.Id, out SkillEffectParameterGrowth growth)
                    ? ApplyGrowth(growth, parameter.Value, currentLevel.Value)
                    : parameter.Value;
                scaledParameters[i] = new SkillEffectParameter(parameter.Id, value, parameter.DisplayFormat);
            }

            return new SkillEffectSpec(
                EffectSpec.EffectType,
                EffectSpec.TargetingType,
                scaledParameters,
                EffectSpec.ReapplyPolicy,
                EffectSpec.SkillNormalAttackDamagePolicy);
        }

        /// <summary>
        ///     レベルアップ回数分だけ、成長ステップを先頭から順に適用する。
        /// </summary>
        /// <param name="growth"> 対象パラメータの成長設定です。 </param>
        /// <param name="baseValue"> 基準レベルでの値です。 </param>
        /// <param name="currentLevel"> 現在のスキルレベルです。 </param>
        /// <returns> 成長後の値です。 </returns>
        private double ApplyGrowth(SkillEffectParameterGrowth growth, double baseValue, int currentLevel)
        {
            int levelUpCount = currentLevel - Level.Value;
            IReadOnlyList<SkillEffectParameterGrowthStep> steps = growth.Steps;
            int appliedCount = Math.Min(levelUpCount, steps.Count);

            double value = baseValue;
            for (int i = 0; i < appliedCount; i++)
            {
                value = steps[i].ApplyTo(value);
            }

            return value;
        }

        /// <summary>
        ///     指定したパラメータの成長設定の取得を試みる。
        /// </summary>
        /// <param name="parameterId"> パラメータ識別子です。 </param>
        /// <param name="growth"> 取得した成長設定です。 </param>
        /// <returns> 成長設定が存在する場合はtrue。 </returns>
        private bool TryGetGrowth(SkillEffectParameterId parameterId, out SkillEffectParameterGrowth growth)
        {
            for (int i = 0; i < EffectParameterGrowths.Count; i++)
            {
                if (EffectParameterGrowths[i].ParameterId != parameterId)
                {
                    continue;
                }

                growth = EffectParameterGrowths[i];
                return true;
            }

            growth = default;
            return false;
        }

        /// <summary>
        ///     コスト一覧の件数、または成長ステップの最大件数からこのスキルのレベル上限を算出する。
        /// </summary>
        /// <returns> レベル上限です。コスト一覧も成長ステップも無ければ既定値を返します。 </returns>
        private int ComputeMaxLevel()
        {
            if (LevelUpCosts.Count > 0)
            {
                return Level.Value + LevelUpCosts.Count;
            }

            int maxStepCount = 0;
            for (int i = 0; i < EffectParameterGrowths.Count; i++)
            {
                int stepCount = EffectParameterGrowths[i].Steps.Count;
                if (stepCount > maxStepCount)
                {
                    maxStepCount = stepCount;
                }
            }

            return maxStepCount > 0 ? Level.Value + maxStepCount : DEFAULT_MAX_LEVEL;
        }

        /// <summary>
        ///     レベルアップのコスト一覧を複製し、負の値が無いことを検証する。
        /// </summary>
        /// <param name="levelUpCosts"> 複製元です。 </param>
        /// <returns> 複製した配列です。 </returns>
        /// <exception cref="ArgumentException"></exception>
        private static int[] CopyLevelUpCosts(IReadOnlyList<int> levelUpCosts)
        {
            if (levelUpCosts == null || levelUpCosts.Count == 0)
            {
                return Array.Empty<int>();
            }

            int[] result = new int[levelUpCosts.Count];
            for (int i = 0; i < levelUpCosts.Count; i++)
            {
                if (levelUpCosts[i] < 0)
                {
                    throw new ArgumentException("レベルアップのコストは0未満では設定できません。");
                }

                result[i] = levelUpCosts[i];
            }

            return result;
        }

        /// <summary>
        ///     成長設定一覧を複製し、重複を検証する。
        /// </summary>
        /// <param name="effectParameterGrowths"> 複製元です。 </param>
        /// <returns> 複製した配列です。 </returns>
        /// <exception cref="ArgumentException"></exception>
        private static SkillEffectParameterGrowth[] CopyEffectParameterGrowths(
            IReadOnlyList<SkillEffectParameterGrowth> effectParameterGrowths)
        {
            if (effectParameterGrowths == null || effectParameterGrowths.Count == 0)
            {
                return Array.Empty<SkillEffectParameterGrowth>();
            }

            SkillEffectParameterGrowth[] result = new SkillEffectParameterGrowth[effectParameterGrowths.Count];
            HashSet<SkillEffectParameterId> ids = new();
            for (int i = 0; i < effectParameterGrowths.Count; i++)
            {
                SkillEffectParameterGrowth growth = effectParameterGrowths[i];
                if (!ids.Add(growth.ParameterId))
                {
                    throw new ArgumentException(
                        $"効果パラメータ成長設定が重複しています。ParameterId: {growth.ParameterId}",
                        nameof(effectParameterGrowths));
                }

                result[i] = growth;
            }

            return result;
        }
    }
}
