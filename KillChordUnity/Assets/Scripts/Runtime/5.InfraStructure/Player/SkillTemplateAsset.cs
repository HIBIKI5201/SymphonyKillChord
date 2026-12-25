using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.Utility.Identity;
using KillChord.Runtime.View.Persistent.Localization;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace KillChord.Runtime.InfraStructure.Player
{
    /// <summary>
    ///     スキルデータの設定を保持するScriptableObject。
    /// </summary>
    [CreateAssetMenu(fileName = "SkillTemplate", menuName = "Game/SkillTemplate")]
    public class SkillTemplateAsset : ScriptableObject
    {
        /// <summary> スキルIDです。 </summary>
        public SkillId Id => new SkillId(_id.Id);

        /// <summary> 表示名です。 </summary>
        public string DisplayName => _displayName;

        /// <summary> スキル詳細です。 </summary>
        public string SkillDetail => _skillDetail;

        /// <summary> 改造画面に表示するスキルTipsです。 </summary>
        public string Tips => _tips;

        /// <summary> アウトゲーム画面で表示するスキルアイコンです。 </summary>
        public Sprite Icon => _icon;

        /// <summary> アウトゲーム画面でのスキル効果表示モードです。 </summary>
        public SkillEffectDisplayMode EffectDisplayMode => _effectDisplayMode;

        /// <summary> 入力パターンです。 </summary>
        public BeatType[] Pattern => _pattern;

        /// <summary> クールダウンの分子です。 </summary>
        public int CooldownNumerator => _cooldownNumerator;

        /// <summary> クールダウンの分母です。 </summary>
        public int CooldownDenominator => _cooldownDenominator;

        /// <summary> スキルの種類です。 </summary>
        public SkillType[] SkillType => _skillType;

        /// <summary> スキルのレベルです。 </summary>
        public SkillLevel Level => new SkillLevel(_level);

        /// <summary> 効果定義です。 </summary>
        public SkillEffectSpec EffectSpec => new SkillEffectSpec(
            _skillEffectType,
            _skillTargetingType,
            BuildEffectParameters(),
            _statusEffectReapplyPolicy,
            _skillNormalAttackDamagePolicy);

        /// <summary> レベルアップ時の効果パラメータ成長設定一覧です。 </summary>
        public SkillEffectParameterGrowth[] EffectParameterGrowths => BuildEffectParameterGrowths();

        /// <summary> アニメーションキーです。 </summary>
        public string AnimationKey => _animationKey;

        /// <summary>
        ///     Domain層のSkillDataに変換する。
        /// </summary>
        /// <returns> Domain層のテンプレートです。 </returns>
        public SkillTemplate ToDomain()
        {
            return new SkillTemplate(
                Id, _pattern, _skillType, Level, _cooldownNumerator, _cooldownDenominator,
                EffectSpec, EffectParameterGrowths, _levelUpCosts, _animationKey,
                MasterTextLocalizer.Localize(_displayName), MasterTextLocalizer.Localize(_skillDetail), MasterTextLocalizer.Localize(_tips), _icon, _effectDisplayMode,
                new AttackRecoveryBeats(_recoveryBeats),
                BuildJustBonus(),
                _skillNumber);
        }

        /// <summary> スキルの攻撃硬直の既定値（拍数）。設定していないスキルはこの値を使う。 </summary>
        private const float DEFAULT_RECOVERY_BEATS = 0.25f;

        [SerializeField, Tooltip("スキルIDです。")]
        [SourceDataCollection("Skill")]
        private DataID _id;

        [SerializeField, Min(0), Tooltip("スキル番号です。改造画面の一覧はこの番号の小さい順に並びます。IDの末尾の数字と同じ値にしてください。")]
        private int _skillNumber;

        [SerializeField, Tooltip("スキル表示名です。")] private string _displayName;

        [SerializeField, Tooltip("入力パターンです。")] private BeatType[] _pattern;

        [SerializeField, Tooltip("アウトゲーム画面で表示するスキルアイコンです。")]
        private Sprite _icon;

        [SerializeField, TextArea, Tooltip("スキル詳細です。")] private string _skillDetail;

        [SerializeField, TextArea, Tooltip("改造画面に表示するスキルTipsです。空欄の場合は表示しません。")]
        private string _tips;

        [SerializeField, Tooltip("アウトゲーム画面でのスキル効果表示モードです。")]
        private SkillEffectDisplayMode _effectDisplayMode;

        [SerializeField, Tooltip("効果処理と説明文で共有する数値パラメータです。")]
        private SkillEffectParameterSetting[] _effectParameters = Array.Empty<SkillEffectParameterSetting>();

        [SerializeField, Tooltip("レベルアップ時に成長させるパラメータのみ設定してください。未設定のパラメータは変化しません。")]
        private SkillEffectParameterGrowthSetting[] _effectParameterGrowths = Array.Empty<SkillEffectParameterGrowthSetting>();

        [SerializeField, Min(0), Tooltip("レベルアップ1回ごとの改造Pのコストです。先頭が基準レベルから1つ上げるときのコストで、件数がレベルアップできる回数(上限)になります。空の場合は成長ステップの件数が上限になり、コストは1回1です。")]
        private int[] _levelUpCosts = { 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 };

        [SerializeField, Tooltip("スキルの種類です。")]
        private SkillType[] _skillType;

        [SerializeField, Min(0), Tooltip("スキルのレベルです。")]
        private int _level;

        [SerializeField, Min(0), Tooltip("小節単位で表すクールダウン時間の分子です。")]
        private int _cooldownNumerator = 1;

        [SerializeField, Min(1), FormerlySerializedAs("_cooldownDenomimator"), Tooltip("小節単位で表すクールダウン時間の分母です。")]
        private int _cooldownDenominator = 1;

        [SerializeField, Tooltip("スキル効果の識別子です。")]
        private SkillEffectType _skillEffectType;

        [SerializeField, Tooltip("スキル対象の解決ルールです。")]
        private SkillTargetingType _skillTargetingType;

        [SerializeField, Tooltip("状態効果の再付与ポリシーです。")]
        private StatusEffectReapplyPolicy _statusEffectReapplyPolicy = StatusEffectReapplyPolicy.Ignore;

        [SerializeField, Tooltip("スキル発動時の通常攻撃ダメージの計算ポリシーです。")]
        private SkillNormalAttackDamagePolicy _skillNormalAttackDamagePolicy = SkillNormalAttackDamagePolicy.Apply;

        [SerializeField, Tooltip("スキル発動時に再生するアニメーションキー。空なら通常攻撃アニメーションを使う。")]
        private string _animationKey;

        [SerializeField, Min(0f), Tooltip("スキル発動時の攻撃硬直（拍数）。通常攻撃の硬直の代わりに使い、この間は移動・攻撃できない。")]
        private float _recoveryBeats = DEFAULT_RECOVERY_BEATS;

        [SerializeField, Min(0f), Tooltip("Justボーナス：コマンドを全部通常で入力したときの効果の割合（1で100%）。")]
        private float _justBonusBaseRate = SkillJustBonus.DEFAULT_BASE_RATE;

        [SerializeField, Min(0f), Tooltip("Justボーナス：コマンドを全部Justで入力したときの効果の割合（2で200%）。基準の割合以上にする。その間はJustの数の割合で直線的に決まる。")]
        private float _justBonusMaxRate = SkillJustBonus.DEFAULT_MAX_RATE;

        [SerializeField, Tooltip("Justボーナスで強くするパラメータ。空欄の場合は、レベルアップで成長するパラメータ（成長設定が無ければダメージ倍率）を強くする。")]
        private SkillEffectParameterId[] _justBonusTargetParameters = Array.Empty<SkillEffectParameterId>();

        /// <summary>
        ///     Inspector 設定からドメイン用パラメータ一覧を構築します。
        /// </summary>
        /// <returns> ドメイン用パラメータ一覧です。 </returns>
        private SkillEffectParameter[] BuildEffectParameters()
        {
            if (_effectParameters == null || _effectParameters.Length == 0)
            {
                return Array.Empty<SkillEffectParameter>();
            }

            SkillEffectParameter[] result = new SkillEffectParameter[_effectParameters.Length];
            for (int i = 0; i < _effectParameters.Length; i++)
            {
                result[i] = _effectParameters[i].ToDomain();
            }

            return result;
        }

        /// <summary>
        ///     Inspector 設定からスキル入力のJustボーナスを構築します。
        /// </summary>
        /// <returns> Justボーナスの設定です。 </returns>
        private SkillJustBonus BuildJustBonus()
        {
            if (_justBonusTargetParameters != null && _justBonusTargetParameters.Length > 0)
            {
                return new SkillJustBonus(_justBonusBaseRate, _justBonusMaxRate, _justBonusTargetParameters);
            }

            // 指定が無い場合は、スキルの主な値として、レベルアップで成長するパラメータを強くする。
            List<SkillEffectParameterId> targets = new();
            if (_effectParameterGrowths != null)
            {
                for (int i = 0; i < _effectParameterGrowths.Length; i++)
                {
                    targets.Add(_effectParameterGrowths[i].Id);
                }
            }

            if (targets.Count == 0)
            {
                targets.Add(SkillEffectParameterId.DamageMultiplier);
            }

            return new SkillJustBonus(_justBonusBaseRate, _justBonusMaxRate, targets);
        }

        /// <summary>
        ///     Inspector 設定からドメイン用パラメータ成長設定一覧を構築します。
        /// </summary>
        /// <returns> ドメイン用パラメータ成長設定一覧です。 </returns>
        private SkillEffectParameterGrowth[] BuildEffectParameterGrowths()
        {
            if (_effectParameterGrowths == null || _effectParameterGrowths.Length == 0)
            {
                return Array.Empty<SkillEffectParameterGrowth>();
            }

            SkillEffectParameterGrowth[] result = new SkillEffectParameterGrowth[_effectParameterGrowths.Length];
            for (int i = 0; i < _effectParameterGrowths.Length; i++)
            {
                result[i] = _effectParameterGrowths[i].ToDomain();
            }

            return result;
        }

        /// <summary>
        ///     スキル効果のパラメーター1件の設定。
        /// </summary>
        [Serializable]
        private struct SkillEffectParameterSetting
        {
            /// <summary> パラメータ識別子です。 </summary>
            public SkillEffectParameterId Id => _id;

            /// <summary> ゲーム処理で使用する値です。 </summary>
            public double Value => _value;

            /// <summary> 画面表示時の形式です。 </summary>
            public SkillEffectValueFormat DisplayFormat => _displayFormat;

            /// <summary>
            ///     ドメイン用パラメータへ変換します。
            /// </summary>
            /// <returns> ドメイン用パラメータです。 </returns>
            public SkillEffectParameter ToDomain()
            {
                return new SkillEffectParameter(_id, _value, _displayFormat);
            }

            [SerializeField, Tooltip("効果パラメータの識別子です。")]
            private SkillEffectParameterId _id;

            [SerializeField, Tooltip("ゲーム処理で使用する値です。")]
            private double _value;

            [SerializeField, Tooltip("アウトゲーム画面での表示形式です。")]
            private SkillEffectValueFormat _displayFormat;
        }

        /// <summary>
        ///     スキルレベルに応じたパラメーターの成長設定。
        /// </summary>
        [Serializable]
        private struct SkillEffectParameterGrowthSetting
        {
            /// <summary> 成長対象のパラメータ識別子です。 </summary>
            public SkillEffectParameterId Id => _id;

            /// <summary> レベル遷移ごとの成長ステップ一覧です。 </summary>
            public SkillEffectParameterGrowthStepSetting[] Steps => _steps;

            /// <summary>
            ///     ドメイン用パラメータ成長設定へ変換します。
            /// </summary>
            /// <returns> ドメイン用パラメータ成長設定です。 </returns>
            public SkillEffectParameterGrowth ToDomain()
            {
                return new SkillEffectParameterGrowth(_id, BuildSteps());
            }

            [SerializeField, Tooltip("成長対象の効果パラメータの識別子です。")]
            private SkillEffectParameterId _id;

            [SerializeField, Tooltip("レベル遷移ごとの成長ステップです。未設定の遷移には既定値(乗算×1.1)が適用されます。")]
            private SkillEffectParameterGrowthStepSetting[] _steps;

            /// <summary>
            ///     ドメイン用成長ステップ一覧を構築します。
            /// </summary>
            /// <returns> ドメイン用成長ステップ一覧です。 </returns>
            private SkillEffectParameterGrowthStep[] BuildSteps()
            {
                if (_steps == null || _steps.Length == 0)
                {
                    return Array.Empty<SkillEffectParameterGrowthStep>();
                }

                SkillEffectParameterGrowthStep[] result = new SkillEffectParameterGrowthStep[_steps.Length];
                for (int i = 0; i < _steps.Length; i++)
                {
                    result[i] = _steps[i].ToDomain();
                }

                return result;
            }
        }

        /// <summary>
        ///     パラメーターの成長1段階分の設定。
        /// </summary>
        [Serializable]
        public struct SkillEffectParameterGrowthStepSetting
        {
            /// <summary> 成長方式です。 </summary>
            public SkillEffectParameterGrowthType GrowthType => _growthType;

            /// <summary> 加算量または乗算倍率です。 </summary>
            public double GrowthValue => _growthValue;

            /// <summary>
            ///     ドメイン用成長ステップへ変換します。
            /// </summary>
            /// <returns> ドメイン用成長ステップです。 </returns>
            public SkillEffectParameterGrowthStep ToDomain()
            {
                return new SkillEffectParameterGrowthStep(_growthType, _growthValue);
            }

            [SerializeField, Tooltip("成長方式です(加算/乗算)。")]
            private SkillEffectParameterGrowthType _growthType;

            [SerializeField, Tooltip(
                "この1回分のレベルアップでの加算量(加算方式)または乗算倍率(乗算方式)です。" +
                "新規追加時に既定値が反映されない場合は、乗算なら1.1、加算なら25を目安に設定してください。")]
            private double _growthValue;
        }
    }
}
