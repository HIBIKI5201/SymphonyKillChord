using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.Common
{
    /// <summary>
    ///     電源の記号(上が欠けた円と縦線)を描くアイコン要素。
    ///     画像アセットを使わずに描くため、色と太さはUSSの color と、このクラスの定数で決まる。
    /// </summary>
    public sealed class PowerIconElement : VisualElement
    {
        /// <summary>
        ///     アイコン要素を初期化する。
        /// </summary>
        public PowerIconElement()
        {
            AddToClassList(USS_CLASS_NAME);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += HandleGenerateVisualContent;
        }

        /// <summary> アイコン要素に付けるUSSクラス名。 </summary>
        public const string USS_CLASS_NAME = "power-icon";

        // 円の半径と線の太さは、要素の短い辺に対する割合で決める。
        private const float RADIUS_RATIO = 0.34f;
        private const float LINE_WIDTH_RATIO = 0.1f;
        // 円の上側を欠けさせる角度(度)。0度が右、時計回りに増える。
        private const float ARC_START_DEGREES = -55f;
        private const float ARC_END_DEGREES = 235f;
        // 縦線の上端と下端の位置(半径に対する割合、中心から上方向)。
        private const float LINE_TOP_RATIO = 1.15f;
        private const float LINE_BOTTOM_RATIO = 0.2f;

        /// <summary>
        ///     要素の大きさに合わせて電源の記号を描く。
        /// </summary>
        /// <param name="context"> 描画内容の生成先。 </param>
        private void HandleGenerateVisualContent(MeshGenerationContext context)
        {
            Rect rect = contentRect;
            float size = Mathf.Min(rect.width, rect.height);
            if (size <= 0f)
            {
                return;
            }

            Vector2 center = rect.center;
            float radius = size * RADIUS_RATIO;

            Painter2D painter = context.painter2D;
            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = size * LINE_WIDTH_RATIO;
            painter.lineCap = LineCap.Round;

            // 上が欠けた円を描く。
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(ARC_START_DEGREES), Angle.Degrees(ARC_END_DEGREES));
            painter.Stroke();

            // 欠けた部分を通る縦線を描く。
            painter.BeginPath();
            painter.MoveTo(new Vector2(center.x, center.y - radius * LINE_TOP_RATIO));
            painter.LineTo(new Vector2(center.x, center.y - radius * LINE_BOTTOM_RATIO));
            painter.Stroke();
        }
    }
}
