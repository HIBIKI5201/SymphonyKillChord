using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.Utility.Diagnostics;
using KillChord.Runtime.View.Persistent.Audio;
using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.View.Persistent.Voice;
using SymphonyFramework.PartituraModule;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KillChord.Runtime.Composition.Persistent.Music
{
    /// <summary>
    ///     SoundEffectVolumeManager関連の初期化をする。
    /// </summary>
    [RequireComponent(typeof(PersistentAudioVolumeRegistryView))]
    [DefaultExecutionOrder(-1000)]
    [AddComponentMenu("KillChord/Initializer/Music/SoundEffectInitializer")]
    public sealed class SoundEffectInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SoundEffectInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 30;

        [SerializeField, Tooltip("デバッグ用に毎フレーム音量をログへ出すか。")]
        private bool _isDebug = true;
        private bool _initialized = false;
        private PersistentAudioVolumeRegistryView _volumeRegistryView;
        private SoundEffectVolumeManager _soundEffectVolumeManager;
        private VoiceVolumeManager _voiceVolumeManager;

        /// <summary>
        ///     音量管理システムを構築して登録する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            if (_initialized)
            {
                return true;
            }

            _volumeRegistryView = GetComponent<PersistentAudioVolumeRegistryView>();
            _soundEffectVolumeManager = new SoundEffectVolumeManager();
            _voiceVolumeManager = new VoiceVolumeManager();
            if (!_volumeRegistryView.Initialize(_soundEffectVolumeManager, _voiceVolumeManager))
            {
                return false;
            }

            Partitura.Register(_soundEffectVolumeManager, LifetimeEnum.Persistent);
            Partitura.Register(_voiceVolumeManager, LifetimeEnum.Persistent);
            // Persistent で登録すると GameObject が別の親へ移るため、常駐シーンに置いたまま公開する。
            Partitura.Register<IAudioVolumeRegistrar>(_volumeRegistryView, LifetimeEnum.Scene);

            // 読み込み済みのシーンへ渡し、以後のシーンには読み込みのたびに渡す。
            BindLoadedScenes();
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            _initialized = true;
            return true;
        }

        /// <summary>
        ///     デバッグが有効な場合、ボイスと SE の音量をログへ出す。
        /// </summary>
        private void Update()
        {
            if (_isDebug
                && _voiceVolumeManager != null
                && _soundEffectVolumeManager != null)
            {
                DevLog.Log(_voiceVolumeManager.GetVolume());
                DevLog.Log(_soundEffectVolumeManager.GetVolume());
            }
        }

        /// <summary>
        ///     登録済みの音量管理を解除する。
        /// </summary>
        public override void Shutdown()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Partitura.TryGet(out IAudioVolumeRegistrar registeredRegistrar)
                && ReferenceEquals(registeredRegistrar, _volumeRegistryView))
            {
                Partitura.Unregister<IAudioVolumeRegistrar>();
            }

            if (Partitura.TryGet(out VoiceVolumeManager registeredVoiceVolumeManager)
                && ReferenceEquals(registeredVoiceVolumeManager, _voiceVolumeManager))
            {
                Partitura.Unregister<VoiceVolumeManager>();
            }

            if (Partitura.TryGet(out SoundEffectVolumeManager registeredSoundEffectVolumeManager)
                && ReferenceEquals(registeredSoundEffectVolumeManager, _soundEffectVolumeManager))
            {
                Partitura.Unregister<SoundEffectVolumeManager>();
            }

            _initialized = false;
            _volumeRegistryView = null;
            _soundEffectVolumeManager = null;
            _voiceVolumeManager = null;
        }

        /// <summary>
        ///     破棄時の安全側解除を行う。
        /// </summary>
        private void OnDestroy()
        {
            Shutdown();
        }

        /// <summary>
        ///     読み込まれたシーンに置かれた音源へ、登録窓口を渡す。
        /// </summary>
        /// <param name="scene"> 読み込まれたシーンです。 </param>
        /// <param name="mode"> 読み込み方法です。 </param>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BindScene(scene);
        }

        /// <summary>
        ///     読み込み済みの全シーンの音源へ、登録窓口を渡す。
        /// </summary>
        private void BindLoadedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded)
                {
                    BindScene(scene);
                }
            }
        }

        /// <summary>
        ///     シーンに置かれた音源へ、登録窓口を渡す。
        /// </summary>
        /// <param name="scene"> 対象のシーンです。 </param>
        private void BindScene(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                AudioVolumeRegistrarBinder.BindHierarchy(root, _volumeRegistryView);
            }
        }
    }
}
