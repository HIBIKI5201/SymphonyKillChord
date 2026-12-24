using System;
using UnityEngine;

namespace KillChord.Runtime.Domain.Persistent.Savedata
{
    /// <summary>
    ///     全体、BGM、効果音、ボイスの音量設定を保持するセーブデータ。
    /// </summary>
    [Serializable]
    public sealed class AudioSettingsData
    {
        /// <summary>
        ///     音量設定を初期化する。
        /// </summary>
        /// <param name="bgmVolume"> BGM音量。 </param>
        /// <param name="soundEffectVolume"> 効果音音量。 </param>
        /// <param name="voiceVolume"> ボイス音量。 </param>
        /// <param name="masterVolume"> 全体の音量。 </param>
        public AudioSettingsData(
            int bgmVolume = DEFAULT_BGM_VOLUME,
            int soundEffectVolume = DEFAULT_SOUND_EFFECT_VOLUME,
            int voiceVolume = DEFAULT_VOICE_VOLUME,
            int masterVolume = DEFAULT_MASTER_VOLUME)
        {
            SetVolumes(bgmVolume, soundEffectVolume, voiceVolume, masterVolume);
        }

        /// <summary> 全体の音量。BGM・効果音・ボイスのすべてに掛ける。 </summary>
        public int MasterVolume => Mathf.Clamp(
            DEFAULT_MASTER_VOLUME + _masterVolumeOffset,
            MIN_VOLUME,
            MAX_VOLUME);

        /// <summary> BGM音量。 </summary>
        public int BgmVolume => Mathf.Clamp(_bgmVolume, MIN_VOLUME, MAX_VOLUME);

        /// <summary> 効果音音量。 </summary>
        public int SoundEffectVolume => Mathf.Clamp(_soundEffectVolume, MIN_VOLUME, MAX_VOLUME);

        /// <summary> ボイス音量。 </summary>
        public int VoiceVolume => Mathf.Clamp(_voiceVolume, MIN_VOLUME, MAX_VOLUME);

        public const int MIN_VOLUME = 0;
        public const int MAX_VOLUME = 10;

        /// <summary> 全体の既定音量。この値のとき、BGM・効果音・ボイスの音量をそのまま使う。 </summary>
        public const int DEFAULT_MASTER_VOLUME = 5;

        /// <summary> BGMの既定音量。 </summary>
        public const int DEFAULT_BGM_VOLUME = 5;

        /// <summary> 効果音の既定音量。 </summary>
        public const int DEFAULT_SOUND_EFFECT_VOLUME = 4;

        /// <summary> ボイスの既定音量。ボイスは他より小さく聞こえるため個別に設定する。 </summary>
        public const int DEFAULT_VOICE_VOLUME = 8;

        /// <summary>
        ///     全体の音量を設定する。
        /// </summary>
        public void SetMasterVolume(int volume)
        {
            _masterVolumeOffset = Clamp(volume) - DEFAULT_MASTER_VOLUME;
        }

        /// <summary>
        ///     BGM音量を設定する。
        /// </summary>
        public void SetBgmVolume(int volume)
        {
            _bgmVolume = Clamp(volume);
        }

        /// <summary>
        ///     効果音音量を設定する。
        /// </summary>
        public void SetSoundEffectVolume(int volume)
        {
            _soundEffectVolume = Clamp(volume);
        }

        /// <summary>
        ///     ボイス音量を設定する。
        /// </summary>
        public void SetVoiceVolume(int volume)
        {
            _voiceVolume = Clamp(volume);
        }

        /// <summary>
        ///     4種類の音量をまとめて設定する。
        /// </summary>
        public void SetVolumes(int bgmVolume, int soundEffectVolume, int voiceVolume, int masterVolume)
        {
            _bgmVolume = Clamp(bgmVolume);
            _soundEffectVolume = Clamp(soundEffectVolume);
            _voiceVolume = Clamp(voiceVolume);
            SetMasterVolume(masterVolume);
        }

        /// <summary>
        ///     現在値の複製を作成する。
        /// </summary>
        public AudioSettingsData Copy()
        {
            return new AudioSettingsData(BgmVolume, SoundEffectVolume, VoiceVolume, MasterVolume);
        }

        [SerializeField, Tooltip("BGM音量（0～10）")]
        private int _bgmVolume = DEFAULT_BGM_VOLUME;

        [SerializeField, Tooltip("効果音音量（0～10）")]
        private int _soundEffectVolume = DEFAULT_SOUND_EFFECT_VOLUME;

        [SerializeField, Tooltip("ボイス音量（0～10）")]
        private int _voiceVolume = DEFAULT_VOICE_VOLUME;

        // 項目追加前のセーブデータで0になっても無音にならず既定値になるよう、既定値との差で保持する。
        [SerializeField, Tooltip("全体の音量の、既定値5との差（-5～5）")]
        private int _masterVolumeOffset;

        /// <summary>
        ///     音量を有効範囲へ制限する。
        /// </summary>
        private static int Clamp(int volume)
        {
            return Mathf.Clamp(volume, MIN_VOLUME, MAX_VOLUME);
        }
    }
}
