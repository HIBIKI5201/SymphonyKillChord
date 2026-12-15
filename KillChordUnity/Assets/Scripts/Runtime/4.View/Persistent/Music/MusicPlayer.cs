using CriWare;
using KillChord.Runtime.Adaptor.Persistent.Music;
using KillChord.Runtime.Utility.Diagnostics;
using KillChord.Runtime.View.InGame.Music;
using R3;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Music
{
    /// <summary>
    ///     音楽再生の実装を行うViewクラス。
    /// </summary>
    [RequireComponent(typeof(CriAtomSource)), DefaultExecutionOrder(-1000)]
    [AddComponentMenu("KillChord/View/Music/MusicPlayer")]
    public class MusicPlayer : MonoBehaviour, IVolumeManager, IBgmCuePlayer, IBgmSelectorPlayer
    {
        /// <summary> 音楽用ビューモデル。 </summary>
        public MusicViewModel MusicVM => _musicVm;

        /// <summary> 現在の曲の累計再生時間を取得。 </summary>
        public double Time => _playback.time / MILLISECONDS_PER_SECOND;

        /// <summary>
        ///     ビューモデルをバインドする。
        /// </summary>
        /// <param name="musicViewModel"> 音楽用ビューモデル。 </param>
        public void Bind(MusicViewModel musicViewModel)
        {
            _musicVm = musicViewModel;
            musicViewModel.CueName.Subscribe(ChangeBgm).RegisterTo(destroyCancellationToken);
        }

        /// <summary>
        ///     初期化処理を行う。
        /// </summary>
        public void Initialize()
        {
            _cri = GetComponent<CriAtomSource>();
            _cri.player?.SetVoicePriority(255);
            CaptureBaseVolume();
        }

        /// <summary>
        ///     再生するBGM CueをViewModelへ設定する。
        /// </summary>
        /// <param name="cueName"> 再生するCue名。空の場合は停止する。 </param>
        public void SetCue(string cueName)
        {
            _musicVm?.UpdateMusicCue(cueName);
        }

        /// <summary>
        ///     BGM全体音量の比率を適用する。
        /// </summary>
        /// <param name="volumeRatio"> 0から1の音量比率。 </param>
        public void SetVolume(float volumeRatio)
        {
            _volumeRatio = volumeRatio;
            ApplyVolume();
        }

        /// <summary>
        ///     保存済み音量とは独立したBGM演出用の音量倍率を設定します。
        /// </summary>
        /// <param name="volumeRatio"> 演出用の0から1の音量倍率です。 </param>
        public void SetPresentationVolume(float volumeRatio)
        {
            _presentationVolumeRatio = Mathf.Clamp01(volumeRatio);
            ApplyVolume();
        }

        /// <summary>
        ///     現在の音量の倍率を返す。
        /// </summary>
        public float GetVolume()
        {
            return _volumeRatio;
        }

        /// <summary>
        ///     再生中BGMのセレクターラベルを設定する。
        ///     実際の音の切り替えはCRI側のブロック境界で反映される。
        /// </summary>
        /// <param name="selectorName"> セレクター名。 </param>
        /// <param name="labelName"> 設定するセレクターラベル名。 </param>
        public void SetSelectorLabel(string selectorName, string labelName)
        {
            if (_cri == null || string.IsNullOrEmpty(selectorName) || string.IsNullOrEmpty(labelName))
            {
                return;
            }

            _cri.player.SetSelectorLabel(selectorName, labelName);

            // 再生中のプレイバックへ反映する。未再生時はUpdateの対象が無く、
            // 設定値は次のPlayに引き継がれるため呼び出さない。
            if (_isPlaying)
            {
                _cri.player.Update(_playback);
            }
        }

        /// <summary>
        ///     BGMへ一時的にローパスフィルターをかける。指定時間が過ぎると自動で解除する。
        ///     ジャスト回避の瞬間に集中感を出すために使う。
        /// </summary>
        /// <param name="durationSeconds"> フィルターをかける時間（実時間・秒）。 </param>
        /// <param name="normalizedCutoff">
        ///     カットオフ周波数。対数軸上の24Hz〜24000Hzを0〜1に正規化した値（1でフィルターなし）。
        /// </param>
        public void PlayLowPassPulse(float durationSeconds, float normalizedCutoff)
        {
            if (_cri == null || _cri.player == null || durationSeconds <= 0f)
            {
                return;
            }

            _lowPassRemainingSeconds = durationSeconds;
            ApplyLowPass(Mathf.Clamp01(normalizedCutoff));
        }

        /// <summary>
        ///     今のBGMで実際に鳴らしたサンプル数を取得する。再生時間とのずれを調べるログで使う。
        /// </summary>
        /// <param name="numSamples"> 鳴らしたサンプル数です。 </param>
        /// <param name="samplingRate"> サンプリングレートです。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        public bool TryGetPlayedSamples(out long numSamples, out int samplingRate)
        {
            numSamples = 0;
            samplingRate = 0;
            if (_cri == null || !_isPlaying)
            {
                return false;
            }

            return _playback.GetNumPlayedSamples(out numSamples, out samplingRate) && samplingRate > 0;
        }

        /// <summary>
        ///     今のBGMのビート同期情報（Atom Craft のキューに設定した小節・拍・拍の進捗・BPM）を取得する。
        ///     キューにビート同期情報がない場合や、キューリンクなどで間接的に再生している場合は取得できない。
        /// </summary>
        /// <param name="info"> ビート同期情報です。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        public bool TryGetBeatSyncInfo(out CriAtomExBeatSync.Info info)
        {
            info = default;
            if (_cri == null || !_isPlaying)
            {
                return false;
            }

            return _playback.GetBeatSyncInfo(out info);
        }

        /// <summary>
        ///     BGM再生、及び再生時間を一時停止する。
        /// </summary>
        public void PauseBGM()
        {
            _cri.Pause(true);
        }

        /// <summary>
        ///     BGM再生、及び再生時間の進行を再開する。
        /// </summary>
        public void ResumeBGM()
        {
            _cri.Pause(false);
        }

        private const double MILLISECONDS_PER_SECOND = 1000d;

        private CriAtomSource _cri;
        private CriAtomExPlayback _playback;
        private MusicViewModel _musicVm;
        private bool _isPlaying;
        private float _baseVolume = 1f;
        private float _volumeRatio = 1f;
        private float _presentationVolumeRatio = 1f;
        private bool _baseVolumeCaptured;
        private float _lowPassRemainingSeconds;

        /// <summary> フィルターなしを表すカットオフの正規化値。 </summary>
        private const float NO_FILTER_CUTOFF = 1f;
        /// <summary> 帯域の下側をカットしないことを表す正規化値。 </summary>
        private const float NO_HIGH_PASS_CUTOFF = 0f;

        /// <summary>
        ///     ローパスの残り時間を進め、時間が来たらフィルターを解除する。
        ///     スロー演出の影響を受けないよう実時間で数える。
        /// </summary>
        private void Update()
        {
            if (_lowPassRemainingSeconds <= 0f)
            {
                return;
            }

            _lowPassRemainingSeconds -= UnityEngine.Time.unscaledDeltaTime;
            if (_lowPassRemainingSeconds <= 0f)
            {
                _lowPassRemainingSeconds = 0f;
                ApplyLowPass(NO_FILTER_CUTOFF);
            }
        }

        /// <summary>
        ///     BGMのバンドパスフィルターの上側を指定値にし、再生中の音へ反映する。
        /// </summary>
        /// <param name="normalizedCutoff"> 上側のカットオフ（0〜1）。 </param>
        private void ApplyLowPass(float normalizedCutoff)
        {
            if (_cri == null || _cri.player == null)
            {
                return;
            }

            _cri.player.SetBandpassFilterParameters(NO_HIGH_PASS_CUTOFF, normalizedCutoff);
            if (_isPlaying)
            {
                _cri.player.Update(_playback);
            }
        }

        /// <summary>
        ///     最新の音量設定に演出用倍率を掛けてBGMへ反映します。
        /// </summary>
        private void ApplyVolume()
        {
            if (_cri != null)
            {
                _cri.volume = _baseVolume * _volumeRatio * _presentationVolumeRatio;
            }
        }

        /// <summary>
        ///     BGMを変更して再生する。
        /// </summary>
        /// <param name="cueName"> 新しいキュー名。 </param>
        private void ChangeBgm(string cueName)
        {
            if (_cri == null)
            {
                return;
            }

            string currentCueName = _cri.cueName;

            if (string.IsNullOrEmpty(cueName))
            {
                StopBgm();
                DevLog.Log("BGMの再生を停止します。");
                return;
            }

            if (cueName == currentCueName)
            {
                DevLog.Log("cueNameが元と同じです。");
                return;
            }

            StopBgm();

            _cri.cueName = cueName;
            _playback = _cri.Play();
            _isPlaying = true;
        }

        /// <summary>
        ///     BGMの再生を停止する。
        /// </summary>
        private void StopBgm()
        {
            if (_cri == null)
            {
                return;
            }

            _playback.Stop();
            _cri.cueName = string.Empty;
            _isPlaying = false;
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

            _baseVolume = _cri.volume;
            _baseVolumeCaptured = true;
        }
    }
}
