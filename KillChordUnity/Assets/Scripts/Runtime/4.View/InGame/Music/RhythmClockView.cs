using KillChord.Runtime.Adaptor.InGame.Music;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace KillChord.Runtime.View.InGame.Music
{
    /// <summary>
    ///     音楽の小節に合わせて針が回る、時計型のリズムUIのViewです。チュートリアルでリズムゲージの代わりに出します。
    ///     <para>
    ///         針は真上が小節の頭で、時計回りに1回転すると1小節です。
    ///         課題の拍子の数だけ目印を等間隔に置き、目印のジャスト範囲を太い枠で示します。
    ///         スプライトを使わず、細長い四角を並べて作ります。
    ///     </para>
    /// </summary>
    [AddComponentMenu("KillChord/View/Music/RhythmClockView")]
    public sealed class RhythmClockView : MonoBehaviour
    {
        /// <summary> 毎フレームの更新時に通知します。 </summary>
        public event Action OnUpdate;

        /// <summary>
        ///     時計の大きさ・位置・色を設定して部品を作ります。生成した直後に1度だけ呼びます。
        /// </summary>
        /// <param name="radius"> 円の半径（キャンバスの単位）です。 </param>
        /// <param name="anchoredPosition"> 画面の下の中央から見た時計の中心の位置です。 </param>
        /// <param name="beatColorResolver"> 拍子から色を引く処理です。リズムゲージと同じ色にします。 </param>
        public void Initialize(float radius, Vector2 anchoredPosition, Func<int, Color> beatColorResolver)
        {
            _radius = Mathf.Max(MIN_RADIUS, radius);
            _beatColorResolver = beatColorResolver;

            RectTransform rectTransform = (RectTransform)transform;
            rectTransform.anchorMin = new Vector2(0.5f, 0f);
            rectTransform.anchorMax = new Vector2(0.5f, 0f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = Vector2.one * (_radius * 2f);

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
        /// <param name="dto"> 時計型のUIの表示内容です。 </param>
        public void Render(in RhythmClockDto dto)
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = dto.IsVisible ? 1f : 0f;
            if (!dto.IsVisible)
            {
                return;
            }

            if (dto.MarkCount != _renderedMarkCount
                || !Mathf.Approximately(dto.WindowStartOffset, _renderedWindowStart)
                || !Mathf.Approximately(dto.WindowEndOffset, _renderedWindowEnd))
            {
                LayoutMarks(dto.MarkCount, dto.WindowStartOffset, dto.WindowEndOffset);
            }

            Color beatColor = ResolveBeatColor(dto.MarkCount);
            Color windowColor = beatColor;
            windowColor.a = dto.IsInWindow ? 1f : WINDOW_IDLE_ALPHA;
            for (int i = 0; i < _windowImages.Length; i++)
            {
                _windowImages[i].color = windowColor;
            }

            _needleImage.color = dto.IsInWindow ? beatColor : NEEDLE_COLOR;
            _needleRect.localEulerAngles = new Vector3(0f, 0f, -dto.BarPhase * FULL_TURN_DEGREES);
        }

        private const float MIN_RADIUS = 40f;
        private const float FULL_TURN_DEGREES = 360f;
        private const int CIRCLE_SEGMENT_COUNT = 72;
        private const float CIRCLE_THICKNESS = 4f;
        private const int MAX_MARK_COUNT = 8;
        private const int WINDOW_SEGMENTS_PER_MARK = 6;
        private const float WINDOW_THICKNESS = 18f;
        private const float MARK_WIDTH = 6f;
        private const float MARK_LENGTH = 30f;
        private const float NEEDLE_WIDTH = 6f;
        private const float NEEDLE_LENGTH_RATIO = 0.92f;
        private const float CENTER_DOT_SIZE = 16f;
        private const float WINDOW_IDLE_ALPHA = 0.55f;
        private static readonly Color CIRCLE_COLOR = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color MARK_COLOR = Color.white;
        private static readonly Color NEEDLE_COLOR = Color.white;

        private CanvasGroup _canvasGroup;
        private float _radius;
        private Func<int, Color> _beatColorResolver;
        private Image[] _markImages = Array.Empty<Image>();
        private Image[] _windowImages = Array.Empty<Image>();
        private RectTransform[] _windowRects = Array.Empty<RectTransform>();
        private Image _needleImage;
        private RectTransform _needleRect;
        private int _renderedMarkCount;
        private float _renderedWindowStart;
        private float _renderedWindowEnd;

        /// <summary> 毎フレーム、表示の更新を通知します。 </summary>
        private void Update()
        {
            OnUpdate?.Invoke();
        }

        /// <summary>
        ///     円・目印・ジャスト範囲の枠・針・中心の点を作ります。
        /// </summary>
        private void BuildParts()
        {
            // 円は、細長い四角を接線の向きに並べて作る。
            float circleSegmentLength = 2f * Mathf.PI * _radius / CIRCLE_SEGMENT_COUNT + 1f;
            for (int i = 0; i < CIRCLE_SEGMENT_COUNT; i++)
            {
                RectTransform segment = CreatePart($"Circle_{i}", out Image image);
                image.color = CIRCLE_COLOR;
                PlaceOnCircle(segment, (float)i / CIRCLE_SEGMENT_COUNT, _radius,
                    new Vector2(circleSegmentLength, CIRCLE_THICKNESS));
            }

            // ジャスト範囲の枠は、目印ごとに短い弧を作っておき、使う分だけ出す。
            int windowCount = MAX_MARK_COUNT * WINDOW_SEGMENTS_PER_MARK;
            _windowImages = new Image[windowCount];
            _windowRects = new RectTransform[windowCount];
            for (int i = 0; i < windowCount; i++)
            {
                _windowRects[i] = CreatePart($"Window_{i}", out _windowImages[i]);
                _windowRects[i].gameObject.SetActive(false);
            }

            _markImages = new Image[MAX_MARK_COUNT];
            for (int i = 0; i < MAX_MARK_COUNT; i++)
            {
                RectTransform mark = CreatePart($"Mark_{i}", out _markImages[i]);
                _markImages[i].color = MARK_COLOR;
                mark.gameObject.SetActive(false);
            }

            // 針は根元を中心に置き、真上へ伸ばす。
            _needleRect = CreatePart("Needle", out _needleImage);
            _needleRect.pivot = new Vector2(0.5f, 0f);
            _needleRect.anchoredPosition = Vector2.zero;
            _needleRect.sizeDelta = new Vector2(NEEDLE_WIDTH, _radius * NEEDLE_LENGTH_RATIO);
            _needleImage.color = NEEDLE_COLOR;

            RectTransform centerDot = CreatePart("CenterDot", out Image centerImage);
            centerDot.sizeDelta = Vector2.one * CENTER_DOT_SIZE;
            centerImage.color = NEEDLE_COLOR;
        }

        /// <summary>
        ///     目印とジャスト範囲の枠を、拍子の数だけ等間隔に置き直します。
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
                    PlaceOnCircle(markRect, (float)i / visibleMarkCount, _radius,
                        new Vector2(MARK_WIDTH, MARK_LENGTH));
                }
            }

            float windowLength = Mathf.Max(0f, windowEndOffset - windowStartOffset);
            float pieceLength = windowLength / WINDOW_SEGMENTS_PER_MARK;
            float pieceArc = 2f * Mathf.PI * _radius * pieceLength + 1f;
            for (int mark = 0; mark < MAX_MARK_COUNT; mark++)
            {
                bool isVisible = mark < visibleMarkCount && windowLength > 0f;
                for (int piece = 0; piece < WINDOW_SEGMENTS_PER_MARK; piece++)
                {
                    RectTransform windowRect = _windowRects[mark * WINDOW_SEGMENTS_PER_MARK + piece];
                    windowRect.gameObject.SetActive(isVisible);
                    if (!isVisible)
                    {
                        continue;
                    }

                    float phase = (float)mark / visibleMarkCount + windowStartOffset + pieceLength * (piece + 0.5f);
                    PlaceOnCircle(windowRect, phase, _radius, new Vector2(pieceArc, WINDOW_THICKNESS));
                }
            }
        }

        /// <summary>
        ///     部品を1つ作り、時計の中心を基準にします。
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
            partRect.anchorMin = new Vector2(0.5f, 0.5f);
            partRect.anchorMax = new Vector2(0.5f, 0.5f);
            partRect.pivot = new Vector2(0.5f, 0.5f);
            image = partObject.GetComponent<Image>();
            image.raycastTarget = false;
            return partRect;
        }

        /// <summary>
        ///     部品を円の上の、真上から時計回りに小節の位置だけ進んだ所へ、横幅が接線の向きになるよう置きます。
        /// </summary>
        /// <param name="part"> 置く部品です。 </param>
        /// <param name="phase"> 小節の中の位置です。0が真上です。 </param>
        /// <param name="radius"> 置く円の半径です。 </param>
        /// <param name="size"> 部品の大きさです。xが接線の向き、yが中心から外への向きです。 </param>
        private static void PlaceOnCircle(RectTransform part, float phase, float radius, Vector2 size)
        {
            float radians = phase * 2f * Mathf.PI;
            part.anchoredPosition = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * radius;
            part.localEulerAngles = new Vector3(0f, 0f, -phase * FULL_TURN_DEGREES);
            part.sizeDelta = size;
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
    }
}
