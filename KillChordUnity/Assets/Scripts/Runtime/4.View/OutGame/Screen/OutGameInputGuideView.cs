using KillChord.Runtime.View.Persistent.Localization;
using R3;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.Screen
{
    /// <summary>
    ///     アウトゲームの画面下に出す、決定・戻るの操作案内を管理するViewです。
    ///     文は選択中の言語に、ボタンの印はゲームパッドのボタン配置に合わせます。
    /// </summary>
    public sealed class OutGameInputGuideView : IDisposable
    {
        /// <summary>
        ///     操作案内の文とボタンの印を連携します。
        /// </summary>
        /// <param name="root"> 操作案内を含むアウトゲームのルート要素です。 </param>
        /// <param name="isJapaneseButtonLayout"> ゲームパッドのボタン配置が日本式かです。nullの場合はUXMLの印のままにします。 </param>
        /// <exception cref="ArgumentNullException"> ルート要素がnullの場合に発生します。 </exception>
        public OutGameInputGuideView(VisualElement root, ReadOnlyReactiveProperty<bool> isJapaneseButtonLayout)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            VisualElement submitGuide = root.Q<VisualElement>(SUBMIT_GUIDE_NAME);
            VisualElement cancelGuide = root.Q<VisualElement>(CANCEL_GUIDE_NAME);
            BindLabel(submitGuide, SUBMIT_GUIDE_NAME, "ui.outgame.input_guide.submit");
            BindLabel(cancelGuide, CANCEL_GUIDE_NAME, "ui.outgame.input_guide.cancel");

            _submitBadge = submitGuide?.Q<Label>(className: BADGE_CLASS);
            _cancelBadge = cancelGuide?.Q<Label>(className: BADGE_CLASS);
            _layoutSubscription = isJapaneseButtonLayout?.Subscribe(HandleButtonLayoutChanged);
        }

        /// <summary>
        ///     言語とボタン配置の購読を解除します。
        /// </summary>
        public void Dispose()
        {
            _layoutSubscription?.Dispose();
            _layoutSubscription = null;
            foreach (LocalizedElementText localizedText in _localizedTexts)
            {
                localizedText.Dispose();
            }
            _localizedTexts.Clear();
        }

        private const string UI_COMMON_TABLE = "UICommon";
        private const string SUBMIT_GUIDE_NAME = "SubmitGuide";
        private const string CANCEL_GUIDE_NAME = "CancelGuide";
        private const string LABEL_CLASS = "input-guide-label";
        private const string BADGE_CLASS = "input-guide-badge";
        /// <summary> 右ボタンの印の色を付けるUSSクラスです。 </summary>
        private const string EAST_BADGE_CLASS = "input-guide-badge--submit";
        /// <summary> 下ボタンの印の色を付けるUSSクラスです。 </summary>
        private const string SOUTH_BADGE_CLASS = "input-guide-badge--cancel";
        private const string EAST_BUTTON_TEXT = "B";
        private const string SOUTH_BUTTON_TEXT = "A";

        private readonly List<LocalizedElementText> _localizedTexts = new();
        private readonly Label _submitBadge;
        private readonly Label _cancelBadge;
        private IDisposable _layoutSubscription;

        /// <summary>
        ///     案内の文を、選択中の言語の文に連携します。
        /// </summary>
        /// <param name="guide"> 案内の要素です。 </param>
        /// <param name="guideName"> 案内の要素名です。見つからないときの警告に使います。 </param>
        /// <param name="entry"> UICommonテーブルのキーです。 </param>
        private void BindLabel(VisualElement guide, string guideName, string entry)
        {
            Label label = guide?.Q<Label>(className: LABEL_CLASS);
            if (label == null)
            {
                Debug.LogWarning($"[{nameof(OutGameInputGuideView)}] {guideName} の文が見つかりませんでした。");
                return;
            }

            _localizedTexts.Add(new LocalizedElementText(
                UI_COMMON_TABLE, entry, text => label.text = text, label.text));
        }

        /// <summary>
        ///     ボタン配置に合わせて、決定と戻るの印を入れ替えます。
        /// </summary>
        /// <param name="isJapaneseButtonLayout"> 日本式（決定=右ボタン）の場合はtrueです。 </param>
        private void HandleButtonLayoutChanged(bool isJapaneseButtonLayout)
        {
            ApplyBadge(_submitBadge, isJapaneseButtonLayout);
            ApplyBadge(_cancelBadge, !isJapaneseButtonLayout);
        }

        /// <summary>
        ///     印の文字と色を、右ボタンか下ボタンのものにします。
        /// </summary>
        /// <param name="badge"> 対象の印です。無い場合は何もしません。 </param>
        /// <param name="isEastButton"> 右ボタンの場合はtrueです。 </param>
        private static void ApplyBadge(Label badge, bool isEastButton)
        {
            if (badge == null)
            {
                return;
            }

            badge.text = isEastButton ? EAST_BUTTON_TEXT : SOUTH_BUTTON_TEXT;
            badge.EnableInClassList(EAST_BADGE_CLASS, isEastButton);
            badge.EnableInClassList(SOUTH_BADGE_CLASS, !isEastButton);
        }
    }
}
