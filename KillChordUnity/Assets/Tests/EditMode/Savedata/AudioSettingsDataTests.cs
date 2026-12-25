using KillChord.Runtime.Domain.Persistent.Savedata;
using NUnit.Framework;
using UnityEngine;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     音量設定のセーブデータで、全体の音量が正しく保存・復元されることを検証します。
    /// </summary>
    public sealed class AudioSettingsDataTests
    {
        /// <summary>
        ///     全体の音量の項目が無い以前のセーブデータでは、既定値になることを確認します。
        /// </summary>
        [Test]
        public void MasterVolume_LegacyJson_ReturnsDefault()
        {
            AudioSettingsData settings = JsonUtility.FromJson<AudioSettingsData>(LEGACY_JSON);

            Assert.That(settings.MasterVolume, Is.EqualTo(AudioSettingsData.DEFAULT_MASTER_VOLUME));
            Assert.That(settings.BgmVolume, Is.EqualTo(7));
        }

        /// <summary>
        ///     無音の0を含め、保存した全体の音量が読み直しても残ることを確認します。
        /// </summary>
        /// <param name="volume"> 設定する音量です。 </param>
        /// <param name="expected"> 読み直した後に期待する音量です。 </param>
        [TestCase(0, 0)]
        [TestCase(5, 5)]
        [TestCase(10, 10)]
        [TestCase(-1, 0)]
        [TestCase(11, 10)]
        public void MasterVolume_JsonRoundTrip_KeepsClampedValue(int volume, int expected)
        {
            AudioSettingsData settings = new AudioSettingsData();
            settings.SetMasterVolume(volume);

            AudioSettingsData restored = JsonUtility.FromJson<AudioSettingsData>(JsonUtility.ToJson(settings));

            Assert.That(restored.MasterVolume, Is.EqualTo(expected));
        }

        /// <summary>
        ///     複製しても4種類の音量が変わらないことを確認します。
        /// </summary>
        [Test]
        public void Copy_KeepsAllVolumes()
        {
            AudioSettingsData copy = new AudioSettingsData(1, 2, 3, 4).Copy();

            Assert.That(copy.BgmVolume, Is.EqualTo(1));
            Assert.That(copy.SoundEffectVolume, Is.EqualTo(2));
            Assert.That(copy.VoiceVolume, Is.EqualTo(3));
            Assert.That(copy.MasterVolume, Is.EqualTo(4));
        }

        private const string LEGACY_JSON = "{\"_bgmVolume\":7,\"_soundEffectVolume\":4,\"_voiceVolume\":8}";
    }
}
