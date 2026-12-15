using KillChord.Runtime.Adaptor.InGame.Music;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace KillChord.Runtime.View.InGame.Music
{
    /// <summary>
    ///     音楽の拍に合わせて振り子が往復する、メトロノーム型のリズムUIのViewです。チュートリアルでリズムゲージの代わりに出します。
    ///     <para>
    ///         課題の拍子の1拍ごとに、端から反対の端まで半往復します。拍の頭（ジャスト）で必ずどちらかの端に来るので、
    ///         ジャストの目印と、成功範囲の枠は両端だけに置きます。ジャスト範囲は描きません。位置は曲の先頭から数えた絶対位相で、Presenterが求めます。
    ///         振り子は等速で動き、端では跳ね返る演出を出します。行き先の端の目印を強調し、離れていく端を薄くします。
    ///         スプライトを使わず、細長い四角を並べて作ります。
    ///     </para>
    /// </summary>
    [AddComponentMenu("KillChord/View/Music/RhythmMetronomeView")]
    public sealed class RhythmMetronomeView : MonoBehaviour
    {
        /// <summary> 毎フレームの更新時に通知します。 </summary>
        public event Action OnUpdate;

        /// <summary>
        ///     メトロノームの大きさ・位置・色を設定して部品を作ります。生成した直後に1度だけ呼びます。
        /// </summary>
        /// <param name="radius"> 振り子の長さの基準（キャンバスの単位）です。 </param>
        /// <param name="anchoredPosition"> 画面の下の中央から見た、メトロノームの中心の位置です。 </param>
        /// <param name="beatColorResolver"> 拍子から色を引く処理です。リズムゲージと同じ色にします。 </param>
        public void Initialize(float radius, Vector2 anchoredPosition, Func<int, Color> beatColorResolver)
        {
            _armLength = Mathf.Max(MIN_ARM_LENGTH, radius * ARM_LENGTH_SCALE);
            _beatColorResolver = beatColorResolver;

            // 振り子の支点を下の中央に置き、弧が中心の位置を囲むようにする。
            RectTransform rectTransform = (RectTransform)transform;
            rectTransform.anchorMin = new Vector2(0.5f, 0f);
            rectTransform.anchorMax = new Vector2(0.5f, 0f);
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.anchoredPosition = anchoredPosition - new Vector2(0f, _armLength * PIVOT_DROP_RATIO);
            rectTransform.sizeDelta = new Vector2(
                _armLength * Mathf.Sin(MAX_SWING_DEGREES * Mathf.Deg2Rad) * 2f,
                _armLength);

            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            _canvasGroup.alpha = 0f;

            BuildParts();
            _renderedMarkCount = -1;
        }

        /// <summary>
        ///     1フレーム分の表示内容を反映します。
        /// </summary>
        /// <param name="dto"> リズムUIの表示内容です。振り子の位置は0が左端、1が右端です。 </param>
        public void Render(in RhythmClockDto dto)
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = dto.IsVisible ? 1f : 0f;
            if (!dto.IsVisible)
            {
                _hasRenderedDirection = false;
                return;
            }

            if (dto.MarkCount != _renderedMarkCount
                || !Mathf.Approximately(dto.WindowStartOffset, _renderedWindowStart)
                || !Mathf.Approximately(dto.WindowEndOffset, _renderedWindowEnd))
            {
                LayoutMarks(dto.MarkCount, dto.WindowStartOffset, dto.WindowEndOffset);
            }

            // 振り子の向きが変わったら（拍の頭で端に着いたら）、跳ね返った演出を始める。
            if (_hasRenderedDirection && dto.IsSwingReturning != _renderedReturning)
            {
                _bounceRemaining = BOUNCE_SECONDS;
            }

            _hasRenderedDirection = true;
            _renderedReturning = dto.IsSwingReturning;
            ApplyMarkEmphasis(dto.IsSwingReturning);

            Color beatColor = ResolveBeatColor(dto.MarkCount);
            Color windowColor = beatColor;
            windowColor.a = dto.IsInWindow ? 1f : WINDOW_IDLE_ALPHA;
            for (int i = 0; i < _windowImages.Length; i++)
            {
                Color pieceColor = windowColor;
                pieceColor.a *= _windowEmphasis[i];
                _windowImages[i].color = pieceColor;
            }

            // 振り子の棒は等速で動かし、端の跳ね返りは太さと明るさだけで見せる。
            _bounceRemaining = Mathf.Max(0f, _bounceRemaining - Time.unscaledDeltaTime);
            float bounce = _bounceRemaining / BOUNCE_SECONDS;
            _armImage.color = dto.IsInWindow ? beatColor : Color.Lerp(ARM_COLOR, BOUNCE_COLOR, bounce);
            _armRect.sizeDelta = new Vector2(ARM_WIDTH * (1f + bounce * BOUNCE_WIDTH_SCALE), _armLength);
            _armRect.localEulerAngles = new Vector3(0f, 0f, -ProgressToSwingDegrees(dto.SwingProgress));
        }

        private const float MIN_ARM_LENGTH = 60f;
        private const float ARM_LENGTH_SCALE = 1.6f;
        private const float PIVOT_DROP_RATIO = 0.5f;
        private const float MAX_SWING_DEGREES = 60f;
        private const int ARC_SEGMENT_COUNT = 48;
        private const float ARC_THICKNESS = 4f;
        private const int END_COUNT = 2;
        private const int LEFT_END = 0;
        private const int RIGHT_END = 1;
        private const int WINDOW_SEGMENTS_PER_END = 6;
        private const float WINDOW_THICKNESS = 18f;
        private const float MARK_WIDTH = 6f;
        private const float MARK_LENGTH = 30f;
        private const float ARM_WIDTH = 6f;
        private const float PIVOT_DOT_SIZE = 16f;
        private const float WINDOW_IDLE_ALPHA = 0.55f;
        private const float FADED_ALPHA = 0.15f;
        private const float BOUNCE_SECONDS = 0.12f;
        private const float BOUNCE_WIDTH_SCALE = 1.5f;
        private static readonly Color ARC_COLOR = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color MARK_COLOR = Color.white;
        private static readonly Color ARM_COLOR = Color.white;
        private static readonly Color BOUNCE_COLOR = new Color(1f, 0.95f, 0.6f);

        private CanvasGroup _canvasGroup;
        private float _armLength;
        private Func<int, Color> _beatColorResolver;
        private Image[] _markImages = Array.Empty<Image>();
        private Image[] _windowImages = Array.Empty<Image>();
        private RectTransform[] _windowRects = Array.Empty<RectTransform>();
        private float[] _windowEmphasis = Array.Empty<float>();
        private Image _armImage;
        private RectTransform _armRect;
        private int _renderedMarkCount;
        private float _renderedWindowStart;
        private float _renderedWindowEnd;
        private bool _hasRenderedDirection;
        private bool _renderedReturning;
        private float _bounceRemaining;

        /// <summary> 毎フレーム、表示の更新を通知します。 </summary>
        private void Update()
        {
            OnUpdate?.Invoke();
        }

        /// <summary>
        ///     弧・目印・成功範囲の枠・振り子の棒・支点を作ります。
        /// </summary>
        private void BuildParts()
        {
            // 弧は、細長い四角を接線の向きに並べて作る。
            float arcDegrees = MAX_SWING_DEGREES * 2f;
            float segmentLength = 2f * Mathf.PI * _armLength * (arcDegrees / 360f) / ARC_SEGMENT_COUNT + 1f;
            for (int i = 0; i < ARC_SEGMENT_COUNT; i++)
            {
                RectTransform segment = CreatePart($"Arc_{i}", out Image image);
                image.color = ARC_COLOR;
                float degrees = -MAX_SWING_DEGREES + arcDegrees * (i + 0.5f) / ARC_SEGMENT_COUNT;
                PlaceOnArc(segment, degrees, _armLength, new Vector2(segmentLength, ARC_THICKNESS));
            }

            // 成功範囲の枠は、両端に短い弧を作っておく。
            int windowCount = END_COUNT * WINDOW_SEGMENTS_PER_END;
            _windowImages = new Image[windowCount];
            _windowRects = new RectTransform[windowCount];
            _windowEmphasis = new float[windowCount];
            for (int i = 0; i < windowCount; i++)
            {
                _windowRects[i] = CreatePart($"Window_{i}", out _windowImages[i]);
                _windowRects[i].gameObject.SetActive(false);
            }

            _markImages = new Image[END_COUNT];
            for (int i = 0; i < END_COUNT; i++)
            {
                RectTransform mark = CreatePart($"Mark_{i}", out _markImages[i]);
                _markImages[i].color = MARK_COLOR;
                PlaceOnArc(mark, EndToSwingDegrees(i), _armLength, new Vector2(MARK_WIDTH, MARK_LENGTH));
                mark.gameObject.SetActive(false);
            }

            // 振り子の棒は根元を支点に置き、上へ伸ばす。
            _armRect = CreatePart("Arm", out _armImage);
            _armRect.pivot = new Vector2(0.5f, 0f);
            _armRect.anchoredPosition = Vector2.zero;
            _armRect.sizeDelta = new Vector2(ARM_WIDTH, _armLength);
            _armImage.color = ARM_COLOR;

            RectTransform pivotDot = CreatePart("PivotDot", out Image pivotImage);
            pivotDot.sizeDelta = Vector2.one * PIVOT_DOT_SIZE;
            pivotImage.color = ARM_COLOR;
        }

        /// <summary>
        ///     両端の目印と成功範囲の枠を、拍子に合わせて出し直します。
        ///     <para>
        ///         1拍で弧の端から端まで動くので、小節単位の成功範囲は拍子の数を掛けると弧の上の長さになります。
        ///         拍の頭の前後どちらの範囲も、端で折り返して同じ端の内側に重なるので、長い方の幅を端から内側へ描きます。
        ///     </para>
        /// </summary>
        /// <param name="markCount"> 拍子（1小節の拍の数）です。0なら目印を出しません。 </param>
        /// <param name="windowStartOffset"> 拍の頭から成功範囲の始まりまでの差（小節単位）です。 </param>
        /// <param name="windowEndOffset"> 拍の頭から成功範囲の終わりまでの差（小節単位）です。 </param>
        private void LayoutMarks(int markCount, float windowStartOffset, float windowEndOffset)
        {
            _renderedMarkCount = markCount;
            _renderedWindowStart = windowStartOffset;
            _renderedWindowEnd = windowEndOffset;
            bool hasMarks = markCount > 0;

            for (int i = 0; i < _markImages.Length; i++)
            {
                _markImages[i].gameObject.SetActive(hasMarks);
            }

            float windowSwing = Mathf.Clamp01(
                Mathf.Max(Mathf.Abs(windowStartOffset), Mathf.Abs(windowEndOffset)) * markCount);
            float windowDegrees = MAX_SWING_DEGREES * 2f * windowSwing;
            bool hasWindow = hasMarks && windowDegrees > 0f;
            float pieceDegrees = windowDegrees / WINDOW_SEGMENTS_PER_END;
            float pieceArc = 2f * Mathf.PI * _armLength * (pieceDegrees / 360f) + 1f;
            for (int end = 0; end < END_COUNT; end++)
            {
                // 端から内側へ向かう向き。左端なら右回り（正）、右端なら左回り（負）。
                float inward = end == LEFT_END ? 1f : -1f;
                for (int piece = 0; piece < WINDOW_SEGMENTS_PER_END; piece++)
                {
                    RectTransform windowRect = _windowRects[end * WINDOW_SEGMENTS_PER_END + piece];
                    windowRect.gameObject.SetActive(hasWindow);
                    if (!hasWindow)
                    {
                        continue;
                    }

                    float degrees = EndToSwingDegrees(end) + inward * pieceDegrees * (piece + 0.5f);
                    PlaceOnArc(windowRect, degrees, _armLength, new Vector2(pieceArc, WINDOW_THICKNESS));
                }
            }
        }

        /// <summary>
        ///     振り子の行き先の端の目印と枠を強調し、離れていく端を薄くします。
        /// </summary>
        /// <param name="isReturning"> 振り子が右端から左端へ動いている場合はtrue。 </param>
        private void ApplyMarkEmphasis(bool isReturning)
        {
            int targetEnd = isReturning ? LEFT_END : RIGHT_END;
            for (int i = 0; i < _markImages.Length; i++)
            {
                Color color = MARK_COLOR;
                color.a = i == targetEnd ? 1f : FADED_ALPHA;
                _markImages[i].color = color;
            }

            for (int i = 0; i < _windowEmphasis.Length; i++)
            {
                _windowEmphasis[i] = i / WINDOW_SEGMENTS_PER_END == targetEnd ? 1f : FADED_ALPHA;
            }
        }

        /// <summary>
        ///     部品を1つ作り、振り子の支点を基準にします。
        /// </summary>
        /// <param name="objectName"> オブジェクトの名前です。 </param>
        /// <param name="image"> 作った部品の画像です。 </param>
        /// <returns> 作った部品の位置です。 </returns>
        private RectTransform CreatePart(string objectName, out Image image)
        {
            GameObject partObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            partObject.layer = gameObject.layer;
            partObject.transform.SetParent(transform, false);
            RectTransform partRect = partObject.GetComponent<RectTransform>();
            partRect.anchorMin = new Vector2(0.5f, 0f);
            partRect.anchorMax = new Vector2(0.5f, 0f);
            partRect.pivot = new Vector2(0.5f, 0.5f);
            image = partObject.GetComponent<Image>();
            image.raycastTarget = false;
            return partRect;
        }

        /// <summary>
        ///     拍子の色を引きます。目印を出していない場合や色がない場合は白です。
        /// </summary>
        /// <param name="markCount"> 目印の数（拍子）です。 </param>
        /// <returns> 拍子の色です。 </returns>
        private Color ResolveBeatColor(int markCount)
        {
            return markCount > 0 && _beatColorResolver != null ? _beatColorResolver.Invoke(markCount) : Color.white;
        }

        /// <summary>
        ///     振り子の位置から角度を求めます。
        /// </summary>
        /// <param name="swingProgress"> 0が左端、1が右端の位置です。 </param>
        /// <returns> 真上から右回りの角度（度）です。左端が負です。 </returns>
        private static float ProgressToSwingDegrees(float swingProgress)
        {
            return Mathf.Lerp(-MAX_SWING_DEGREES, MAX_SWING_DEGREES, Mathf.Clamp01(swingProgress));
        }

        /// <summary>
        ///     端の角度を求めます。
        /// </summary>
        /// <param name="end"> 左端なら0、右端なら1です。 </param>
        /// <returns> 真上から右回りの角度（度）です。 </returns>
        private static float EndToSwingDegrees(int end)
        {
            return end == LEFT_END ? -MAX_SWING_DEGREES : MAX_SWING_DEGREES;
        }

        /// <summary>
        ///     部品を弧の上の、指定した角度の位置へ、横幅が接線の向きになるよう置きます。
        /// </summary>
        /// <param name="part"> 置く部品です。 </param>
        /// <param name="degrees"> 真上から右回りの角度（度）です。 </param>
        /// <param name="radius"> 支点からの距離です。 </param>
        /// <param name="size"> 部品の大きさです。xが接線の向き、yが支点から外への向きです。 </param>
        private static void PlaceOnArc(RectTransform part, float degrees, float radius, Vector2 size)
        {
            float radians = degrees * Mathf.Deg2Rad;
            part.anchoredPosition = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * radius;
            part.localEulerAngles = new Vector3(0f, 0f, -degrees);
            part.sizeDelta = size;
        }
    }
}
