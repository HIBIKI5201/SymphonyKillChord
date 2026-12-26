using KillChord.Editor.Utility;
using KillChord.Runtime.View.Persistent.Voice;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using uLipSync;
using UnityEditor;
using UnityEngine;

namespace KillChord.Editor.Voice
{
    /// <summary>
    ///     シンフォニーの全てのVoiceから口パクのクリップを作り、対応表に登録するメニュー。
    ///     音源は非公開のサブモジュールから直接読み、Assetsへは取り込まない。
    /// </summary>
    public static class VoiceLipSyncBaker
    {
        /// <summary>
        ///     全てのVoiceをまとめてベイクする。
        /// </summary>
        [MenuItem(ToolConst.TOOLS_PATH + "Voice/Bake Lip Sync")]
        public static void BakeAll()
        {
            string workUnitPath = RepositoryPaths.FromRepositoryRoot(WORK_UNIT_PATH);
            if (!File.Exists(workUnitPath))
            {
                Debug.LogError(
                    $"[{nameof(VoiceLipSyncBaker)}] CRIのサブモジュール（KillChordCRI）がありません: {workUnitPath}");
                return;
            }

            VoiceLipSyncConfig config = LoadAsset<VoiceLipSyncConfig>(CONFIG_PATH);
            VoiceLipSyncAnalyzer analyzer = new(LoadAsset<Profile>(PROFILE_PATH));
            MouthClipBuilder clipBuilder = new(LoadAsset<GameObject>(MODEL_PATH));
            List<VoiceCueWaveform> waveforms = CriVoiceCueReader.Read(workUnitPath, IsSymphonyCue);
            if (waveforms.Count == 0)
            {
                Debug.LogError($"[{nameof(VoiceLipSyncBaker)}] 対象のCueがありません: {workUnitPath}");
                return;
            }

            EnsureFolder(CLIP_FOLDER);

            // 同じ波形を複数のCueが使うため、波形ごとに1回だけベイクして共有する。
            Dictionary<string, (int SampleCount, AnimationClip Clip)> baked = new();
            List<VoiceLipSyncEntry> entries = new();
            try
            {
                for (int i = 0; i < waveforms.Count; i++)
                {
                    VoiceCueWaveform waveform = waveforms[i];
                    EditorUtility.DisplayProgressBar(
                        nameof(VoiceLipSyncBaker), waveform.CueName, (float)i / waveforms.Count);

                    if (!baked.TryGetValue(waveform.WaveFilePath, out (int SampleCount, AnimationClip Clip) result))
                    {
                        result = Bake(waveform.WaveFilePath, analyzer, clipBuilder);
                        baked.Add(waveform.WaveFilePath, result);
                    }

                    entries.Add(new VoiceLipSyncEntry(waveform.CueName, result.SampleCount, result.Clip));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            config.SetEntries(entries.ToArray());
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            Debug.Log(
                $"[{nameof(VoiceLipSyncBaker)}] 口パクをベイクしました。" +
                $"Cue {entries.Select(entry => entry.CueName).Distinct().Count()}件、クリップ {baked.Count}件。", config);
        }

        private const string WORK_UNIT_PATH = "KillChordCRI/WorkUnits/WorkUnit_0/WorkUnit_0.atmcunit";
        private const string CONFIG_PATH = "Assets/Level/Data/Master/InGame/Player/VoiceLipSyncConfig.asset";
        private const string PROFILE_PATH =
            "Packages/com.hecomi.ulipsync/Assets/Profiles/uLipSync-Profile-Sample-Female.asset";
        private const string MODEL_PATH = "Assets/Arts/Models/Symphony/Merged/Symphony_0828_Merged.prefab";
        private const string CLIP_FOLDER = "Assets/Arts/Animation/Clips/LipSync/Symphony";
        private const string VOICE_CUE_PREFIX = "VOICE_";

        // 口の動くモデルが無い話者のCue。
        private static readonly string[] OTHER_SPEAKER_PREFIXES = { "VOICE_Triad_", "VOICE_Soldier14_" };

        /// <summary>
        ///     シンフォニーのVoiceのCueかを返す。
        /// </summary>
        private static bool IsSymphonyCue(string cueName)
        {
            return cueName.StartsWith(VOICE_CUE_PREFIX, StringComparison.Ordinal)
                && !OTHER_SPEAKER_PREFIXES.Any(prefix => cueName.StartsWith(prefix, StringComparison.Ordinal));
        }

        /// <summary>
        ///     波形ファイル1つをベイクする。
        /// </summary>
        private static (int SampleCount, AnimationClip Clip) Bake(
            string waveFilePath, VoiceLipSyncAnalyzer analyzer, MouthClipBuilder clipBuilder)
        {
            PcmWaveFile wave = PcmWaveFile.Load(waveFilePath);
            string clipPath = $"{CLIP_FOLDER}/{Path.GetFileNameWithoutExtension(waveFilePath)}.anim";
            AnimationClip clip = clipBuilder.Build(
                clipPath, analyzer.Analyze(wave), VoiceLipSyncAnalyzer.FRAME_RATE, wave.DurationSeconds);
            return (wave.Samples.Length, clip);
        }

        /// <summary>
        ///     アセットを読み込む。無ければ例外を出す。
        /// </summary>
        private static T LoadAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException($"アセットがありません: {path}", path);
        }

        /// <summary>
        ///     フォルダが無ければ親から順に作る。
        /// </summary>
        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folderPath));
        }
    }
}
