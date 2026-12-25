using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.View.Persistent.Voice;

namespace KillChord.Runtime.View.Persistent.Audio
{
    /// <summary>
    ///     音源を音量管理へ登録する窓口。
    /// </summary>
    public interface IAudioVolumeRegistrar
    {
        /// <summary>
        ///     SE Source を登録する。
        /// </summary>
        /// <param name="source"> 登録対象です。 </param>
        void RegisterSoundEffect(SoundEffectSource source);

        /// <summary>
        ///     SE Source の登録を解除する。
        /// </summary>
        /// <param name="source"> 解除対象です。 </param>
        void UnregisterSoundEffect(SoundEffectSource source);

        /// <summary>
        ///     Voice Source を登録する。
        /// </summary>
        /// <param name="source"> 登録対象です。 </param>
        void RegisterVoice(VoiceSource source);

        /// <summary>
        ///     Voice Source の登録を解除する。
        /// </summary>
        /// <param name="source"> 解除対象です。 </param>
        void UnregisterVoice(VoiceSource source);
    }
}
