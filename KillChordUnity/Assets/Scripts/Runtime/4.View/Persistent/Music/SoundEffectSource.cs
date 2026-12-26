using CriWare;
using KillChord.Runtime.Adaptor.Persistent.Music;
using KillChord.Runtime.View.Persistent.Audio;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Music
{
    /// <summary>
    ///     SE再生用のCRI Atom Sourceを管理システムへ登録するView。
    /// </summary>
    [RequireComponent(typeof(CriAtomSource))]
    [AddComponentMenu("KillChord/View/Music/SoundEffectSource")]
    public class SoundEffectSource : MonoBehaviour, IPlayableAudioSource, IVolumeApplicable, IAudioVolumeRegistrarReceiver
    {
        /// <summary>
        ///     CriAtomSourceに設定されているCueを再生する。
        /// </summary>
        public void Play()
        {
            if (!TryEnsureSource())
            {
                return;
            }

            _source.Play();
        }

        /// <summary>
        ///     指定したCueNameを設定してSEを再生する。
        /// </summary>
        /// <param name="cueName"> SEのCue名。 </param>
        public void Play(string cueName)
        {
            if (string.IsNullOrWhiteSpace(cueName))
            {
                Play();
                return;
            }

            if (!TryEnsureSource())
            {
                return;
            }

            _source.cueName = cueName;
            _source.Play();
        }

        /// <summary>
        ///     再生中のCueを停止する。ループ再生するSE（環境音など）を明示的に止める用途に使用する。
        /// </summary>
        public void Stop()
        {
            if (!TryEnsureSource())
            {
                return;
            }

            _source.Stop();
        }

        /// <summary>
        ///     SE全体音量の比率を適用する。
        /// </summary>
        /// <param name="volumeRatio"> 0から1の音量比率。 </param>
        public void ApplyVolume(float volumeRatio)
        {
            if (!TryEnsureSource())
            {
                return;
            }

            _source.volume = _baseVolume * volumeRatio;
        }

        /// <inheritdoc/>
        public void BindVolumeRegistrar(IAudioVolumeRegistrar registrar)
        {
            Registration.Bind(registrar);
        }

        /// <summary>
        ///     再生用の複製へ、音量設定適用前の基準音量と、音量管理の登録窓口を引き継ぎます。
        /// </summary>
        /// <param name="template"> 複製元のSE Sourceです。 </param>
        public void CopyVolumeSettingsFrom(SoundEffectSource template)
        {
            if (template == null || !template.TryEnsureSource() || !TryEnsureSource())
            {
                return;
            }

            _baseVolume = template._baseVolume;
            _baseVolumeCaptured = true;
            _source.volume = template._source.volume;
            Registration.Bind(template.Registration.Registrar);
        }

        private CriAtomSource _source;
        private AudioVolumeRegistration _registration;
        private float _baseVolume = 1f;
        private bool _baseVolumeCaptured;

        /// <summary> 音量管理への登録状態。Awake より先に登録窓口を受け取れるよう、最初に使うときに作る。 </summary>
        private AudioVolumeRegistration Registration => _registration ??= new AudioVolumeRegistration(
            registrar => registrar.RegisterSoundEffect(this),
            registrar => registrar.UnregisterSoundEffect(this));

        /// <summary>
        ///     CriAtomSource を取得し、基準の音量を記録する。
        /// </summary>
        private void Awake()
        {
            _source = GetComponent<CriAtomSource>();
            CaptureBaseVolume();
        }

        /// <summary>
        ///     音量管理に自身を登録する。
        /// </summary>
        private void OnEnable()
        {
            Registration.Activate();
        }

        /// <summary>
        ///     音量管理から自身の登録を解除する。
        /// </summary>
        private void OnDisable()
        {
            Registration.Deactivate();
        }

        /// <summary>
        ///     CriAtomSource参照を必要時に解決します。
        /// </summary>
        /// <returns> 参照解決に成功した場合はtrueです。 </returns>
        private bool TryEnsureSource()
        {
            if (_source != null)
            {
                return true;
            }

            _source = GetComponent<CriAtomSource>();
            if (_source != null)
            {
                CaptureBaseVolume();
                return true;
            }

            Debug.LogError($"[{nameof(SoundEffectSource)}] CriAtomSource is not assigned.", this);
            return false;
        }

        /// <summary>
        ///     CriAtomSourceに設定されている元の音量を保持します。
        /// </summary>
        private void CaptureBaseVolume()
        {
            if (_baseVolumeCaptured)
            {
                return;
            }

            _baseVolume = _source.volume;
            _baseVolumeCaptured = true;
        }
    }
}
