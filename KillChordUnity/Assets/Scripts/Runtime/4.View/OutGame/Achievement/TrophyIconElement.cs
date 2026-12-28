using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.Achievement
{
    /// <summary>
    ///     トロフィーの記号を描くアイコン要素。
    ///     画像アセットを使わずに描くため、色はUSSの color、形はこのクラスの定数で決まる。
    /// </summary>
    public sealed class TrophyIconElement : VisualElement
    {
        /// <summary>
        ///     アイコン要素を初期化する。
        /// </summary>
        public TrophyIconElement()
        {
            AddToClassList(USS_CLASS_NAME);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += HandleGenerateVisualContent;
        }

        /// <summary> アイコン要素に付けるUSSクラス名。 </summary>
        public const string USS_CLASS_NAME = "trophy-icon";

        // 位置と長さは、要素の短い辺に対する割合（中心が原点、下が正）で決める。
        private const float CUP_HALF_WIDTH = 0.26f;
        private const float CUP_TOP = -0.38f;
        private const float CUP_SIDE_BOTTOM = -0.12f;
        private const float CUP_BOTTOM = 0.14f;
        private const float HANDLE_RADIUS = 0.13f;
        private const float HANDLE_CENTER_Y = -0.2f;
        private const float STEM_HALF_WIDTH = 0.05f;
        private const float BASE_HALF_WIDTH = 0.2f;
        private const float BASE_TOP = 0.28f;
        private const float BASE_BOTTOM = 0.38f;
        private const float LINE_WIDTH = 0.07f;

        /// <summary>
        ///     要素の大きさに合わせてトロフィーを描く。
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

            Painter2D painter = context.painter2D;
            painter.fillColor = resolvedStyle.color;
            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = size * LINE_WIDTH;

            // 左右の取っ手を描く。
            StrokeHandle(painter, rect.center, size, -CUP_HALF_WIDTH);
            StrokeHandle(painter, rect.center, size, CUP_HALF_WIDTH);

            // 杯を描く。
            painter.BeginPath();
            painter.MoveTo(ToPoint(rect.center, size, -CUP_HALF_WIDTH, CUP_TOP));
            painter.LineTo(ToPoint(rect.center, size, CUP_HALF_WIDTH, CUP_TOP));
            painter.LineTo(ToPoint(rect.center, size, CUP_HALF_WIDTH, CUP_SIDE_BOTTOM));
            painter.QuadraticCurveTo(
                ToPoint(rect.center, size, CUP_HALF_WIDTH, CUP_BOTTOM),
                ToPoint(rect.center, size, 0f, CUP_BOTTOM));
            painter.QuadraticCurveTo(
                ToPoint(rect.center, size, -CUP_HALF_WIDTH, CUP_BOTTOM),
                ToPoint(rect.center, size, -CUP_HALF_WIDTH, CUP_SIDE_BOTTOM));
            painter.ClosePath();
            painter.Fill();

            // 支柱と台座を描く。
            FillBox(painter, rect.center, size, STEM_HALF_WIDTH, CUP_BOTTOM, BASE_TOP);
            FillBox(painter, rect.center, size, BASE_HALF_WIDTH, BASE_TOP, BASE_BOTTOM);
        }

        /// <summary>
        ///     割合で表した位置を、要素内の座標に変換する。
        /// </summary>
        /// <param name="center"> 要素の中心。 </param>
        /// <param name="size"> 要素の短い辺の長さ。 </param>
        /// <param name="x"> 横の位置の割合。 </param>
        /// <param name="y"> 縦の位置の割合。 </param>
        /// <returns> 要素内の座標。 </returns>
        private static Vector2 ToPoint(Vector2 center, float size, float x, float y)
        {
            return new Vector2(center.x + size * x, center.y + size * y);
        }

        /// <summary>
        ///     杯の横に、丸い取っ手を1つ描く。
        /// </summary>
        /// <param name="painter"> 描画先。 </param>
        /// <param name="center"> 要素の中心。 </param>
        /// <param name="size"> 要素の短い辺の長さ。 </param>
        /// <param name="x"> 取っ手の中心の横の位置の割合。 </param>
        private static void StrokeHandle(Painter2D painter, Vector2 center, float size, float x)
        {
            painter.BeginPath();
            painter.Arc(ToPoint(center, size, x, HANDLE_CENTER_Y), size * HANDLE_RADIUS, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Stroke();
        }

        /// <summary>
        ///     左右対称の四角形を塗る。
        /// </summary>
        /// <param name="painter"> 描画先。 </param>
        /// <param name="center"> 要素の中心。 </param>
        /// <param name="size"> 要素の短い辺の長さ。 </param>
        /// <param name="halfWidth"> 幅の半分の割合。 </param>
        /// <param name="top"> 上端の位置の割合。 </param>
        /// <param name="bottom"> 下端の位置の割合。 </param>
        private static void FillBox(Painter2D painter, Vector2 center, float size, float halfWidth, float top, float bottom)
        {
            painter.BeginPath();
            painter.MoveTo(ToPoint(center, size, -halfWidth, top));
            painter.LineTo(ToPoint(center, size, halfWidth, top));
            painter.LineTo(ToPoint(center, size, halfWidth, bottom));
            painter.LineTo(ToPoint(center, size, -halfWidth, bottom));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
