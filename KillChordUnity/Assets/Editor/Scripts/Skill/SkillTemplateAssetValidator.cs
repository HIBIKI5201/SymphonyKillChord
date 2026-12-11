using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.InfraStructure.Player;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace KillChord.Editor.Skill
{
    /// <summary>
    ///     SkillTemplateAssetの表示設定と成長設定の入力内容を検証するクラス。
    ///     ランタイムのアセットに検証処理を持たせないよう、エディタ側でシリアライズされた値を読んで検証する。
    /// </summary>
    internal static class SkillTemplateAssetValidator
    {
        /// <summary>
        ///     表示設定と成長設定を検証し、問題をコンソールへ出す。
        /// </summary>
        /// <param name="asset"> 検証するスキルテンプレート。 </param>
        public static void Validate(SkillTemplateAsset asset)
        {
            if (asset == null)
            {
                return;
            }

            SerializedObject serializedObject = new(asset);
            List<ParameterValue> parameters = ReadParameters(serializedObject);
            ValidateDisplaySettings(asset, parameters);
            ValidateGrowthSettings(asset, serializedObject, parameters);
        }

        private const string EFFECT_PARAMETER_PLACEHOLDER_PATTERN = "\\{([^{}]+)\\}";
        private const int PLACEHOLDER_ID_GROUP = 1;

        /// <summary>
        ///     効果パラメーターのシリアライズされた値を読む。
        /// </summary>
        /// <param name="serializedObject"> スキルテンプレートのSerializedObject。 </param>
        /// <returns> 効果パラメーターの一覧。 </returns>
        private static List<ParameterValue> ReadParameters(SerializedObject serializedObject)
        {
            List<ParameterValue> result = new();
            SerializedProperty parameters = serializedObject.FindProperty("_effectParameters");
            if (parameters == null)
            {
                return result;
            }

            for (int i = 0; i < parameters.arraySize; i++)
            {
                SerializedProperty parameter = parameters.GetArrayElementAtIndex(i);
                result.Add(new ParameterValue(
                    (SkillEffectParameterId)parameter.FindPropertyRelative("_id").intValue,
                    parameter.FindPropertyRelative("_value").doubleValue,
                    (SkillEffectValueFormat)parameter.FindPropertyRelative("_displayFormat").intValue));
            }

            return result;
        }

        /// <summary>
        ///     表示名、説明テンプレート、数値パラメータの整合性を検証する。
        /// </summary>
        /// <param name="asset"> ログの文脈にするスキルテンプレート。 </param>
        /// <param name="parameters"> 効果パラメーターの一覧。 </param>
        private static void ValidateDisplaySettings(
            SkillTemplateAsset asset,
            IReadOnlyList<ParameterValue> parameters)
        {
            // 表示名と効果説明の設定漏れを確認する。コマンドのみ表示するスキルは効果説明を確認しない。
            if (string.IsNullOrWhiteSpace(asset.DisplayName))
            {
                Debug.LogWarning($"[{nameof(SkillTemplateAsset)}] 表示名が設定されていません。", asset);
            }

            if (asset.EffectDisplayMode == SkillEffectDisplayMode.ComboOnly)
            {
                return;
            }

            string skillDetail = asset.SkillDetail;
            if (string.IsNullOrWhiteSpace(skillDetail))
            {
                Debug.LogWarning($"[{nameof(SkillTemplateAsset)}] 効果説明テンプレートが設定されていません。", asset);
                return;
            }

            // 効果パラメーターの重複・不正な値・説明文で使われていないものを確認する。
            HashSet<SkillEffectParameterId> ids = new();
            for (int i = 0; i < parameters.Count; i++)
            {
                ParameterValue parameter = parameters[i];
                if (!ids.Add(parameter.Id))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 効果パラメータが重複しています。ParameterId: {parameter.Id}",
                        asset);
                }

                if (double.IsNaN(parameter.Value) || double.IsInfinity(parameter.Value))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 効果パラメータには有限値を指定してください。ParameterId: {parameter.Id}",
                        asset);
                }

                if ((parameter.DisplayFormat == SkillEffectValueFormat.Integer ||
                     parameter.DisplayFormat == SkillEffectValueFormat.Count) &&
                    parameter.Value != Math.Truncate(parameter.Value))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 整数表示のパラメータに小数が設定されています。ParameterId: {parameter.Id}",
                        asset);
                }

                string placeholder = $"{{{parameter.Id}}}";
                if (!skillDetail.Contains(placeholder))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 説明文で使用されていないパラメータです。ParameterId: {parameter.Id}",
                        asset);
                }
            }

            // 説明文のプレースホルダーに対応するパラメーターがあるかを確認する。
            MatchCollection placeholderMatches = Regex.Matches(skillDetail, EFFECT_PARAMETER_PLACEHOLDER_PATTERN);
            for (int i = 0; i < placeholderMatches.Count; i++)
            {
                string idText = placeholderMatches[i].Groups[PLACEHOLDER_ID_GROUP].Value;
                if (!Enum.TryParse(idText, out SkillEffectParameterId id) || !ids.Contains(id))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] プレースホルダーに対応するパラメータがありません。ParameterId: {idText}",
                        asset);
                }
            }
        }

        /// <summary>
        ///     効果パラメータ成長設定の整合性を検証する。
        /// </summary>
        /// <param name="asset"> ログの文脈にするスキルテンプレート。 </param>
        /// <param name="serializedObject"> スキルテンプレートのSerializedObject。 </param>
        /// <param name="parameters"> 効果パラメーターの一覧。 </param>
        private static void ValidateGrowthSettings(
            SkillTemplateAsset asset,
            SerializedObject serializedObject,
            IReadOnlyList<ParameterValue> parameters)
        {
            SerializedProperty growths = serializedObject.FindProperty("_effectParameterGrowths");
            if (growths == null)
            {
                return;
            }

            HashSet<SkillEffectParameterId> parameterIds = new();
            for (int i = 0; i < parameters.Count; i++)
            {
                parameterIds.Add(parameters[i].Id);
            }

            HashSet<SkillEffectParameterId> growthIds = new();
            int expectedStepCount = -1;
            // 成長設定の重複と、存在しないパラメーターへの設定を確認する。
            for (int i = 0; i < growths.arraySize; i++)
            {
                SerializedProperty growth = growths.GetArrayElementAtIndex(i);
                SkillEffectParameterId growthId = (SkillEffectParameterId)growth.FindPropertyRelative("_id").intValue;
                if (!growthIds.Add(growthId))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 効果パラメータ成長設定が重複しています。ParameterId: {growthId}",
                        asset);
                }

                if (!parameterIds.Contains(growthId))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 効果パラメータに存在しないIDへ成長設定がされています。ParameterId: {growthId}",
                        asset);
                }

                SerializedProperty steps = growth.FindPropertyRelative("_steps");
                ValidateGrowthSteps(asset, growthId, steps);

                // 成長の段階数がパラメーター間で揃っているかを確認する。
                int stepCount = steps?.arraySize ?? 0;
                if (stepCount == 0)
                {
                    continue;
                }

                if (expectedStepCount < 0)
                {
                    expectedStepCount = stepCount;
                }
                else if (stepCount != expectedStepCount)
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] パラメータ間でStep数が一致していません。" +
                        $"ParameterId: {growthId} ({stepCount}件) が他のパラメータ({expectedStepCount}件)と異なります。" +
                        "Step数は全パラメータで揃えることを推奨します。",
                        asset);
                }
            }
        }

        /// <summary>
        ///     成長パラメータ1件分の成長ステップを検証する。
        /// </summary>
        /// <param name="asset"> ログの文脈にするスキルテンプレート。 </param>
        /// <param name="growthId"> 成長対象の効果パラメータの識別子。 </param>
        /// <param name="steps"> 成長ステップの配列のプロパティ。 </param>
        private static void ValidateGrowthSteps(
            SkillTemplateAsset asset,
            SkillEffectParameterId growthId,
            SerializedProperty steps)
        {
            if (steps == null)
            {
                return;
            }

            // 各段階の成長値が有効かを確認する。
            for (int i = 0; i < steps.arraySize; i++)
            {
                SerializedProperty step = steps.GetArrayElementAtIndex(i);
                double growthValue = step.FindPropertyRelative("_growthValue").doubleValue;
                SkillEffectParameterGrowthType growthType =
                    (SkillEffectParameterGrowthType)step.FindPropertyRelative("_growthType").intValue;
                if (double.IsNaN(growthValue) || double.IsInfinity(growthValue))
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 成長値には有限値を指定してください。" +
                        $"ParameterId: {growthId}, StepIndex: {i}",
                        asset);
                }

                if (growthValue == 0)
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 成長値が0のため、このステップでは値が変化しません。" +
                        $"ParameterId: {growthId}, StepIndex: {i}",
                        asset);
                }

                if (growthType == SkillEffectParameterGrowthType.Multiplicative && growthValue <= 0)
                {
                    Debug.LogWarning(
                        $"[{nameof(SkillTemplateAsset)}] 乗算方式の成長値は0より大きい値を指定してください。" +
                        $"ParameterId: {growthId}, StepIndex: {i}",
                        asset);
                }
            }
        }

        /// <summary>
        ///     検証に使う効果パラメーター1件分の値。
        /// </summary>
        private readonly struct ParameterValue
        {
            public ParameterValue(SkillEffectParameterId id, double value, SkillEffectValueFormat displayFormat)
            {
                Id = id;
                Value = value;
                DisplayFormat = displayFormat;
            }

            /// <summary> 効果パラメータの識別子。 </summary>
            public SkillEffectParameterId Id { get; }

            /// <summary> ゲーム処理で使用する値。 </summary>
            public double Value { get; }

            /// <summary> アウトゲーム画面での表示形式。 </summary>
            public SkillEffectValueFormat DisplayFormat { get; }
        }
    }
}
