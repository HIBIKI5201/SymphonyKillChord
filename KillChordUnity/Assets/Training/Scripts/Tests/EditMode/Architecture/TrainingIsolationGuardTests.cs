using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assemblies;

namespace KillChord.Training.Tests.EditMode.Architecture
{
    /// <summary>
    ///     研修領域（Assets/Training/）の隔離規則を自動検証します。
    ///     <para> 本番と研修の双方向アセンブリ隔離、レイヤー依存方向、Pure C# 制約、Resources・Build Settings・AddComponentMenu 規約を検査する。 </para>
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed partial class TrainingIsolationGuardTests
    {
        /// <summary>
        ///     本番アセンブリが研修アセンブリを参照していないことを確認する。
        /// </summary>
        [Test]
        public void ProductionAssemblies_DoNotReference_TrainingAssemblies()
        {
            List<string> violations = new();
            foreach (AsmdefRecord record in LoadAllAsmdefRecords().Where(record => !record.IsTraining))
            {
                string[] trainingReferences = record.References
                    .Where(reference => reference.StartsWith(TRAINING_PREFIX, StringComparison.Ordinal))
                    .ToArray();

                if (trainingReferences.Length > 0)
                {
                    violations.Add($"{record.Path} が研修アセンブリを参照: {string.Join(", ", trainingReferences)}");
                }
            }

            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        /// <summary>
        ///     研修アセンブリが、許可された研修内アセンブリと外部パッケージのホワイトリストだけを参照していることを確認する。
        /// </summary>
        [Test]
        public void TrainingAssemblies_OnlyReference_WhitelistedTargets()
        {
            List<string> violations = new();
            foreach (AsmdefRecord record in LoadAllAsmdefRecords().Where(record => record.IsTraining))
            {
                string[] disallowed = record.References
                    .Where(reference => !reference.StartsWith(TRAINING_PREFIX, StringComparison.Ordinal))
                    .Where(reference => !ALLOWED_EXTERNAL_REFERENCES.Contains(reference))
                    .ToArray();

                if (disallowed.Length > 0)
                {
                    violations.Add($"{record.Name} が未許可の参照を持つ: {string.Join(", ", disallowed)}");
                }

                string[] disallowedPrecompiled = record.PrecompiledReferences
                    .Where(reference => !ALLOWED_PRECOMPILED_REFERENCES.Contains(reference))
                    .ToArray();

                if (disallowedPrecompiled.Length > 0)
                {
                    violations.Add($"{record.Name} が未許可の precompiledReferences を持つ: {string.Join(", ", disallowedPrecompiled)}");
                }
            }

            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        /// <summary>
        ///     Sample / Capstone の6レイヤーが、下位層から上位層への参照のみを行っていることを確認する。
        ///     併せて、Capstone が Sample・Basics を参照していないことを確認する（設計計画書 3.2 注記）。
        /// </summary>
        [Test]
        public void LayerAssemblies_RespectDependencyDirection()
        {
            Dictionary<string, AsmdefRecord> recordsByName = LoadAllAsmdefRecords().ToDictionary(record => record.Name);
            List<string> violations = new();

            foreach (AsmdefRecord record in recordsByName.Values)
            {
                string family = GetLayerFamilyPrefix(record.Name);
                if (family == null)
                {
                    continue;
                }

                string ownLayer = NormalizeLayerName(record.Name.Substring(family.Length));
                if (!LAYER_ALLOWED_DEPENDENCIES.TryGetValue(ownLayer, out HashSet<string> allowedLayers))
                {
                    continue;
                }

                foreach (string reference in record.References.Where(reference => reference.StartsWith(TRAINING_PREFIX, StringComparison.Ordinal)))
                {
                    string referenceFamily = GetLayerFamilyPrefix(reference);
                    if (referenceFamily == family)
                    {
                        string referencedLayer = NormalizeLayerName(reference.Substring(referenceFamily.Length));
                        if (LAYER_ALLOWED_DEPENDENCIES.ContainsKey(referencedLayer) && !allowedLayers.Contains(referencedLayer))
                        {
                            violations.Add($"{record.Name} が許可されていない層を参照: {reference}");
                        }

                        continue;
                    }

                    if (family == CAPSTONE_PREFIX
                        && (reference.StartsWith(SAMPLE_PREFIX, StringComparison.Ordinal) || reference == BASICS_ASMDEF_NAME))
                    {
                        violations.Add($"{record.Name}（Capstone）が Sample / Basics を参照: {reference}");
                    }
                }
            }

            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        /// <summary>
        ///     Pure C# 4層（Utility/Foundation, Domain, Application, Adaptor）が noEngineReferences: true を維持していることを確認する。
        /// </summary>
        [Test]
        public void PureCSharpLayers_Have_NoEngineReferencesTrue()
        {
            Dictionary<string, AsmdefRecord> recordsByName = LoadAllAsmdefRecords().ToDictionary(record => record.Name);
            List<string> violations = PURE_CSHARP_LAYER_ASMDEF_NAMES
                .Where(name => recordsByName.ContainsKey(name) && !recordsByName[name].NoEngineReferences)
                .Select(name => $"{name} の noEngineReferences が true ではない")
                .ToList();

            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        /// <summary>
        ///     全研修 .asmdef が autoReferenced: false であり、
        ///     Runtime 相当の研修 .asmdef（Editor・EditMode系テストを除く）が defineConstraints に UNITY_EDITOR を持つことを確認する。
        /// </summary>
        [Test]
        public void TrainingAssemblies_Have_AutoReferencedFalse_And_RuntimeAssembliesRequireUnityEditorConstraint()
        {
            List<string> violations = new();
            foreach (AsmdefRecord record in LoadAllAsmdefRecords().Where(record => record.IsTraining))
            {
                if (record.AutoReferenced)
                {
                    violations.Add($"{record.Name} の autoReferenced が false ではない");
                }

                bool isEditorOnlyAssembly = record.Name == EDITOR_ASMDEF_NAME
                    || EDITOR_ONLY_TEST_ASMDEF_NAMES.Contains(record.Name);

                if (!isEditorOnlyAssembly && !record.DefineConstraints.Contains("UNITY_EDITOR"))
                {
                    violations.Add($"{record.Name} の defineConstraints に UNITY_EDITOR が無い");
                }
            }

            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        /// <summary>
        ///     Assets/Training/ 配下に Resources フォルダが存在しないことを確認する。
        /// </summary>
        [Test]
        public void TrainingRoot_HasNo_ResourcesFolder()
        {
            if (!Directory.Exists(TRAINING_ROOT))
            {
                Assert.Inconclusive($"{TRAINING_ROOT} が存在しない。");
                return;
            }

            string[] resourcesFolders = Directory.GetDirectories(TRAINING_ROOT, "Resources", SearchOption.AllDirectories);
            Assert.IsEmpty(resourcesFolders, string.Join(", ", resourcesFolders));
        }

        /// <summary>
        ///     Build Settings の有効シーンに研修シーンが登録されていないことを確認する。
        /// </summary>
        [Test]
        public void BuildSettings_DoesNotContain_TrainingScenes()
        {
            string[] trainingScenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .Where(path => path != null && path.Replace('\\', '/').StartsWith(TRAINING_ROOT, StringComparison.Ordinal))
                .ToArray();

            Assert.IsEmpty(trainingScenes, string.Join(", ", trainingScenes));
        }

        /// <summary>
        ///     研修内の具象 MonoBehaviour に [AddComponentMenu] が付与されていることを確認する。
        ///     Work/Ch13_Guidelines（規約違反サンプル）と Basics/Starters（アンチパターン）は対象外とする。
        /// </summary>
        [Test]
        public void ConcreteMonoBehaviours_InTraining_Have_AddComponentMenu()
        {
            Type monoBehaviourType = typeof(MonoBehaviour);
            List<string> violations = new();

            foreach (Assembly assembly in CurrentAssemblies.GetLoadedAssemblies())
            {
                string assemblyName = assembly.GetName().Name;
                if (!assemblyName.StartsWith(TRAINING_PREFIX, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Type type in assembly.GetTypes())
                {
                    if (!type.IsClass || type.IsAbstract || !monoBehaviourType.IsAssignableFrom(type))
                    {
                        continue;
                    }

                    if (IsExemptFromAddComponentMenu(type.Namespace))
                    {
                        continue;
                    }

                    if (type.GetCustomAttribute<AddComponentMenu>() == null)
                    {
                        violations.Add(type.FullName);
                    }
                }
            }

            Assert.IsEmpty(violations, string.Join(", ", violations));
        }

        private const string TRAINING_ROOT = "Assets/Training/";
        private const string TRAINING_PREFIX = "KillChord.Training.";
        private const string SAMPLE_PREFIX = "KillChord.Training.Sample.";
        private const string CAPSTONE_PREFIX = "KillChord.Training.Capstone.";
        private const string BASICS_ASMDEF_NAME = "KillChord.Training.Basics";
        private const string EDITOR_ASMDEF_NAME = "KillChord.Training.Editor";

        private static readonly HashSet<string> EDITOR_ONLY_TEST_ASMDEF_NAMES = new()
        {
            "KillChord.Training.Tests.EditMode",
            "KillChord.Training.Capstone.Tests.EditMode",
        };

        private static readonly HashSet<string> ALLOWED_EXTERNAL_REFERENCES = new()
        {
            "UniTask",
            "ZString",
            "LitMotion",
            "SymphonyFramework",
            "SymphonyFramework.Enum",
            "SymphonyFramework.Editor",
            "Unity.TextMeshPro",
            "Unity.InputSystem",
            "UnityEngine.UI",
            "UnityEngine.TestRunner",
            "UnityEditor.TestRunner",
        };

        private static readonly HashSet<string> ALLOWED_PRECOMPILED_REFERENCES = new()
        {
            "nunit.framework.dll",
            "R3.dll",
        };

        private static readonly HashSet<string> PURE_CSHARP_LAYER_ASMDEF_NAMES = new()
        {
            "KillChord.Training.Sample.Utility",
            "KillChord.Training.Sample.Domain",
            "KillChord.Training.Sample.Application",
            "KillChord.Training.Sample.Adaptor",
            "KillChord.Training.Capstone.Foundation",
            "KillChord.Training.Capstone.Domain",
            "KillChord.Training.Capstone.Application",
            "KillChord.Training.Capstone.Adaptor",
        };

        private static readonly Dictionary<string, HashSet<string>> LAYER_ALLOWED_DEPENDENCIES = new()
        {
            ["Utility"] = new HashSet<string>(),
            ["Domain"] = new HashSet<string> { "Utility" },
            ["Application"] = new HashSet<string> { "Utility", "Domain" },
            ["Adaptor"] = new HashSet<string> { "Utility", "Domain", "Application" },
            ["View"] = new HashSet<string> { "Utility", "Adaptor" },
            ["InfraStructure"] = new HashSet<string> { "Utility", "Domain", "Application" },
            ["Composition"] = new HashSet<string> { "Utility", "Domain", "Application", "Adaptor", "View", "InfraStructure" },
        };

        /// <summary>
        ///     研修プロジェクト内の全 .asmdef を読み込む。
        /// </summary>
        /// <returns> 解析済みレコードの一覧です。 </returns>
        private static List<AsmdefRecord> LoadAllAsmdefRecords()
        {
            return Directory.GetFiles("Assets", "*.asmdef", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .Select(path => AsmdefRecord.Load(path))
                .ToList();
        }

        /// <summary>
        ///     アセンブリ名から Sample/Capstone のレイヤー接頭辞を取り出す。層レイヤーでなければ null を返す。
        /// </summary>
        /// <param name="assemblyName"> 判定対象のアセンブリ名です。 </param>
        /// <returns> "KillChord.Training.Sample." または "KillChord.Training.Capstone."。層レイヤーでなければ null。 </returns>
        private static string GetLayerFamilyPrefix(string assemblyName)
        {
            if (assemblyName.StartsWith(SAMPLE_PREFIX, StringComparison.Ordinal))
            {
                return SAMPLE_PREFIX;
            }

            if (assemblyName.StartsWith(CAPSTONE_PREFIX, StringComparison.Ordinal))
            {
                return CAPSTONE_PREFIX;
            }

            return null;
        }

        /// <summary>
        ///     "Foundation" / "Infrastructure" の表記差を Utility / InfraStructure に正規化する。
        /// </summary>
        /// <param name="layerName"> asmdef 名からレイヤー接頭辞を除いた部分です。 </param>
        /// <returns> 正規化したレイヤー名です。 </returns>
        private static string NormalizeLayerName(string layerName)
        {
            return layerName switch
            {
                "Foundation" => "Utility",
                "Infrastructure" => "InfraStructure",
                _ => layerName,
            };
        }

        /// <summary>
        ///     [AddComponentMenu] 検証の対象外となる名前空間かを判定する。
        /// </summary>
        /// <param name="typeNamespace"> 検査対象の型の名前空間です。 </param>
        /// <returns> 対象外の場合は true です。 </returns>
        private static bool IsExemptFromAddComponentMenu(string typeNamespace)
        {
            if (typeNamespace == null)
            {
                return false;
            }

            return typeNamespace.StartsWith("KillChord.Training.Work.Ch13", StringComparison.Ordinal)
                || typeNamespace.StartsWith("KillChord.Training.Basics.Starters", StringComparison.Ordinal);
        }

        /// <summary>
        ///     .asmdef の検証に必要なフィールドだけを保持するレコード。
        /// </summary>
        private sealed class AsmdefRecord
        {
            public string Name { get; private set; }
            public string Path { get; private set; }
            public bool IsTraining { get; private set; }
            public string[] References { get; private set; }
            public string[] PrecompiledReferences { get; private set; }
            public bool AutoReferenced { get; private set; }
            public string[] DefineConstraints { get; private set; }
            public bool NoEngineReferences { get; private set; }

            /// <summary>
            ///     .asmdef ファイルを読み込み、検証用レコードへ変換する。
            /// </summary>
            /// <param name="path"> .asmdef のパスです。 </param>
            /// <returns> 解析済みレコードです。 </returns>
            public static AsmdefRecord Load(string path)
            {
                AsmdefJson json = JsonUtility.FromJson<AsmdefJson>(File.ReadAllText(path));
                return new AsmdefRecord
                {
                    Name = json.name,
                    Path = path,
                    IsTraining = path.StartsWith(TRAINING_ROOT, StringComparison.Ordinal),
                    References = json.references ?? Array.Empty<string>(),
                    PrecompiledReferences = json.precompiledReferences ?? Array.Empty<string>(),
                    AutoReferenced = json.autoReferenced,
                    DefineConstraints = json.defineConstraints ?? Array.Empty<string>(),
                    NoEngineReferences = json.noEngineReferences,
                };
            }
        }

        /// <summary>
        ///     .asmdef の JSON 構造を読み取るための DTO。
        /// </summary>
        [Serializable]
        private sealed class AsmdefJson
        {
            public string name = "";
            public string[] references = Array.Empty<string>();
            public string[] precompiledReferences = Array.Empty<string>();
            public bool autoReferenced;
            public string[] defineConstraints = Array.Empty<string>();
            public bool noEngineReferences;
        }
    }
}
