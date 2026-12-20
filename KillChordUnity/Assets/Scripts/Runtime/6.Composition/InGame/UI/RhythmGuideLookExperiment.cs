using KillChord.Runtime.Domain.Persistent.Experiment;
using KillChord.Runtime.View.InGame.Music;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     試遊で見比べるリズムUIの見た目の案を、リズムガイドへ反映する静的クラスです。
    /// </summary>
    public static class RhythmGuideLookExperiment
    {
        /// <summary>
        ///     ゲージ注視の改善案の見た目を、最初の描画の前に反映します。
        ///     <para> リング型の案が有効なときは、リングのViewを作って返します。破棄は呼び出し側が行います。 </para>
        /// </summary>
        /// <param name="rhythmGuideView"> 反映先のリズムゲージです。 </param>
        /// <param name="experimentSettings"> 試遊の案の設定です。 </param>
        /// <param name="reducedWaveScale"> 波を小さくする案で、伸び縮みの差に掛ける倍率です。 </param>
        /// <param name="logContext"> ログに添えるオブジェクトです。 </param>
        /// <returns> 作ったリングのViewです。リング型の案でないか、作れなかった場合はnullです。 </returns>
        public static RhythmGuideRingView Apply(
            RhythmGuideBarView rhythmGuideView,
            GaugeGazeExperimentSettings experimentSettings,
            float reducedWaveScale,
            Object logContext)
        {
            rhythmGuideView.SetWaveScale(
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.GaugeWaveReduction) ? reducedWaveScale : 1f);
            rhythmGuideView.SetOneBarGaugeMode(
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.OneBarGauge));
            rhythmGuideView.SetLookOptions(
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.InwardGauge),
                experimentSettings.GaugeStepsPerBar,
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.JustBarDesign));

            // スキル入力の表示の初期化で動かし済みの場合、ここでは動かない。
            if (experimentSettings.IsEnabled(GaugeGazeExperimentFeature.CenteredGauge))
            {
                rhythmGuideView.MoveToScreenCenter();
            }

            bool isLargeRing = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.LargeRing);
            bool isScreenEdgeRing = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.ScreenEdgeRing);
            bool isHalfScreenEdgeRing = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.HalfScreenEdgeRing);
            bool isRingActive = isLargeRing || isScreenEdgeRing || isHalfScreenEdgeRing;
            rhythmGuideView.SetGaugeHidden(isRingActive);
            if (!isRingActive)
            {
                return null;
            }

            // リングは画面全体を使うため、ゲージと同じキャンバスの一番上の階層に置く。
            Canvas canvas = rhythmGuideView.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning(
                    $"[{nameof(RhythmGuideLookExperiment)}] キャンバスが見つからないため、リング型の案を出せません。",
                    logContext);
                rhythmGuideView.SetGaugeHidden(false);
                return null;
            }

            GameObject ringObject = new GameObject(nameof(RhythmGuideRingView), typeof(RectTransform));
            ringObject.layer = rhythmGuideView.gameObject.layer;
            ringObject.transform.SetParent(canvas.rootCanvas.transform, false);
            RhythmGuideRingView ringView = ringObject.AddComponent<RhythmGuideRingView>();
            RhythmGuideRingShape shape = isHalfScreenEdgeRing
                ? RhythmGuideRingShape.HalfScreenEdge
                : isScreenEdgeRing ? RhythmGuideRingShape.ScreenEdge : RhythmGuideRingShape.LargeCircle;
            ringView.Initialize(
                shape,
                beatCount => rhythmGuideView.TryGetBeatColor(beatCount, out Color color) ? color : Color.white,
                rhythmGuideView.LockedColor,
                experimentSettings.IsEnabled(GaugeGazeExperimentFeature.OneBarGauge),
                experimentSettings.GaugeStepsPerBar);
            return ringView;
        }
    }
}
