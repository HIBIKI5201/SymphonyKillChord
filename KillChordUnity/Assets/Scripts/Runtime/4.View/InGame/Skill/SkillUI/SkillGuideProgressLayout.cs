using UnityEngine;

namespace KillChord.Runtime.View.InGame.Skill.SkillUI
{
    /// <summary>
    ///     スキル入力進行UIの置き場所を変える処理をまとめたクラスです。
    /// </summary>
    public static class SkillGuideProgressLayout
    {
        /// <summary>
        ///     リズムゲージの下にあるスキル入力進行UIを、リズムゲージを挟んだ反対側（上）へ移す。
        ///     既に上にある場合は動かさない。横の位置は変えないため、アイコンのジャスト位置への追従は保たれる。
        /// </summary>
        /// <param name="viewRoot"> スキル入力進行UIの親です。 </param>
        /// <param name="rhythmGauge"> リズムゲージのTransformです。 </param>
        /// <param name="extraGap"> ゲージとの間に足す余白（ワールド座標）です。 </param>
        public static void MoveAboveGauge(Transform viewRoot, Transform rhythmGauge, float extraGap)
        {
            if (viewRoot == null || rhythmGauge == null)
            {
                return;
            }

            // ゲージの中心からの縦の差を反転し、ゲージを挟んだ反対側に置く。
            float offsetY = viewRoot.position.y - rhythmGauge.position.y;
            if (offsetY >= 0f)
            {
                return;
            }

            Vector3 position = viewRoot.position;
            position.y = rhythmGauge.position.y - offsetY + extraGap;
            viewRoot.position = position;
        }

        /// <summary>
        ///     対象の下端が、基準の上端から余白だけ上に来るように縦の位置を動かす。
        ///     横の位置は変えない。
        /// </summary>
        /// <param name="target"> 動かす対象。 </param>
        /// <param name="reference"> 基準にするリズムゲージ。 </param>
        /// <param name="gap"> 基準の上端と対象の下端の間の余白（キャンバスの単位）。 </param>
        public static void PlaceAbove(RectTransform target, RectTransform reference, float gap)
        {
            if (target == null || reference == null)
            {
                return;
            }

            target.GetWorldCorners(CORNERS);
            float targetBottom = Mathf.Min(CORNERS[0].y, CORNERS[3].y);
            reference.GetWorldCorners(CORNERS);
            float referenceTop = Mathf.Max(CORNERS[1].y, CORNERS[2].y);

            // 余白はキャンバスの単位で受け取り、画面の大きさに合わせて広げる。
            float delta = referenceTop + gap * target.lossyScale.y - targetBottom;
            target.position += Vector3.up * delta;
        }

        /// <summary> 四隅の座標を受け取る作業用の配列。 </summary>
        private static readonly Vector3[] CORNERS = new Vector3[4];
    }
}
