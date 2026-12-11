using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.View.Persistent.Voice;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Audio
{
    /// <summary>
    ///     永続音量管理の登録窓口を提供するViewです。
    ///     <para>
    ///         音量管理の初期化（SoundEffectInitializer.Build）より先に有効になった音源は保留し、
    ///         初期化したときにまとめて登録します。登録の取りこぼしで音量設定が効かない音源を作らないためです。
    ///     </para>
    /// </summary>
    [AddComponentMenu("KillChord/View/Audio/PersistentAudioVolumeRegistryView")]
    public sealed class PersistentAudioVolumeRegistryView : MonoBehaviour
    {
        /// <summary>
        ///     音量管理システムを初期化する。
        /// </summary>
        /// <param name="soundEffectVolumeManager"> SE音量管理です。 </param>
        /// <param name="voiceVolumeManager"> Voice音量管理です。 </param>
        /// <returns>登録に成功した場合はtrueです。</returns>
        public bool Initialize(
            SoundEffectVolumeManager soundEffectVolumeManager,
            VoiceVolumeManager voiceVolumeManager)
        {
            if (soundEffectVolumeManager == null || voiceVolumeManager == null)
            {
                Debug.LogError($"[{nameof(PersistentAudioVolumeRegistryView)}] 音量管理システムが設定されていません。", this);
                return false;
            }

            _soundEffectVolumeManager = soundEffectVolumeManager;
            _voiceVolumeManager = voiceVolumeManager;
            FlushPendingSources();
            return true;
        }

        /// <summary>
        ///     SE Source を登録する。
        /// </summary>
        /// <param name="source"> 登録対象です。 </param>
        public void RegisterSoundEffectSource(SoundEffectSource source)
        {
            if (source == null) { return; }

            if (_soundEffectVolumeManager == null)
            {
                _pendingSoundEffectSources.Add(source);
                return;
            }

            _soundEffectVolumeManager.Register(source);
        }

        /// <summary>
        ///     SE Source の登録を解除する。
        /// </summary>
        /// <param name="source"> 解除対象です。 </param>
        public void UnregisterSoundEffectSource(SoundEffectSource source)
        {
            _pendingSoundEffectSources.Remove(source);
            _soundEffectVolumeManager?.UnRegister(source);
        }

        /// <summary>
        ///     Voice Source を登録する。
        /// </summary>
        /// <param name="source"> 登録対象です。 </param>
        public void RegisterVoiceSource(VoiceSource source)
        {
            if (source == null) { return; }

            if (_voiceVolumeManager == null)
            {
                _pendingVoiceSources.Add(source);
                return;
            }

            _voiceVolumeManager.Register(source);
        }

        /// <summary>
        ///     Voice Source の登録を解除する。
        /// </summary>
        /// <param name="source"> 解除対象です。 </param>
        public void UnregisterVoiceSource(VoiceSource source)
        {
            _pendingVoiceSources.Remove(source);
            _voiceVolumeManager?.UnRegister(source);
        }

        private readonly HashSet<SoundEffectSource> _pendingSoundEffectSources = new();
        private readonly HashSet<VoiceSource> _pendingVoiceSources = new();
        private SoundEffectVolumeManager _soundEffectVolumeManager;
        private VoiceVolumeManager _voiceVolumeManager;

        /// <summary>
        ///     初期化前に有効になった音源を、まとめて音量管理へ登録します。破棄済みの音源は飛ばします。
        /// </summary>
        private void FlushPendingSources()
        {
            foreach (SoundEffectSource source in _pendingSoundEffectSources)
            {
                if (source != null) { _soundEffectVolumeManager.Register(source); }
            }

            foreach (VoiceSource source in _pendingVoiceSources)
            {
                if (source != null) { _voiceVolumeManager.Register(source); }
            }

            _pendingSoundEffectSources.Clear();
            _pendingVoiceSources.Clear();
        }
    }
}
