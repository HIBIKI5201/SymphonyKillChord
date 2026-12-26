using KillChord.Runtime.Adaptor.InGame.Skill;
using KillChord.Runtime.Adaptor.Persistent.Localization;
using KillChord.Runtime.View.Persistent.Localization;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KillChord.Runtime.Adaptor.InGame.Skill.SkillUI;

namespace KillChord.Runtime.View.InGame.Skill.SkillUI
{
    /// <summary>
    ///     スキル一覧UIの行に、Justで入力した拍と、Justボーナスによる効果の割合を出すViewです。
    ///     試遊の案（スキル入力のJustボーナス）用の行Prefabに付け、<see cref="SkillListRowView"/> から呼ばれます。
    /// </summary>
    [AddComponentMenu("KillChord/View/Skill/SkillListJustBonusView")]
    public sealed class SkillListJustBonusView : MonoBehaviour
    {
        /// <summary>
        ///     拍ごとのJustの印と、効果の割合の表示を作ります。
        /// </summary>
        /// <param name="stepViews"> 行に並べた拍のViewです。 </param>
        public void Setup(SkillListStepView[] stepViews)
        {
            DestroyMarks();
            int stepCount = stepViews != null ? stepViews.Length : 0;
            _justMarks = new Image[stepCount];
            for (int i = 0; i < stepCount; i++)
            {
                _justMarks[i] = CreateJustMark(stepViews[i].transform as RectTransform);
            }

            EnsureRateLabel();
            ShowPlaceholder();
            // 言語の読み込み完了と切り替えに合わせて、入力前の文字を差し替える。
            _placeholderLocalizedText?.Dispose();
            _placeholderLocalizedText = new LocalizedElementText(
                UI_COMMON_TABLE, "ui.skill_list.just_bonus_hint", ApplyPlaceholderText, PLACEHOLDER_TEXT);
        }

        /// <summary>
        ///     入力の進み具合に合わせて、Justの印と効果の割合を更新します。
        /// </summary>
        /// <param name="dto"> 入力の進み具合です。 </param>
        public void UpdateJustBonus(in SkillInputProgressUpdateDTO dto)
        {
            if (!dto.HasJustBonus)
            {
                return;
            }

            // 発動したときは、発動したコマンド全体のJustを出したままにする。
            int shownCount = dto.SkillTriggeredFlg ? _justMarks.Length : dto.PatternMatchCount;
            for (int i = 0; i < _justMarks.Length; i++)
            {
                if (_justMarks[i] != null)
                {
                    _justMarks[i].enabled = i < shownCount && dto.IsJustStep(i);
                }
            }

            ShowRate(dto.JustBonusEffectRate, dto.SkillTriggeredFlg);
        }

        [SerializeField, Tooltip("効果の割合の文字に使うフォント。未設定の場合はTextMeshProの既定のフォント。")]
        private TMP_FontAsset _font;
        [SerializeField, Tooltip("Justの印の色。")]
        private Color _justMarkColor = new Color(1f, 0.82f, 0.29f, 1f);
        [SerializeField, Min(1f), Tooltip("Justの印の大きさ（キャンバスの単位）。")]
        private float _justMarkSize = 16f;
        [SerializeField, Tooltip("Justの印を、拍の上端からどれだけ上に出すか（キャンバスの単位）。")]
        private float _justMarkOffsetY = 6f;
        [SerializeField, Min(1f), Tooltip("効果の割合の文字の大きさ。")]
        private float _rateFontSize = 26f;
        [SerializeField, Tooltip("効果の割合の文字を、行の右上の角からどれだけずらすか（キャンバスの単位）。一覧は横に並ぶため、行の上に出す。")]
        private Vector2 _rateOffset = new Vector2(0f, 22f);
        [SerializeField, Tooltip("効果の割合が100%のときの文字の色。")]
        private Color _rateMinColor = Color.white;
        [SerializeField, Tooltip("効果の割合が200%以上のときの文字の色。")]
        private Color _rateMaxColor = new Color(1f, 0.82f, 0.29f, 1f);
        [SerializeField, Min(1f), Tooltip("スキルを発動したときに、効果の割合の文字を大きくする倍率。")]
        private float _triggeredPunchScale = 1.4f;

        /// <summary> 文字の大きさを弾ませる時間（秒）です。 </summary>
        private const float PUNCH_DURATION = 0.25f;
        /// <summary> 文字の色が変わり始める効果の割合です。 </summary>
        private const float COLOR_MIN_RATE = 1f;
        /// <summary> 文字の色が変わり終わる効果の割合です。 </summary>
        private const float COLOR_MAX_RATE = 2f;
        /// <summary> 効果の割合の文字の枠の大きさです。 </summary>
        private static readonly Vector2 RATE_LABEL_SIZE = new Vector2(240f, 40f);
        /// <summary> まだ入力していないときに出す文字です。 </summary>
        private const string PLACEHOLDER_TEXT = "Justで威力UP";
        /// <summary> 効果の割合の書式を取得できないときに使う日本語の書式です。 </summary>
        private const string POWER_RATE_FORMAT_FALLBACK = "威力 {0}%";
        private const string UI_COMMON_TABLE = "UICommon";

        private readonly UiCommonTextProvider _textProvider = new();

        private Image[] _justMarks = System.Array.Empty<Image>();
        private TextMeshProUGUI _rateLabel;
        private MotionHandle _punchHandle;
        private LocalizedElementText _placeholderLocalizedText;
        private string _placeholderText = PLACEHOLDER_TEXT;
        private bool _isPlaceholderShown;

        /// <summary>
        ///     破棄時に再生中の演出を止め、文字の購読を解除します。
        /// </summary>
        private void OnDestroy()
        {
            _punchHandle.TryCancel();
            _placeholderLocalizedText?.Dispose();
            _placeholderLocalizedText = null;
        }

        /// <summary>
        ///     拍の上に、Justの印を1つ作ります。印は菱形で、最初は隠します。
        /// </summary>
        /// <param name="stepRect"> 印を付ける拍です。 </param>
        /// <returns> 作った印です。拍がない場合はnull。 </returns>
        private Image CreateJustMark(RectTransform stepRect)
        {
            if (stepRect == null)
            {
                return null;
            }

            GameObject markObject = new GameObject("JustMark", typeof(RectTransform), typeof(Image));
            markObject.layer = gameObject.layer;
            RectTransform markRect = markObject.GetComponent<RectTransform>();
            markRect.SetParent(stepRect, false);
            markRect.anchorMin = new Vector2(0.5f, 1f);
            markRect.anchorMax = new Vector2(0.5f, 1f);
            markRect.pivot = new Vector2(0.5f, 0.5f);
            markRect.anchoredPosition = new Vector2(0f, _justMarkOffsetY);
            markRect.sizeDelta = new Vector2(_justMarkSize, _justMarkSize);
            markRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Image image = markObject.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = _justMarkColor;
            image.enabled = false;
            return image;
        }

        /// <summary>
        ///     行の右上に、効果の割合の文字を作ります。作成済みなら何もしません。
        /// </summary>
        private void EnsureRateLabel()
        {
            if (_rateLabel != null)
            {
                return;
            }

            GameObject labelObject = new GameObject("JustBonusRate", typeof(RectTransform));
            labelObject.layer = gameObject.layer;
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.SetParent(transform, false);
            labelRect.anchorMin = Vector2.one;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(1f, 0f);
            labelRect.anchoredPosition = _rateOffset;
            labelRect.sizeDelta = RATE_LABEL_SIZE;

            _rateLabel = labelObject.AddComponent<TextMeshProUGUI>();
            if (_font != null)
            {
                _rateLabel.font = _font;
            }

            _rateLabel.fontSize = _rateFontSize;
            _rateLabel.alignment = TextAlignmentOptions.BottomRight;
            _rateLabel.overflowMode = TextOverflowModes.Overflow;
            _rateLabel.raycastTarget = false;
        }

        /// <summary>
        ///     まだ入力していないときの文字を出します。
        /// </summary>
        private void ShowPlaceholder()
        {
            if (_rateLabel == null)
            {
                return;
            }

            _isPlaceholderShown = true;
            _rateLabel.text = _placeholderText;
            _rateLabel.color = _rateMinColor;
        }

        /// <summary>
        ///     入力前の文字を選択中の言語の文に替えます。効果の割合を出している間は、文だけを覚えておきます。
        /// </summary>
        /// <param name="text"> 選択中の言語の文です。 </param>
        private void ApplyPlaceholderText(string text)
        {
            _placeholderText = text;
            if (_isPlaceholderShown && _rateLabel != null)
            {
                _rateLabel.text = text;
            }
        }

        /// <summary>
        ///     効果の割合を出します。発動したときは文字を弾ませます。
        /// </summary>
        /// <param name="effectRate"> 効果の割合（1で100%）です。 </param>
        /// <param name="isTriggered"> スキルを発動したときはtrue。 </param>
        private void ShowRate(float effectRate, bool isTriggered)
        {
            if (_rateLabel == null)
            {
                return;
            }

            _isPlaceholderShown = false;
            _rateLabel.text = UiText.Format(
                _textProvider,
                "ui.skill_list.power_rate_format",
                POWER_RATE_FORMAT_FALLBACK,
                Mathf.RoundToInt(effectRate * 100f));
            // 100%〜200%の間で色を変え、200%に近いほど金色にする。
            _rateLabel.color = Color.Lerp(_rateMinColor, _rateMaxColor, Mathf.InverseLerp(COLOR_MIN_RATE, COLOR_MAX_RATE, effectRate));

            if (!isTriggered)
            {
                return;
            }

            _punchHandle.TryComplete();
            RectTransform labelRect = _rateLabel.rectTransform;
            labelRect.localScale = Vector3.one;
            _punchHandle = LMotion.Punch.Create(Vector3.one, Vector3.one * (_triggeredPunchScale - 1f), PUNCH_DURATION)
                .WithFrequency(1)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(labelRect);
        }

        /// <summary>
        ///     作ったJustの印を破棄します。
        /// </summary>
        private void DestroyMarks()
        {
            for (int i = 0; i < _justMarks.Length; i++)
            {
                if (_justMarks[i] != null)
                {
                    Destroy(_justMarks[i].gameObject);
                }
            }

            _justMarks = System.Array.Empty<Image>();
        }
    }
}
