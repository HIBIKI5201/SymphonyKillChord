using KillChord.Runtime.Adaptor.InGame.Music;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace KillChord.Runtime.View.InGame.Music
{
    /// <summary>
    ///     音楽の小節に合わせて振り子が往復する、メトロノーム型のリズムUIのViewです。チュートリアルでリズムゲージの代わりに出します。
    ///     <para>
    ///         1往復が1小節で、小節の頭で左端、半小節で右端に来ます。振り子は等速で動き、端では跳ね返る演出を出します。
    ///         課題の拍子の目印を、小節の中の位置どおりに弧の上へ置き、往路では往路の目印、復路では復路の目印を強調します。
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
        /// <param name="dto"> リズムUIの表示内容です。小節の中の位置は小節の頭が0です。 </param>
        public void Render(in RhythmClockDto dto)
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = dto.IsVisible ? 1f : 0f;
            if (!dto.IsVisible)
            {
                _renderedHalf = -1;
                return;
            }

            if (dto.MarkCount != _renderedMarkCount
                || !Mathf.Approximately(dto.WindowStartOffset, _renderedWindowStart)
                || !Mathf.Approximately(dto.WindowEndOffset, _renderedWindowEnd))
            {
                LayoutMarks(dto.MarkCount, dto.WindowStartOffset, dto.WindowEndOffset);
            }

            // 往路（小節の前半）か復路（後半）かが変わったら、端で跳ね返った演出を始める。
            int half = dto.BarPhase < HALF_BAR ? OUTBOUND_HALF : RETURN_HALF;
            if (_renderedHalf >= 0 && half != _renderedHalf)
            {
                _bounceRemaining = BOUNCE_SECONDS;
            }

            _renderedHalf = half;
            ApplyMarkEmphasis(half == RETURN_HALF);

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
            _armRect.localEulerAngles = new Vector3(0f, 0f, -PhaseToSwingDegrees(dto.BarPhase));
        }

        private const float MIN_ARM_LENGTH = 60f;
        private const float ARM_LENGTH_SCALE = 1.6f;
        private const float PIVOT_DROP_RATIO = 0.5f;
        private const float MAX_SWING_DEGREES = 60f;
        private const float HALF_BAR = 0.5f;
        private const int OUTBOUND_HALF = 0;
        private const int RETURN_HALF = 1;
        private const int ARC_SEGMENT_COUNT = 48;
        private const float ARC_THICKNESS = 4f;
        private const int MAX_MARK_COUNT = 8;
        private const int WINDOW_SEGMENTS_PER_MARK = 6;
        private const float WINDOW_THICKNESS = 18f;
        private const float MARK_WIDTH = 6f;
        private const float MARK_LENGTH = 30f;
        private const float ARM_WIDTH = 6f;
        private const float PIVOT_DOT_SIZE = 16f;
        private const float WINDOW_IDLE_ALPHA = 0.55f;
        private const float FADED_ALPHA = 0.15f;
        private const float BOUNCE_SECONDS = 0.12f;
        private const float BOUNCE_WIDTH_SCALE = 1.5f;
        private const float EDGE_TOLERANCE = 0.001f;
        private static readonly Color ARC_COLOR = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color MARK_COLOR = Color.white;
        private static readonly Color ARM_COLOR = Color.white;
        private static readonly Color BOUNCE_COLOR = new Color(1f, 0.95f, 0.6f);

        private CanvasGroup _canvasGroup;
        private float _armLength;
        private Func<int, Color> _beatColorResolver;
        private Image[] _markImages = Array.Empty<Image>();
        private float[] _markPhases = Array.Empty<float>();
        private Image[] _windowImages = Array.Empty<Image>();
        private RectTransform[] _windowRects = Array.Empty<RectTransform>();
        private float[] _windowPhases = Array.Empty<float>();
        private float[] _windowEmphasis = Array.Empty<float>();
        private Image _armImage;
        private RectTransform _armRect;
        private int _renderedMarkCount;
        private float _renderedWindowStart;
        private float _renderedWindowEnd;
        private int _renderedHalf = -1;
        private float _bounceRemaining;

        /// <summary> 毎フレーム、表示の更新を通知します。 </summary>
        private void Update()
        {
            OnUpdate?.Invoke();
        }

        /// <summary>
        ///     弧・目印・ジャスト範囲の枠・振り子の棒・支点を作ります。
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

            // ジャスト範囲の枠は、目印ごとに短い弧を作っておき、使う分だけ出す。
            int windowCount = MAX_MARK_COUNT * WINDOW_SEGMENTS_PER_MARK;
            _windowImages = new Image[windowCount];
            _windowRects = new RectTransform[windowCount];
            _windowPhases = new float[windowCount];
            _windowEmphasis = new float[windowCount];
            for (int i = 0; i < windowCount; i++)
            {
                _windowRects[i] = CreatePart($"Window_{i}", out _windowImages[i]);
                _windowRects[i].gameObject.SetActive(false);
            }

            _markImages = new Image[MAX_MARK_COUNT];
            _markPhases = new float[MAX_MARK_COUNT];
            for (int i = 0; i < MAX_MARK_COUNT; i++)
            {
                RectTransform mark = CreatePart($"Mark_{i}", out _markImages[i]);
                _markImages[i].color = MARK_COLOR;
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
        ///     目印とジャスト範囲の枠を、拍子の数だけ小節を等分した位置に置き直します。
        /// </summary>
        /// <param name="markCount"> 目印の数です。0なら目印を出しません。 </param>
        /// <param name="windowStartOffset"> 目印からジャスト範囲の始まりまでの差（小節単位）です。 </param>
        /// <param name="windowEndOffset"> 目印からジャスト範囲の終わりまでの差（小節単位）です。 </param>
        private void LayoutMarks(int markCount, float windowStartOffset, float windowEndOffset)
        {
            _renderedMarkCount = markCount;
            _renderedWindowStart = windowStartOffset;
            _renderedWindowEnd = windowEndOffset;
            int visibleMarkCount = Mathf.Clamp(markCount, 0, MAX_MARK_COUNT);

            for (int i = 0; i < _markImages.Length; i++)
            {
                RectTransform markRect = _markImages[i].rectTransform;
                bool isVisible = i < visibleMarkCount;
                markRect.gameObject.SetActive(isVisible);
                if (isVisible)
                {
                    _markPhases[i] = (float)i / visibleMarkCount;
                    PlaceOnArc(markRect, PhaseToSwingDegrees(_markPhases[i]), _armLength,
                        new Vector2(MARK_WIDTH, MARK_LENGTH));
                }
            }

            float windowLength = Mathf.Max(0f, windowEndOffset - windowStartOffset);
            float pieceLength = windowLength / WINDOW_SEGMENTS_PER_MARK;
            // 小節の長さ1が、往復で弧の端から端までの2回分にあたる。
            float pieceArc = 2f * Mathf.PI * _armLength * (MAX_SWING_DEGREES * 2f * 2f / 360f) * pieceLength + 1f;
            for (int mark = 0; mark < MAX_MARK_COUNT; mark++)
            {
                bool isVisible = mark < visibleMarkCount && windowLength > 0f;
                for (int piece = 0; piece < WINDOW_SEGMENTS_PER_MARK; piece++)
                {
                    int index = mark * WINDOW_SEGMENTS_PER_MARK + piece;
                    RectTransform windowRect = _windowRects[index];
                    windowRect.gameObject.SetActive(isVisible);
                    if (!isVisible)
                    {
                        continue;
                    }

                    float phase = (float)mark / visibleMarkCount + windowStartOffset + pieceLength * (piece + 0.5f);
                    _windowPhases[index] = Mathf.Repeat(phase, 1f);
                    PlaceOnArc(windowRect, PhaseToSwingDegrees(_windowPhases[index]), _armLength,
                        new Vector2(pieceArc, WINDOW_THICKNESS));
                }
            }
        }

        /// <summary>
        ///     往路では往路側の目印、復路では復路側の目印を強調し、反対側を薄くします。両端の目印はどちらでも強調します。
        /// </summary>
        /// <param name="isReturn"> 振り子が復路にいる場合はtrue。 </param>
        private void ApplyMarkEmphasis(bool isReturn)
        {
            for (int i = 0; i < _markImages.Length; i++)
            {
                if (!_markImages[i].gameObject.activeSelf)
                {
                    continue;
                }

                Color color = MARK_COLOR;
                color.a = IsOnCurrentPath(_markPhases[i], isReturn) ? 1f : FADED_ALPHA;
                _markImages[i].color = color;
            }

            for (int i = 0; i < _windowRects.Length; i++)
            {
                _windowEmphasis[i] = IsOnCurrentPath(_windowPhases[i], isReturn) ? 1f : FADED_ALPHA;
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
        ///     小節の中の位置から、振り子の角度を求めます。小節の頭で左端、半小節で右端に来て、等速で往復します。
        /// </summary>
        /// <param name="barPhase"> 0以上1未満の小節の中の位置です。 </param>
        /// <returns> 真上から右回りの角度（度）です。左端が負です。 </returns>
        private static float PhaseToSwingDegrees(float barPhase)
        {
            float phase = Mathf.Repeat(barPhase, 1f);
            float progress = phase < HALF_BAR ? phase / HALF_BAR : (1f - phase) / HALF_BAR;
            return Mathf.Lerp(-MAX_SWING_DEGREES, MAX_SWING_DEGREES, progress);
        }

        /// <summary>
        ///     小節の中の位置が、今の向きの道筋の上にあるか判定します。両端（小節の頭と半小節）はどちらの向きにも含めます。
        /// </summary>
        /// <param name="barPhase"> 0以上1未満の小節の中の位置です。 </param>
        /// <param name="isReturn"> 振り子が復路にいる場合はtrue。 </param>
        /// <returns> 今の向きの道筋の上にある場合はtrue。 </returns>
        private static bool IsOnCurrentPath(float barPhase, bool isReturn)
        {
            bool isEdge = barPhase < EDGE_TOLERANCE
                || barPhase > 1f - EDGE_TOLERANCE
                || Mathf.Abs(barPhase - HALF_BAR) < EDGE_TOLERANCE;
            if (isEdge)
            {
                return true;
            }

            return isReturn ? barPhase > HALF_BAR : barPhase < HALF_BAR;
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
