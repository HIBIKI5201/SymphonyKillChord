using KillChord.Runtime.View.Persistent.Localization;
using LitMotion;
using LitMotion.Extensions;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;

namespace KillChord.Demo.End
{
    /// <summary>
    ///     体験版終了画面の暗転と案内UIの表示を行うViewです。
    /// </summary>
    [AddComponentMenu("KillChord/Demo/End/DemoEndView")]
    public sealed class DemoEndView : MonoBehaviour
    {
        /// <summary>
        ///     暗転を即時に完全な黒へ切り替えます。
        /// </summary>
        public void ShowBlackoutImmediate()
        {
            SetAlpha(_blackoutCanvasGroup, 1.0f);
        }

        /// <summary>
        ///     案内UIをフェードインさせ、完了するまで待機します。
        /// </summary>
        /// <param name="duration"> フェードインにかける秒数です。 </param>
        /// <param name="cancellationToken"> キャンセル用のトークンです。 </param>
        /// <returns> フェードイン完了まで待機するUniTaskです。 </returns>
        public async UniTask ShowEndUiAsync(
            float duration,
            CancellationToken cancellationToken)
        {
            if (_endUiCanvasGroup == null)
            {
                Debug.LogError(
                    $"[{nameof(DemoEndView)}] {nameof(_endUiCanvasGroup)} が設定されていません。",
                    this);
                return;
            }

            _endUiCanvasGroup.gameObject.SetActive(true);

            if (duration <= 0.0f)
            {
                SetAlpha(_endUiCanvasGroup, 1.0f);
                return;
            }

            CancelEndUiFade();

            _endUiFadeHandle = LMotion.Create(0.0f, 1.0f, duration)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAlpha(_endUiCanvasGroup)
                .AddTo(gameObject);

            try
            {
                await _endUiFadeHandle.ToValueTask(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                CancelEndUiFade();
                throw;
            }

            SetAlpha(_endUiCanvasGroup, 1.0f);
        }

        /// <summary>
        ///     タイトルへ戻る操作を促すプロンプトの表示を切り替えます。
        /// </summary>
        /// <param name="isVisible"> 表示する場合はtrueです。 </param>
        public void SetPromptVisible(bool isVisible)
        {
            if (_promptCanvasGroup == null)
            {
                return;
            }

            SetAlpha(_promptCanvasGroup, isVisible ? 1.0f : 0.0f);
        }

        private const string UI_COMMON_TABLE = "UICommon";
        /// <summary> 案内UIの中の、お礼の文のオブジェクト名です。 </summary>
        private const string MESSAGE_NAME = "Message";
        /// <summary> 案内UIの中の、QRコードの説明文のオブジェクト名です。 </summary>
        private const string QR_CAPTION_NAME = "QrCaption";

        [SerializeField, Tooltip("Timelineがアニメートする暗転用CanvasGroupです。")]
        private CanvasGroup _blackoutCanvasGroup;

        [SerializeField, Tooltip("タイトルイラストとQRコードを含む案内UIのCanvasGroupです。")]
        private CanvasGroup _endUiCanvasGroup;

        [SerializeField, Tooltip("タイトルへ戻る操作を促すプロンプトのCanvasGroupです。")]
        private CanvasGroup _promptCanvasGroup;

        [SerializeField, Tooltip("タイトルへ戻る操作を促すプロンプトのテキストです。")]
        private TMP_Text _promptText;

        [SerializeField, Tooltip("スマホで表示するプロンプトの文言です。")]
        private string _mobilePromptText = "画面をタップしてタイトルへ戻る";

        private readonly List<LocalizedElementText> _localizedTexts = new();
        private MotionHandle _endUiFadeHandle;

        /// <summary>
        ///     シーン遷移直後の1フレーム目から黒画面を表示し、案内UIは隠しておきます。
        ///     暗転の明け方と暗転し直しはTimelineのAnimationトラックが制御します。
        /// </summary>
        private void Awake()
        {
            SetAlpha(_blackoutCanvasGroup, 1.0f);
            SetAlpha(_endUiCanvasGroup, 0.0f);
            SetPromptVisible(false);

            BindEndUiText(MESSAGE_NAME, "ui.demo.end.message");
            BindEndUiText(QR_CAPTION_NAME, "ui.demo.end.info");
            if (_promptText == null)
            {
                return;
            }

            // スマホには攻撃ボタンが無いため、タップで戻れることを案内する。
            if (UnityEngine.Application.isMobilePlatform)
            {
                BindText(_promptText, "ui.demo.end.prompt_mobile", _mobilePromptText);
            }
            else
            {
                BindText(_promptText, "ui.demo.end.prompt", _promptText.text);
            }
        }

        /// <summary>
        ///     破棄時に再生中のモーションを停止し、文言の購読を解除します。
        /// </summary>
        private void OnDestroy()
        {
            CancelEndUiFade();
            foreach (LocalizedElementText localizedText in _localizedTexts)
            {
                localizedText.Dispose();
            }
            _localizedTexts.Clear();
        }

        /// <summary>
        ///     案内UIの中のテキストを名前で探し、選択中の言語の文に連携します。
        /// </summary>
        /// <param name="objectName"> 案内UIの直下にあるテキストのオブジェクト名です。 </param>
        /// <param name="entry"> UICommonテーブルのキーです。 </param>
        private void BindEndUiText(string objectName, string entry)
        {
            Transform target = _endUiCanvasGroup != null ? _endUiCanvasGroup.transform.Find(objectName) : null;
            TMP_Text label = target != null ? target.GetComponent<TMP_Text>() : null;
            if (label == null)
            {
                Debug.LogWarning($"[{nameof(DemoEndView)}] {objectName} のテキストが見つかりませんでした。", this);
                return;
            }

            BindText(label, entry, label.text);
        }

        /// <summary>
        ///     テキストを選択中の言語の文に連携します。
        /// </summary>
        /// <param name="label"> 表示先のテキストです。 </param>
        /// <param name="entry"> UICommonテーブルのキーです。 </param>
        /// <param name="fallback"> 翻訳を取得できないときの文です。 </param>
        private void BindText(TMP_Text label, string entry, string fallback)
        {
            _localizedTexts.Add(new LocalizedElementText(
                UI_COMMON_TABLE, entry, text => label.text = text, fallback));
        }

        /// <summary>
        ///     再生中の案内UIフェードを停止します。
        /// </summary>
        private void CancelEndUiFade()
        {
            _endUiFadeHandle.TryCancel();
        }

        /// <summary>
        ///     CanvasGroupの透明度を設定します。
        /// </summary>
        /// <param name="canvasGroup"> 対象のCanvasGroupです。 </param>
        /// <param name="alpha"> 0から1の透明度です。 </param>
        private static void SetAlpha(CanvasGroup canvasGroup, float alpha)
        {
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.alpha = Mathf.Clamp01(alpha);
        }
    }
}
