using KillChord.Runtime.Adaptor.Persistent.Music;
using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.Persistent.Music;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Runtime.Composition.OutGame.Title
{
    /// <summary>
    ///     タイトルシーンのセーブデータ復旧処理（初期スキル補完・設定値の引き継ぎ）を担うクラス。
    /// </summary>
    internal sealed class TitleSaveRecoveryAssembler
    {
        private readonly UnityEngine.Object _logContext;

        /// <summary>
        ///     ログ出力先のコンテキストを受け取って初期化する。
        /// </summary>
        /// <param name="logContext"> ログ出力に使う Unity オブジェクトです。 </param>
        public TitleSaveRecoveryAssembler(UnityEngine.Object logContext)
        {
            _logContext = logContext;
        }

        /// <summary>
        ///     タイトルで読み込んだセーブデータへ初期解放・初期装備スキルを補完して保存する。
        ///     <para>
        ///         補完処理は常駐シーンの起動時にしか走らないため、起動後のリセットでは
        ///         タイトルのリセット操作だけでなく、体験版終了後の再入場でも呼び直す。
        ///     </para>
        /// </summary>
        /// <param name="saveData"> 補完対象のセーブデータです。 </param>
        /// <returns> 補完が不要、または補完内容を保存できた場合はtrueです。 </returns>
        public async ValueTask<bool> ApplyInitialSkillLoadoutAsync(SaveData saveData)
        {
            if (saveData == null)
            {
                return false;
            }

            InitialSkillLoadoutService initialSkillLoadoutService = ServiceLookup.GetOrNull<InitialSkillLoadoutService>();
            if (initialSkillLoadoutService == null)
            {
                Debug.LogError(
                    $"[{nameof(TitleSaveRecoveryAssembler)}] {nameof(InitialSkillLoadoutService)} が取得できませんでした。",
                    _logContext);
                return false;
            }

            int[] previousUnlockedSkillIds = (int[])saveData.SkillUnlock.UnlockedSkillIds.Clone();
            List<int> previousEquipmentSkillIds = new(saveData.SkillBuild.EquipmentSkillIDs);
            if (!initialSkillLoadoutService.TryApply(saveData))
            {
                return true;
            }

            try
            {
                await SaveDataManuscript.SaveAsync();
                return true;
            }
            catch (Exception ex)
            {
                // 保存に失敗した補完結果をキャッシュへ残さず、次の復旧で再保存する。
                saveData.SkillUnlock.SetUnlockedSkillIds(previousUnlockedSkillIds);
                saveData.SkillBuild.SetEquipmentSkillIDs(previousEquipmentSkillIds);
                Debug.LogError(
                    $"[{nameof(TitleSaveRecoveryAssembler)}] 初期スキルの保存中にエラーが発生しました。{ex.Message}",
                    _logContext);
                return false;
            }
        }

        /// <summary>
        ///     ViewModel が保持している現在の音量設定値を取得する。
        ///     <para>
        ///          AudioSettingsController が保持する最新値は _loadedSaveData.AudioSettings に
        ///         反映されないため、必ずViewModel経由で取得する必要がある。
        ///     </para>
        /// </summary>
        /// <param name="audioSettingsContainer"> 現在の音量設定を保持するコンテナです。 </param>
        /// <returns> 現在の音量設定を表す <see cref="AudioSettingsData"/>。 </returns>
        public AudioSettingsData GetPreservedAudioSettings(AudioSettingsModuleContainer audioSettingsContainer)
        {
            if (audioSettingsContainer?.ViewModel == null)
            {
                return new AudioSettingsData();
            }

            IAudioSettingsViewModel viewModel = audioSettingsContainer.ViewModel;
            return new AudioSettingsData(
                viewModel.BgmVolume.CurrentValue,
                viewModel.SoundEffectVolume.CurrentValue,
                viewModel.VoiceVolume.CurrentValue,
                viewModel.MasterVolume.CurrentValue);
        }

        /// <summary>
        ///     リセット前の環境設定の写しを取得する。セーブデータが未ロードの場合は null を返す。
        /// </summary>
        /// <returns> 現在の環境設定の写し。 </returns>
        public EnvironmentSettingsData GetPreservedEnvironmentSettings()
        {
            if (!SaveDataManuscript.IsLoaded())
            {
                return null;
            }

            return SaveDataManuscript.Get().EnvironmentSettings.Copy();
        }

        /// <summary>
        ///     リセット前に保持した音量設定と、言語・判定オフセットを、リセット後のセーブデータへ反映して保存する。
        /// </summary>
        /// <param name="saveData"> 反映先のセーブデータです。 </param>
        /// <param name="preservedAudioSettings"> リセット前の音量設定。 </param>
        /// <param name="preservedEnvironmentSettings"> リセット前の環境設定。言語と判定オフセットだけを引き継ぐ。 </param>
        public async ValueTask ApplyPreservedSettingsAsync(
            SaveData saveData,
            AudioSettingsData preservedAudioSettings,
            EnvironmentSettingsData preservedEnvironmentSettings)
        {
            if (saveData == null)
            {
                return;
            }

            if (preservedAudioSettings != null)
            {
                saveData.AudioSettings.SetVolumes(
                    preservedAudioSettings.BgmVolume,
                    preservedAudioSettings.SoundEffectVolume,
                    preservedAudioSettings.VoiceVolume,
                    preservedAudioSettings.MasterVolume);
            }

            if (preservedEnvironmentSettings != null)
            {
                saveData.EnvironmentSettings.SetLanguage(preservedEnvironmentSettings.Language);
                saveData.EnvironmentSettings.SetRhythmOffsetSeconds(preservedEnvironmentSettings.RhythmOffsetSeconds);
            }

            try
            {
                await SaveDataManuscript.SaveAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(TitleSaveRecoveryAssembler)}] 引き継ぐ設定の再保存中にエラーが発生しました。{ex.Message}");
            }
        }

        /// <summary>
        ///     セーブデータをロードする処理を行う。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> ロードしたセーブデータです。失敗した場合は null です。 </returns>
        public async ValueTask<SaveData> LoadSaveDataAsync(CancellationToken cancellationToken)
        {
            SaveData saveData = null;
            try
            {
                saveData = SaveDataManuscript.IsLoaded()
                    ? SaveDataManuscript.Get()
                    : await SaveDataManuscript.LoadAsync(cancellationToken);
                return saveData;
            }
            catch (OperationCanceledException)
            {
                // 画面の破棄でロードを止めたときは、エラーにしない。
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(TitleSaveRecoveryAssembler)}] セーブデータのロード中にエラーが発生しました。{ex.Message}");
                return null;
            }
        }
    }
}
