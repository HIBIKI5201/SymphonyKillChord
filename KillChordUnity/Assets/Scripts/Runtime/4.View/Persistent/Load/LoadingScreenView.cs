using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.View.Persistent.Localization;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KillChord.Runtime.View.Persistent.Load
{
    /// <summary>
    ///     ロード画面をロード進捗を表示するViewクラス。
    /// </summary>
    [AddComponentMenu("KillChord/View/Load/LoadingScreenView")]
    public sealed class LoadingScreenView : MonoBehaviour
    {
        /// <summary>
        ///     ロード画面コントローラーを設定する。
        /// </summary>
        /// <param name="loadingScreenController"></param>
        public void Initialize(LoadingScreenController loadingScreenController)
        {
            Unsubscribe();

            _controller = loadingScreenController;

            Subscribe();

            if (_controller != null && _controller.IsLoading)
            {
                ApplyRandomTip();
                SetVisible(true);
                StartMedalRotation();
                StartLoadingTextAnimation();
            }
            else
            {
                ApplyProgress(0f);
                SetVisible(false);
            }
        }

        /// <summary>
        ///     購読を解除し、再生中のモーションを止める。
        /// </summary>
        private void OnDestroy()
        {
            Unsubscribe();
            DisposeTipTexts();
            _handle.TryCancel();
            _medalHandle.TryCancel();
            _visibilityHandle.TryCancel();

            if (_loadingTextHandles != null)
            {
                foreach (MotionHandle handle in _loadingTextHandles)
                {
                    handle.TryCancel();
                }
            }
        }

        /// <summary>
        ///     ロード画面イベントを購読する。
        /// </summary>
        private void Subscribe()
        {
            if (_controller == null || _isSubscribed)
            {
                return;
            }

            _controller.OnLoadingStarted +=
                HandleLoadingStarted;

            _controller.OnLoadingProgressChanged +=
                HandleLoadingProgressChanged;

            _controller.OnLoadingCompleted +=
                HandleLoadingCompleted;

            _controller.OnLoadingFinishing +=
                HandleLoadingFinishing;

            _isSubscribed = true;
        }

        /// <summary>
        ///     ロード画面イベントの購読を解除する。
        /// </summary>
        private void Unsubscribe()
        {
            if (_controller == null || !_isSubscribed)
            {
                return;
            }

            _controller.OnLoadingStarted -=
                HandleLoadingStarted;

            _controller.OnLoadingProgressChanged -=
                HandleLoadingProgressChanged;

            _controller.OnLoadingCompleted -=
                HandleLoadingCompleted;

            _controller.OnLoadingFinishing -=
                HandleLoadingFinishing;

            _isSubscribed = false;
        }

        /// <summary>
        ///     ロード開始時に、画面を暗転させてからロード画面を表示する。
        /// </summary>
        private void HandleLoadingStarted()
        {
            ApplyProgress(0f);
            ApplyRandomTip();
            ShowWithFade();
            StartMedalRotation();
            StartLoadingTextAnimation();
        }

        /// <summary>
        ///     正常終了の前に、ロード画面の上を暗転させる。
        /// </summary>
        private void HandleLoadingFinishing()
        {
            if (_fadeImage == null)
            {
                return;
            }

            _handle.TryCancel();
            _visibilityHandle.TryCancel();

            _visibilityHandle = LMotion.Create(_fadeImage.fillAmount, 1f, GetScreenFadeDuration())
                .WithEase(Ease.InCirc)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToFillAmount(_fadeImage);
        }

        /// <summary>
        ///     ロード進捗をUIへ反映する。
        /// </summary>
        /// <param name="progress"> 0から1の進捗。 </param>
        private void HandleLoadingProgressChanged(float progress)
        {
            ApplyProgress(progress);
        }

        /// <summary>
        ///     ロード終了時に画面をフェードアウトして非表示にする。
        /// </summary>
        /// <param name="success"> ロードが成功したかどうか。 </param>
        private void HandleLoadingCompleted(bool success)
        {
            if (success)
            {
                ApplyProgress(1f);
            }

            StopMedalRotation();
            StopLoadingTextAnimation();
            HideWithFade();
        }

        /// <summary>
        ///     Tipsをランダムに選んで表示する。
        /// </summary>
        private void ApplyRandomTip()
        {
            // Tips設定が存在する場合はランダムにTipsを取得し、存在しない場合はデフォルト値（空文字列）を設定する。
            LoadingTip tip = _tipsConfig != null ? _tipsConfig.GetRandomTip() : default;

            // 起動直後は保存された言語がまだ反映されていないため、言語が決まった後にも訳し直す。
            DisposeTipTexts();
            if (_tipsTitleText != null)
            {
                _tipTitleLocalizedText = new LocalizedMasterText(tip.Title, text => _tipsTitleText.SetText(text));
            }

            if (_tipsText != null)
            {
                _tipBodyLocalizedText = new LocalizedMasterText(tip.Body, text => _tipsText.SetText(text));
            }
        }

        /// <summary>
        ///     表示中のTipsの、言語の変更通知を解除する。
        /// </summary>
        private void DisposeTipTexts()
        {
            _tipTitleLocalizedText?.Dispose();
            _tipBodyLocalizedText?.Dispose();
            _tipTitleLocalizedText = null;
            _tipBodyLocalizedText = null;
        }

        /// <summary>
        ///     勲章の回転を開始する。
        /// </summary>
        private void StartMedalRotation()
        {
            _medalHandle.TryCancel();

            if (_medalHandle == null)
            {
                return;
            }

            _medalInitialEulerAngles = _medalTransform.localEulerAngles;
            PlayMedalRotation();
        }

        /// <summary>
        ///     勲章を1回転させるアニメーションを再帰的に実行する。
        /// </summary>
        private void PlayMedalRotation()
        {
            if (!_isVisible || _medalTransform == null)
            {
                return;
            }

            _medalHandle = LSequence.Create()
                .Append(LMotion.Create(0f, 360f, _medalRotationDuration)
                    .WithEase(_medalRotationEase)
                    .Bind(this, (value, state) =>
                        state.ApplyMedalRotation(value)))
                .AppendInterval(_medalRotationDelay)
                .Run(sequence => sequence
                    .WithOnComplete(() => PlayMedalRotation()));
        }

        /// <summary>
        ///     勲章のY軸回転を適用する。
        /// </summary>
        /// <param name="angle"> 回転させる角度（度） </param>
        private void ApplyMedalRotation(float angle)
        {
            if (_medalTransform == null)
            {
                return;
            }

            Vector3 eulerAngles = _medalInitialEulerAngles;
            eulerAngles.y += angle;
            _medalTransform.localEulerAngles = eulerAngles;
        }

        /// <summary>
        ///     勲章の回転を停止する。
        /// </summary>
        private void StopMedalRotation()
        {
            _medalHandle.TryCancel();

            if (_medalHandle == null)
            {
                return;
            }

            _medalTransform.localEulerAngles = _medalInitialEulerAngles;
        }

        /// <summary>
        ///     ロードテキストの文字ジャンプアニメーションを開始する。
        /// </summary>
        private void StartLoadingTextAnimation()
        {
            StopLoadingTextAnimation();
            PlayLoadingTextWave();
        }

        /// <summary>
        ///     ロードテキストを先頭の文字から末尾の文字まで順番にジャンプさせる。
        ///     末尾の文字のジャンプが完了すると再度呼び出され、波が繰り返される。
        /// </summary>
        private void PlayLoadingTextWave()
        {
            if (!_isVisible || _loadingText == null)
            {
                return;
            }

            _loadingText.ForceMeshUpdate();
            int characterCount = _loadingText.textInfo.characterCount;
            _loadingTextHandles = new MotionHandle[characterCount];

            for (int i = 0; i < characterCount; i++)
            {
                int charIndex = i;
                var builder = LMotion.Create(0f, _loadingTextJumpHeight, _loadingTextJumpDuration)
                    .WithEase(_loadingTextJumpEase)
                    .WithLoops(JUMP_LOOP_COUNT, LoopType.Yoyo)
                    .WithDelay(charIndex * _loadingTextStaggerInterval);

                // 末尾の文字だけジャンプ完了時に波を再生し直し、先頭から繰り返す。
                _loadingTextHandles[i] = charIndex == characterCount - 1
                    ? builder.WithOnComplete(PlayLoadingTextWave).BindToTMPCharPositionY(_loadingText, charIndex)
                    : builder.BindToTMPCharPositionY(_loadingText, charIndex);
            }
        }

        /// <summary>
        ///     ロードテキストの文字ジャンプアニメーションを停止する。
        /// </summary>
        private void StopLoadingTextAnimation()
        {
            if (_loadingTextHandles != null)
            {
                foreach (MotionHandle handle in _loadingTextHandles)
                {
                    handle.TryCancel();
                }

                _loadingTextHandles = null;
            }

            if (_loadingText != null)
            {
                _loadingText.ForceMeshUpdate();
            }
        }

        /// <summary>
        ///     ロード進捗を表示へ反映する。
        /// </summary>
        /// <param name="progress"> 0から1の進捗。 </param>
        private void ApplyProgress(float progress)
        {
            progress = Mathf.Clamp01(progress);
            if (_progressImage == null)
            {
                return;
            }
            if (_progressImage.fillAmount == progress)
            {
                return;
            }

            _progressImage.fillAmount = progress;
            _progressText.SetText(((int)(progress * 100f)).ToString("00") + '%');
        }

        /// <summary>
        ///     ロード画面の表示状態を変更する。
        /// </summary>
        /// <param name="isVisible"> 表示する場合はtrue。 </param>
        private void SetVisible(bool isVisible)
        {
            _isVisible = isVisible;

            if (_canvasGroup == null)
            {
                return;
            }

            _visibilityHandle.TryCancel();

            _canvasGroup.alpha = isVisible ? 1f : 0f;
            _canvasGroup.interactable = isVisible;
            _canvasGroup.blocksRaycasts = isVisible;

            if (isVisible)
            {
                _handle.TryComplete();
                _handle = LMotion.Create(1f, 0f, 0.3f)
                    .WithEase(Ease.OutCirc)
                    .BindToFillAmount(_fadeImage);
            }
        }

        /// <summary>
        ///     画面を暗転させた後、暗転を払ってロード画面を表示する。
        ///     暗転の間に遷移元のシーンが破棄されるので、シーンの無い画面を見せない。
        /// </summary>
        private void ShowWithFade()
        {
            _isVisible = true;

            if (_canvasGroup == null)
            {
                NotifyScreenCovered();
                return;
            }

            _handle.TryCancel();
            _visibilityHandle.TryCancel();

            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;

            if (_fadeImage == null)
            {
                _canvasGroup.alpha = 1f;
                NotifyScreenCovered();
                return;
            }

            // 最前面の黒い画像でロード画面を覆ったまま、全体を表示して暗転させる。
            // ポーズ中などでも暗転し切るよう、timeScaleに左右されないで動かす。
            _fadeImage.fillAmount = 1f;
            float screenFadeDuration = GetScreenFadeDuration();
            if (screenFadeDuration <= 0f)
            {
                _canvasGroup.alpha = 1f;
                NotifyScreenCovered();
                _visibilityHandle = LMotion.Create(1f, 0f, LOADING_SCREEN_REVEAL_DURATION)
                    .WithEase(Ease.OutCirc)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .BindToFillAmount(_fadeImage);
                return;
            }

            // 暗転し切ったことを通知し、ロード処理が遷移元のシーンを触れるようにする。
            _visibilityHandle = LSequence.Create()
                .Append(LMotion.Create(_canvasGroup.alpha, 1f, screenFadeDuration)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .WithOnComplete(NotifyScreenCovered)
                    .BindToAlpha(_canvasGroup))
                .Append(LMotion.Create(1f, 0f, LOADING_SCREEN_REVEAL_DURATION)
                    .WithEase(Ease.OutCirc)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .BindToFillAmount(_fadeImage))
                .Run();
        }

        /// <summary>
        ///     画面が暗転し切ったことをコントローラーへ通知する。
        /// </summary>
        private void NotifyScreenCovered()
        {
            _controller?.NotifyScreenCovered();
        }

        /// <summary>
        ///     ロード画面の前後で画面を暗転させる時間を取得する。
        /// </summary>
        /// <returns> 暗転にかける時間（秒）。コントローラーが無い場合は0。 </returns>
        private float GetScreenFadeDuration()
        {
            return _controller != null ? _controller.ScreenFadeDuration : 0f;
        }

        /// <summary>
        ///     ロード完了時に、ロード画面をアルファフェードで非表示にする。
        /// </summary>
        private void HideWithFade()
        {
            _isVisible = false;

            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            _visibilityHandle.TryCancel();

            if (_hideFadeDuration <= 0f)
            {
                _canvasGroup.alpha = 0f;
                return;
            }

            _visibilityHandle = LMotion.Create(_canvasGroup.alpha, 0f, _hideFadeDuration)
                .WithEase(_hideFadeEase)
                .BindToAlpha(_canvasGroup);
        }

        /// <summary>
        ///     文字ジャンプ1回分（往路・復路）を表すループ回数。
        /// </summary>
        private const int JUMP_LOOP_COUNT = 2;

        /// <summary> 暗転の後、黒い画像を払ってロード画面を見せる時間（秒）。 </summary>
        private const float LOADING_SCREEN_REVEAL_DURATION = 0.3f;

        [SerializeField, Tooltip("ロード画面のCanvasGroup")]
        private CanvasGroup _canvasGroup;

        [Header("非表示フェード設定")]
        [SerializeField, Min(0f), Tooltip("ロード完了時にロード画面をフェードアウトする時間（秒）。0でフェードなしの瞬時非表示。")]
        private float _hideFadeDuration = 0.25f;

        [SerializeField, Tooltip("ロード完了時のフェードアウトに使用するイージング")]
        private Ease _hideFadeEase = Ease.OutCubic;

        [SerializeField, Tooltip("伸縮するロードゲージのImage（FillAmountに使う）")]
        private Image _progressImage;

        [SerializeField, Tooltip("ロードの進捗を表示するテキスト。")]
        private TMP_Text _progressText;

        [SerializeField, Tooltip("画面のフェードに使う Image。")]
        private Image _fadeImage;

        [Header("Tips表示設定")]
        [SerializeField, Tooltip("ロード画面に表示するTipsの設定")]
        private LoadingTipsConfig _tipsConfig;

        [SerializeField, Tooltip("ロード画面に表示するTipsのタイトルText")]
        private TMP_Text _tipsTitleText;

        [SerializeField, Tooltip("ロード画面に表示するTipsの本文Text")]
        private TMP_Text _tipsText;

        [Header("勲章回転設定")]
        [SerializeField, Tooltip("Y軸回転させる勲章")]
        private RectTransform _medalTransform;

        [SerializeField, Min(0.01f), Tooltip("勲章が1回転するのにかかる時間（秒）")]
        private float _medalRotationDuration;

        [SerializeField, Tooltip("勲章が1回転した後に待機する時間（秒）")]
        private float _medalRotationDelay;

        [SerializeField, Tooltip("勲章の回転に使用するイージング")]
        private Ease _medalRotationEase;

        [Header("ロードテキスト演出設定")]
        [SerializeField, Tooltip("文字ごとにジャンプさせるロードテキスト")]
        private TMP_Text _loadingText;

        [SerializeField, Min(0f), Tooltip("文字がジャンプする高さ")]
        private float _loadingTextJumpHeight = 8f;

        [SerializeField, Min(0.01f), Tooltip("1文字がジャンプ（片道）にかかる時間（秒）")]
        private float _loadingTextJumpDuration = 0.25f;

        [SerializeField, Min(0f), Tooltip("隣接する文字間のジャンプ開始遅延（秒）")]
        private float _loadingTextStaggerInterval = 0.05f;

        [SerializeField, Tooltip("文字ジャンプのイージング")]
        private Ease _loadingTextJumpEase = Ease.OutQuad;

        private LoadingScreenController _controller;
        private bool _isSubscribed;
        private bool _isVisible;
        private Vector3 _medalInitialEulerAngles;
        private MotionHandle _handle;
        private MotionHandle _medalHandle;
        private MotionHandle _visibilityHandle;
        private MotionHandle[] _loadingTextHandles;
        private LocalizedMasterText _tipTitleLocalizedText;
        private LocalizedMasterText _tipBodyLocalizedText;
    }
}
