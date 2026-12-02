using KillChord.Editor.Utility;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Presets;
using UnityEngine;

namespace KillChord.Editor.AssetAudit
{
    /// <summary>
    ///     用途別のアセットImport設定（Android ASTC・最大サイズ・Read/Write）を読み取り専用で監査し、
    ///     標準Import Presetテンプレートを生成します。
    /// </summary>
    public static class AssetImportAuditor
    {
        /// <summary>
        ///     Assets/Arts配下のTextureおよびModelのImport設定を検査し、Markdownレポートを出力します。
        /// </summary>
        [MenuItem(ToolConst.TOOLS_PATH + "Asset Audit/Export Import Audit Report")]
        public static void ExportImportAuditReport()
        {
            List<string> findings = new();
            int checkedTextures = AuditTextures(findings);
            int checkedModels = AuditModels(findings);

            StringBuilder sb = new();
            sb.AppendLine("# Asset Import Audit Report");
            sb.AppendLine();
            sb.AppendLine($"- Checked Textures: {checkedTextures}");
            sb.AppendLine($"- Checked Models: {checkedModels}");
            sb.AppendLine($"- Findings: {findings.Count}");
            sb.AppendLine();
            if (findings.Count > 0)
            {
                sb.AppendLine("| Asset Path | Issue |");
                sb.AppendLine("| --- | --- |");
                foreach (string finding in findings)
                {
                    sb.AppendLine(finding);
                }
            }

            string outputDirectory = Path.GetDirectoryName(AUDIT_REPORT_PATH);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            File.WriteAllText(AUDIT_REPORT_PATH, sb.ToString(), new UTF8Encoding(false));
            Debug.Log($"[{nameof(AssetImportAuditor)}] Import監査レポートを出力しました: {AUDIT_REPORT_PATH} (検査: Texture {checkedTextures}件, Model {checkedModels}件, 指摘: {findings.Count}件)");
        }

        /// <summary>
        ///     用途別の標準Import PresetアセットをAssets/Settings/ImportPresets配下へ生成します。
        /// </summary>
        [MenuItem(ToolConst.TOOLS_PATH + "Asset Audit/Generate Standard Import Presets")]
        public static void GenerateStandardImportPresets()
        {
            EnsureFolderExists("Assets", "Settings");
            EnsureFolderExists("Assets/Settings", "ImportPresets");

            int createdCount = 0;
            createdCount += CreateTexturePresetIfApplicable("UI_Sprite_AndroidASTC.preset", TextureImporterType.Sprite, UI_MAX_TEXTURE_SIZE, TextureImporterFormat.ASTC_6x6, false);
            createdCount += CreateTexturePresetIfApplicable("3D_Texture_AndroidASTC.preset", TextureImporterType.Default, WORLD_MAX_TEXTURE_SIZE, TextureImporterFormat.ASTC_6x6, true);
            createdCount += CreateTexturePresetIfApplicable("3D_Normal_AndroidASTC.preset", TextureImporterType.NormalMap, WORLD_MAX_TEXTURE_SIZE, TextureImporterFormat.ASTC_5x5, true);

            AssetDatabase.SaveAssets();
            Debug.Log($"[{nameof(AssetImportAuditor)}] 標準Import Presetを確認・生成しました ({createdCount}件更新): {PRESET_OUTPUT_DIR}");
        }

        /// <summary> 監査対象のアセットルートです。 </summary>
        private const string AUDIT_TARGET_ROOT = "Assets/Arts";

        /// <summary> 監査レポートの出力先です（Temp/ を使わない）。 </summary>
        private const string AUDIT_REPORT_PATH = "Logs/asset-import-audit.md";

        /// <summary> Preset保存先フォルダです。 </summary>
        private const string PRESET_OUTPUT_DIR = "Assets/Settings/ImportPresets";

        /// <summary> UIテクスチャのAndroid推奨最大サイズです。 </summary>
        private const int UI_MAX_TEXTURE_SIZE = 1024;

        /// <summary> 3DテクスチャのAndroid推奨最大サイズです。 </summary>
        private const int WORLD_MAX_TEXTURE_SIZE = 1024;

        /// <summary>
        ///     TextureImporterのAndroid圧縮設定と最大サイズを検査します。
        /// </summary>
        /// <param name="findings"> 指摘行を追記するリストです。 </param>
        /// <returns> 検査したテクスチャ数です。 </returns>
        private static int AuditTextures(List<string> findings)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture", new[] { AUDIT_TARGET_ROOT });
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { continue; }

                count++;
                List<string> issues = new();
                if (importer.isReadable)
                {
                    issues.Add("Read/Write Enabled");
                }

                TextureImporterPlatformSettings androidSettings = importer.GetPlatformTextureSettings("Android");
                int maxAllowed = importer.textureType == TextureImporterType.Sprite ? UI_MAX_TEXTURE_SIZE : WORLD_MAX_TEXTURE_SIZE;
                if (!androidSettings.overridden)
                {
                    issues.Add("Android override 未設定");
                }
                else
                {
                    if (androidSettings.maxTextureSize > maxAllowed)
                    {
                        issues.Add($"Android maxSize={androidSettings.maxTextureSize} (> {maxAllowed})");
                    }

                    if (!IsAstcFormat(androidSettings.format))
                    {
                        issues.Add($"Android format={androidSettings.format} (ASTC推奨)");
                    }
                }

                if (issues.Count > 0)
                {
                    findings.Add($"| `{path}` | {string.Join(", ", issues)} |");
                }
            }

            return count;
        }

        /// <summary>
        ///     ModelImporterのRead/Write設定などを検査します。
        /// </summary>
        /// <param name="findings"> 指摘行を追記するリストです。 </param>
        /// <returns> 検査したモデル数です。 </returns>
        private static int AuditModels(List<string> findings)
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { AUDIT_TARGET_ROOT });
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) { continue; }

                count++;
                if (importer.isReadable)
                {
                    findings.Add($"| `{path}` | Model Read/Write Enabled |");
                }
            }

            return count;
        }

        /// <summary>
        ///     既存テクスチャをテンプレートとして用途別Presetを生成・更新します。
        /// </summary>
        private static int CreateTexturePresetIfApplicable(
            string fileName,
            TextureImporterType importerType,
            int maxTextureSize,
            TextureImporterFormat androidFormat,
            bool enableMipmaps)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture", new[] { AUDIT_TARGET_ROOT });
            if (guids.Length == 0) { return 0; }

            TextureImporter sample = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guids[0])) as TextureImporter;
            if (sample == null) { return 0; }

            Preset preset = new(sample);
            ApplyPresetProperties(preset, new Dictionary<string, string>
            {
                { "m_TextureType", ((int)importerType).ToString() },
                { "m_IsReadable", "0" },
                { "m_MipMapBias", "0" },
                { "m_EnableMipMap", enableMipmaps ? "1" : "0" }
            });

            string presetPath = $"{PRESET_OUTPUT_DIR}/{fileName}";
            if (AssetDatabase.LoadAssetAtPath<Preset>(presetPath) != null)
            {
                return 0;
            }

            AssetDatabase.CreateAsset(preset, presetPath);
            Debug.Log($"[{nameof(AssetImportAuditor)}] Presetを作成しました ({androidFormat}, max={maxTextureSize}): {presetPath}");
            return 1;
        }

        /// <summary>
        ///     SerializedObject経由でPreset内のシリアライズ済みプロパティ値を書き換えます。
        /// </summary>
        private static void ApplyPresetProperties(Preset preset, IReadOnlyDictionary<string, string> overrides)
        {
            using SerializedObject serializedPreset = new(preset);
            SerializedProperty modifications = serializedPreset.FindProperty("m_PropertyModifications");
            if (modifications == null || !modifications.isArray)
            {
                return;
            }

            for (int i = 0; i < modifications.arraySize; i++)
            {
                SerializedProperty element = modifications.GetArrayElementAtIndex(i);
                SerializedProperty pathProp = element.FindPropertyRelative("propertyPath");
                SerializedProperty valueProp = element.FindPropertyRelative("value");
                if (pathProp != null && valueProp != null && overrides.TryGetValue(pathProp.stringValue, out string newValue))
                {
                    valueProp.stringValue = newValue;
                }
            }

            serializedPreset.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        ///     指定フォルダが存在しない場合に作成します。
        /// </summary>
        private static void EnsureFolderExists(string parent, string folderName)
        {
            string fullPath = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        /// <summary>
        ///     フォーマットがASTC系かを判定します。
        /// </summary>
        private static bool IsAstcFormat(TextureImporterFormat format)
        {
            return format.ToString().StartsWith("ASTC");
        }
    }
}
