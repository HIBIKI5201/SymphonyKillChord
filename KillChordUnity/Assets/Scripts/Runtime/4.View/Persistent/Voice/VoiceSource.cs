using CriWare;
using KillChord.Runtime.Adaptor.Persistent.Music;
using KillChord.Runtime.View.Persistent.Audio;
using System;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Voice
{
    /// <summary>
    ///     Voice再生用のCRI Atom SourceをVoice音量管理へ登録するView。
    /// </summary>
    [RequireComponent(typeof(CriAtomSource))]
    [AddComponentMenu("KillChord/View/Voice/VoiceSource")]
    public sealed class VoiceSource : MonoBehaviour, IPlayableAudioSource, IVolumeApplicable, IAudioVolumeRegistrarReceiver, IControllableVoiceSource
    {
        /// <inheritdoc />
        public bool IsVoiceActive => _hasTrackedVoice && _trackedVoice.GetStatus() != CriAtomExPlayback.Status.Removed;

        /// <inheritdoc />
        public bool HasVoiceError => _hasTrackedVoice && _source.status == CriAtomSourceBase.Status.Error;

        /// <inheritdoc />
        public bool TryPlayVoice(string cueName)
        {
            StopVoice();
            if (string.IsNullOrWhiteSpace(cueName))
            {
                return false;
            }
            _trackedVoice = _source.Play(cueName);
            _hasTrackedVoice = _trackedVoice.id != CriAtomExPlayback.invalidId;
            RecordLatestPlayback(_trackedVoice, cueName);
            return _hasTrackedVoice;
        }

        /// <inheritdoc />
        public void StopVoice()
        {
            if (!_hasTrackedVoice)
            {
                return;
            }
            
            _trackedVoice.Stop(true);
            _hasTrackedVoice = false;
        }

        /// <inheritdoc />
        public void SetVoicePaused(bool isPaused)
        {
            if (!IsVoiceActive)
            {
                return;
            }
            if (isPaused)
            {
                _trackedVoice.Pause();
            }
            else
            {
                _trackedVoice.Resume(CriAtomEx.ResumeMode.PausedPlayback);
            }
        }

        /// <summary>
        ///     最後に再生を始めたVoiceの再生状況を取得する。
        /// </summary>
        /// <param name="snapshot"> 再生状況。 </param>
        /// <returns> 音が鳴っている間（ポーズ中を含む）はtrue。 </returns>
        public bool TryGetPlaybackSnapshot(out VoicePlaybackSnapshot snapshot)
        {
            snapshot = default;
            if (!_hasLatestPlayback)
            {
                return false;
            }

            CriAtomExPlayback.Status status = _latestPlayback.GetStatus();
            if (status == CriAtomExPlayback.Status.Removed)
            {
                _hasLatestPlayback = false;
                return false;
            }

            if (status != CriAtomExPlayback.Status.Playing)
            {
                return false;
            }

            if (_latestWaveSampleCount <= 0 && _latestPlayback.GetFormatInfo(out CriAtomEx.FormatInfo formatInfo))
            {
                _latestWaveSampleCount = formatInfo.numSamples;
            }

            // 音とのずれを小さくするため、再生済みサンプル数を優先し、取れないときだけ経過時間を使う。
            double playedSeconds =
                _latestPlayback.GetNumPlayedSamples(out long playedSamples, out int samplingRate) && samplingRate > 0
                    ? (double)playedSamples / samplingRate
                    : _latestPlayback.GetTime() / MILLISECONDS_PER_SECOND;

            snapshot = new VoicePlaybackSnapshot(
                _latestPlayback.id, _latestCueName, _latestWaveSampleCount, Math.Max(0d, playedSeconds));
            return true;
        }

        /// <summary>
        ///     CriAtomSourceに設定されているVoice Cueを再生する。
        /// </summary>
        public void Play()
        {
            RecordLatestPlayback(_source.Play(), _source.cueName);
        }

        /// <summary>
        ///     指定したCueNameを設定してVoiceを再生ｓ。 
        /// </summary>
        /// <param name="cueName"> VoiceのCue名。 </param>
        public void Play(string cueName)
        {
            if (string.IsNullOrWhiteSpace(cueName))
            {
                Play();
                return;
            }

            _source.cueName = cueName;
            Play();
        }

        /// <summary>
        ///     Voiceを停止します。
        /// </summary>
        public void Stop()
        {
            StopVoice();
            _source.Stop();
        }

        /// <summary>
        ///     Voice全体音量の比率を適用します。
        /// </summary>
        /// <param name="volumeRatio"> 0から1の音量比率。 </param>
        public void ApplyVolume(float volumeRatio)
        {
            _source.volume = _baseVolume * volumeRatio;
        }

        /// <inheritdoc/>
        public void BindVolumeRegistrar(IAudioVolumeRegistrar registrar)
        {
            Registration.Bind(registrar);
        }

        private const double MILLISECONDS_PER_SECOND = 1000d;

        private CriAtomSource _source;
        private CriAtomExPlayback _latestPlayback;
        private string _latestCueName;
        private long _latestWaveSampleCount;
        private bool _hasLatestPlayback;
        private CriAtomExPlayback _trackedVoice;
        private bool _hasTrackedVoice;
        private AudioVolumeRegistration _registration;
        private float _baseVolume = 1f;
        private bool _baseVolumeCaptured;

        /// <summary> 音量管理への登録状態。Awake より先に登録窓口を受け取れるよう、最初に使うときに作る。 </summary>
        private AudioVolumeRegistration Registration => _registration ??= new AudioVolumeRegistration(
            registrar => registrar.RegisterVoice(this),
            registrar => registrar.UnregisterVoice(this));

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
        ///     再生中のボイスを止め、音量管理から自身の登録を解除する。
        /// </summary>
        private void OnDisable()
        {
            StopVoice();
            Registration.Deactivate();
        }

        /// <summary>
        ///     再生状況を調べられるよう、最後に始めた再生を記録する。
        /// </summary>
        private void RecordLatestPlayback(CriAtomExPlayback playback, string cueName)
        {
            _latestPlayback = playback;
            _latestCueName = cueName;
            _latestWaveSampleCount = 0;
            _hasLatestPlayback = playback.id != CriAtomExPlayback.invalidId;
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
