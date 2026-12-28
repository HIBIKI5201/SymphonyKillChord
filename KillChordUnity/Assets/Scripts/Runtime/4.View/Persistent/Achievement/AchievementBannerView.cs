using KillChord.Runtime.Adaptor.Persistent.Achievement;
using LitMotion;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.Persistent.Achievement
{
    /// <summary>
    ///     実績の解除バナーを、画面の右上に一定時間表示するビュー。
    ///     <para> 操作は受け取らない。ポーズ中でも進むよう、非スケール時間で動かす。 </para>
    /// </summary>
    [AddComponentMenu("KillChord/View/Achievement/AchievementBannerView")]
    public sealed class AchievementBannerView : MonoBehaviour, IAchievementBannerViewModel
    {
        /// <summary>
        ///     バナーの要素を取得し、最初の表示まで隠す。
        /// </summary>
        /// <returns> 必要な要素がそろっている場合はtrue。 </returns>
        public bool Initialize()
        {
            VisualElement root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            _banner = root?.Q<VisualElement>(BANNER_NAME);
            _headingLabel = root?.Q<Label>(HEADING_LABEL_NAME);
            _nameLabel = root?.Q<Label>(NAME_LABEL_NAME);
            if (_banner == null || _headingLabel == null || _nameLabel == null)
            {
                Debug.LogError($"[{nameof(AchievementBannerView)}] 解除バナーの要素が見つかりません。", this);
                return false;
            }

            root.pickingMode = PickingMode.Ignore;
            _banner.style.display = DisplayStyle.None;
            return true;
        }

        /// <summary>
        ///     バナーを1件表示し、消えるまで待つ。
        /// </summary>
        /// <param name="banner"> 表示内容。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        public async ValueTask ShowAsync(AchievementBannerDto banner, CancellationToken cancellationToken)
        {
            using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken, destroyCancellationToken);

            _headingLabel.text = banner.Heading;
            _nameLabel.text = banner.DisplayName;
            ApplyVisibility(0f);
            _banner.style.display = DisplayStyle.Flex;
            try
            {
                // 右から入り、一定時間止まってから右へ戻る。
                await AnimateAsync(0f, 1f, Ease.OutCubic, 0f, cancellation.Token);
                await AnimateAsync(1f, 0f, Ease.InCubic, _holdSeconds, cancellation.Token);
            }
            finally
            {
                _banner.style.display = DisplayStyle.None;
            }
        }

        private const string BANNER_NAME = "AchievementBanner";
        private const string HEADING_LABEL_NAME = "AchievementBannerHeading";
        private const string NAME_LABEL_NAME = "AchievementBannerName";

        [SerializeField, Tooltip("解除バナーを表示する UIDocument。")]
        private UIDocument _uiDocument;
        [SerializeField, Min(0f), Tooltip("表示しきってから消え始めるまでの秒数。")]
        private float _holdSeconds = 2.5f;
        [SerializeField, Min(0f), Tooltip("入るときと戻るときにかける秒数。")]
        private float _slideSeconds = 0.3f;
        [SerializeField, Min(0f), Tooltip("入る前に右へずらしておく距離（px）。")]
        private float _slideDistance = 480f;

        private VisualElement _banner;
        private Label _headingLabel;
        private Label _nameLabel;

        /// <summary>
        ///     表示の割合を動かし、終わるまで待つ。
        /// </summary>
        /// <param name="from"> 開始時の割合。 </param>
        /// <param name="to"> 終了時の割合。 </param>
        /// <param name="ease"> イージング。 </param>
        /// <param name="delaySeconds"> 動き始めるまでの秒数。 </param>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        private ValueTask AnimateAsync(
            float from,
            float to,
            Ease ease,
            float delaySeconds,
            CancellationToken cancellationToken)
        {
            return LMotion.Create(from, to, _slideSeconds)
                .WithEase(ease)
                .WithDelay(delaySeconds)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(this, static (rate, state) => state.ApplyVisibility(rate))
                .ToValueTask(cancellationToken);
        }

        /// <summary>
        ///     表示の割合に合わせて、位置と透明度を反映する。
        /// </summary>
        /// <param name="rate"> 表示の割合。0で隠れ、1で表示しきった状態。 </param>
        private void ApplyVisibility(float rate)
        {
            _banner.style.opacity = rate;
            _banner.style.translate = new Translate(_slideDistance * (1f - rate), 0f);
        }
    }
}
