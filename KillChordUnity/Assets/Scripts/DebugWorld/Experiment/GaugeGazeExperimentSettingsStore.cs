using KillChord.Runtime.Domain.Persistent.Experiment;
using UnityEngine;

namespace KillChord.DebugWorld.Experiment
{
    /// <summary>
    ///     ゲージ注視の改善案の切り替えを、端末のPlayerPrefsに読み書きするクラスです。
    ///     試遊用の設定のため、セーブデータには含めません。
    ///     <para> 裏世界だけが読み書きし、本番のプレイは読みません。 </para>
    /// </summary>
    public sealed class GaugeGazeExperimentSettingsStore
    {
        /// <summary>
        ///     保存した設定を読みます。保存していない場合は戦闘とゲージの案を有効にし、見た目の案を無効にした設定を返します。
        /// </summary>
        /// <returns> 読んだ設定です。 </returns>
        public GaugeGazeExperimentSettings Load()
        {
            if (!PlayerPrefs.HasKey(PREFS_KEY))
            {
                return GaugeGazeExperimentSettings.CreateDefault();
            }

            GaugeGazeExperimentFeature features = (GaugeGazeExperimentFeature)PlayerPrefs.GetInt(PREFS_KEY);
            return new GaugeGazeExperimentSettings(
                features,
                LoadGaugeStepsPerBar(features),
                PlayerPrefs.GetFloat(ATTACK_RECOVERY_BEATS_KEY, GaugeGazeExperimentSettings.USE_ASSET_RECOVERY_BEATS),
                PlayerPrefs.GetFloat(MOVE_RECOVERY_BEATS_KEY, GaugeGazeExperimentSettings.USE_ASSET_RECOVERY_BEATS));
        }

        /// <summary>
        ///     設定を保存します。
        /// </summary>
        /// <param name="settings"> 保存する設定です。 </param>
        public void Save(GaugeGazeExperimentSettings settings)
        {
            PlayerPrefs.SetInt(PREFS_KEY, (int)settings.EnabledFeatures);
            PlayerPrefs.SetInt(GAUGE_STEPS_PER_BAR_KEY, settings.GaugeStepsPerBar);
            PlayerPrefs.SetFloat(ATTACK_RECOVERY_BEATS_KEY, settings.AttackRecoveryBeats);
            PlayerPrefs.SetFloat(MOVE_RECOVERY_BEATS_KEY, settings.MoveRecoveryBeats);
            PlayerPrefs.Save();
        }

        private const string PREFS_KEY = "KillChord.Experiment.GaugeGaze.EnabledFeatures";
        private const string GAUGE_STEPS_PER_BAR_KEY = "KillChord.Experiment.GaugeGaze.GaugeStepsPerBar";
        private const string ATTACK_RECOVERY_BEATS_KEY = "KillChord.Experiment.GaugeGaze.AttackRecoveryBeats";
        private const string MOVE_RECOVERY_BEATS_KEY = "KillChord.Experiment.GaugeGaze.MoveRecoveryBeats";

        /// <summary> 旧版で「1小節24段階」の案を選んでいたときの分割数です。 </summary>
        private const int LEGACY_TWENTY_FOUR_STEPS = 24;

        /// <summary>
        ///     1小節の分割数を読みます。旧版で24段階の案を選んでいた場合は24として読み替えます。
        /// </summary>
        /// <param name="features"> 保存していた案です。 </param>
        /// <returns> 1小節の分割数です。 </returns>
        private static int LoadGaugeStepsPerBar(GaugeGazeExperimentFeature features)
        {
            if (PlayerPrefs.HasKey(GAUGE_STEPS_PER_BAR_KEY))
            {
                return PlayerPrefs.GetInt(GAUGE_STEPS_PER_BAR_KEY);
            }

            return (features & GaugeGazeExperimentFeature.TwentyFourStepGauge) != 0
                ? LEGACY_TWENTY_FOUR_STEPS
                : GaugeGazeExperimentSettings.DEFAULT_GAUGE_STEPS_PER_BAR;
        }
    }
}
