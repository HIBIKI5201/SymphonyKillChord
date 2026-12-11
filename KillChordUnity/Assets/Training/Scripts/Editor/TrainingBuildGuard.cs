using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KillChord.Training.Editor
{
    /// <summary>
    ///     研修コード・研修アセットがプレイヤービルドへ混入していないかを、ビルド開始前に検査します。
    /// </summary>
    public sealed class TrainingBuildGuard : IPreprocessBuildWithReport
    {
        /// <summary> 他のビルド前処理より先に検査する実行順です。 </summary>
        public int callbackOrder => VALIDATION_ORDER;

        /// <summary>
        ///     ビルド開始前に研修領域の混入を検査します。
        /// </summary>
        /// <param name="report"> ビルドレポートです。 </param>
        /// <exception cref="BuildFailedException"> 研修領域の混入を検出した場合に送出されます。 </exception>
        public void OnPreprocessBuild(BuildReport report)
        {
            List<string> errors = CollectErrors();
            if (errors.Count == 0)
            {
                return;
            }

            throw new BuildFailedException(CreateErrorMessage(errors));
        }

        /// <summary>
        ///     研修領域の混入を検査し、問題の一覧を作る。メニューからの自己診断と共用する。
        /// </summary>
        /// <returns> 検出した問題の一覧です。 </returns>
        internal static List<string> CollectErrors()
        {
            List<string> errors = new();
            errors.AddRange(CollectTrainingScenesInBuildSettings());
            errors.AddRange(CollectResourcesFoldersUnderTraining());
            errors.AddRange(CollectProductionReferencesToTraining());
            return errors;
        }

        /// <summary>
        ///     問題の一覧をログ表示用メッセージに変換する。メニューからの自己診断と共用する。
        /// </summary>
        /// <param name="errors"> 検出した問題の一覧です。 </param>
        /// <returns> ログ表示用メッセージです。 </returns>
        internal static string CreateErrorMessage(List<string> errors)
        {
            return $"[{nameof(TrainingBuildGuard)}] 研修領域の混入を検出しました。\n- "
                + string.Join("\n- ", errors);
        }

        private const int VALIDATION_ORDER = -200;
        private const string TRAINING_ROOT = "Assets/Training/";
        private const string TRAINING_ASMDEF_PREFIX = "KillChord.Training.";

        /// <summary>
        ///     Build Settings の有効シーンに研修シーンが含まれていないかを検査する。
        /// </summary>
        /// <returns> 検出した問題の一覧です。 </returns>
        private static List<string> CollectTrainingScenesInBuildSettings()
        {
            string[] trainingScenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .Where(IsTrainingPath)
                .ToArray();

            if (trainingScenes.Length == 0)
            {
                return new List<string>();
            }

            return new List<string>
            {
                "Build Settings の有効シーンに研修シーンが含まれています: " + string.Join(", ", trainingScenes),
            };
        }

        /// <summary>
        ///     Assets/Training/ 配下に Resources フォルダが存在しないかを検査する。
        /// </summary>
        /// <returns> 検出した問題の一覧です。 </returns>
        private static List<string> CollectResourcesFoldersUnderTraining()
        {
            if (!Directory.Exists(TRAINING_ROOT))
            {
                return new List<string>();
            }

            string[] resourcesFolders = Directory.GetDirectories(TRAINING_ROOT, "Resources", SearchOption.AllDirectories);
            if (resourcesFolders.Length == 0)
            {
                return new List<string>();
            }

            return new List<string>
            {
                "Assets/Training/ 配下に Resources フォルダが存在します: " + string.Join(", ", resourcesFolders),
            };
        }

        /// <summary>
        ///     本番 .asmdef の references に研修アセンブリが含まれていないかを検査する。
        /// </summary>
        /// <returns> 検出した問題の一覧です。 </returns>
        private static List<string> CollectProductionReferencesToTraining()
        {
            List<string> errors = new();
            string[] asmdefPaths = Directory.GetFiles("Assets", "*.asmdef", SearchOption.AllDirectories)
                .Where(path => !IsTrainingPath(path))
                .ToArray();

            foreach (string asmdefPath in asmdefPaths)
            {
                string json = File.ReadAllText(asmdefPath);
                AsmdefReferences definition = JsonUtility.FromJson<AsmdefReferences>(json);
                string[] trainingReferences = (definition.references ?? Array.Empty<string>())
                    .Where(reference => reference != null && reference.StartsWith(TRAINING_ASMDEF_PREFIX, StringComparison.Ordinal))
                    .ToArray();

                if (trainingReferences.Length > 0)
                {
                    errors.Add($"{asmdefPath} が研修アセンブリを参照しています: {string.Join(", ", trainingReferences)}");
                }
            }

            return errors;
        }

        /// <summary>
        ///     パスが Assets/Training/ 配下かを判定する。
        /// </summary>
        /// <param name="path"> 検査対象のパスです。 </param>
        /// <returns> Assets/Training/ 配下の場合は true です。 </returns>
        private static bool IsTrainingPath(string path)
        {
            return path != null && path.Replace('\\', '/').StartsWith(TRAINING_ROOT, StringComparison.Ordinal);
        }

        /// <summary>
        ///     .asmdef の references フィールドだけを読み取るための最小限の DTO。
        /// </summary>
        [Serializable]
        private sealed class AsmdefReferences
        {
            public string[] references = Array.Empty<string>();
        }
    }
}
