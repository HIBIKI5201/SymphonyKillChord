using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using KillChord.Runtime.View.InGame.Music;
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     チュートリアルの時計型のリズムUIと、目標ステップでUIを隠す指定を購読し、
    ///     リズムゲージ・リング・時計のどれを出すかを決めるクラスです。
    ///     <para> 破棄すると購読を解除し、作った時計のViewを破棄します。 </para>
    /// </summary>
    public sealed class RhythmGuideGaugeVisibilityBinding : IDisposable
    {
        /// <summary>
        ///     購読を始め、今の状態を表示へ反映します。
        /// </summary>
        /// <param name="rhythmGuideView"> 出し入れするリズムゲージです。 </param>
        /// <param name="ringView"> リング型の案のViewです。無ければnullです。 </param>
        /// <param name="isRingActive"> リング型の案を出している場合はtrueです。 </param>
        /// <param name="rhythmClockState"> 時計型のUIを出すかの状態です。無ければnullです。 </param>
        /// <param name="hudVisibilityState"> 目標ステップでUIを隠す状態です。無ければnullです。 </param>
        /// <param name="clockTargetBeatCountProvider"> 今の課題の拍子を返す処理です。 </param>
        /// <param name="clockRadius"> 時計型のUIの大きさの基準（キャンバスの単位）です。 </param>
        /// <param name="clockPosition"> 時計型のUIの中心の位置（画面の下の中央から、キャンバスの単位）です。 </param>
        /// <param name="logContext"> ログに添えるオブジェクトです。 </param>
        public RhythmGuideGaugeVisibilityBinding(
            RhythmGuideBarView rhythmGuideView,
            RhythmGuideRingView ringView,
            bool isRingActive,
            RhythmClockState rhythmClockState,
            MissionHudVisibilityState hudVisibilityState,
            Func<int?> clockTargetBeatCountProvider,
            float clockRadius,
            Vector2 clockPosition,
            Object logContext)
        {
            _rhythmGuideView = rhythmGuideView;
            _ringView = ringView;
            _isRingActive = isRingActive;
            _clockTargetBeatCountProvider = clockTargetBeatCountProvider;
            _clockRadius = clockRadius;
            _clockPosition = clockPosition;
            _logContext = logContext;

            // チュートリアルの時計型のリズムUIは、ステップ進入時アクションで切り替わったときに出し入れする。
            _clockState = rhythmClockState;
            if (_clockState != null)
            {
                _clockState.OnClockModeChanged += HandleClockModeChanged;
                HandleClockModeChanged(_clockState.IsClockMode);
            }

            // 目標ステップでリズムゲージを隠す指定も、ゲージの出し入れに加える。
            _hudVisibilityState = hudVisibilityState;
            if (_hudVisibilityState != null)
            {
                _hudVisibilityState.OnVisibilityChanged += ApplyGaugeVisibility;
                ApplyGaugeVisibility();
            }
        }

        /// <summary>
        ///     購読を解除し、作った時計のViewを破棄します。
        /// </summary>
        public void Dispose()
        {
            if (_hudVisibilityState != null)
            {
                _hudVisibilityState.OnVisibilityChanged -= ApplyGaugeVisibility;
                _hudVisibilityState = null;
            }

            if (_clockState != null)
            {
                _clockState.OnClockModeChanged -= HandleClockModeChanged;
                _clockState = null;
            }

            _clockViewModel?.Dispose();
            _clockViewModel = null;
            if (_clockView != null)
            {
                Object.Destroy(_clockView.gameObject);
                _clockView = null;
            }
        }

        private readonly RhythmGuideBarView _rhythmGuideView;
        private readonly RhythmGuideRingView _ringView;
        private readonly bool _isRingActive;
        private readonly Func<int?> _clockTargetBeatCountProvider;
        private readonly float _clockRadius;
        private readonly Vector2 _clockPosition;
        private readonly Object _logContext;
        private RhythmClockState _clockState;
        private MissionHudVisibilityState _hudVisibilityState;
        private RhythmMetronomeView _clockView;
        private RhythmClockViewModel _clockViewModel;

        /// <summary>
        ///     時計型のUIを出すかが変わったとき、時計を出し入れし、リズムゲージを隠すかを切り替える。
        /// </summary>
        /// <param name="isClockMode"> 時計型のUIを出す場合はtrue。 </param>
        private void HandleClockModeChanged(bool isClockMode)
        {
            if (isClockMode)
            {
                EnsureClockView();
            }

            ApplyGaugeVisibility();
        }

        /// <summary>
        ///     時計型のUI、リング型の案、目標ステップでの指定から、リズムゲージとリングを出すかを決めて反映する。
        /// </summary>
        private void ApplyGaugeVisibility()
        {
            bool isClockMode = _clockState != null && _clockState.IsClockMode;
            bool isGaugeAllowed = _hudVisibilityState == null
                || _hudVisibilityState.IsVisible(MissionHudElement.RhythmGauge);
            _rhythmGuideView.SetGaugeHidden(isClockMode || _isRingActive || !isGaugeAllowed);
            if (_ringView != null)
            {
                _ringView.gameObject.SetActive(!isClockMode && isGaugeAllowed);
            }
        }

        /// <summary>
        ///     時計型のリズムUIのViewを、まだなければ作る。リズムゲージと同じキャンバスの一番上の階層に置く。
        /// </summary>
        private void EnsureClockView()
        {
            if (_clockView != null || _clockState == null)
            {
                return;
            }

            Canvas canvas = _rhythmGuideView.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning(
                    $"[{nameof(RhythmGuideGaugeVisibilityBinding)}] キャンバスが見つからないため、メトロノーム型のリズムUIを出せません。",
                    _logContext);
                return;
            }

            GameObject clockObject = new GameObject(nameof(RhythmMetronomeView), typeof(RectTransform));
            clockObject.layer = _rhythmGuideView.gameObject.layer;
            clockObject.transform.SetParent(canvas.rootCanvas.transform, false);
            _clockView = clockObject.AddComponent<RhythmMetronomeView>();
            _clockView.Initialize(
                _clockRadius,
                _clockPosition,
                beatCount => _rhythmGuideView.TryGetBeatColor(beatCount, out Color color) ? color : Color.white);
            _clockViewModel = new RhythmClockViewModel(
                _clockView,
                new RhythmClockPresenter(_clockState, _clockTargetBeatCountProvider));
        }
    }
}
