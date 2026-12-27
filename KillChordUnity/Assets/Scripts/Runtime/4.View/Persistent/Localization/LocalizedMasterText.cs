using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace KillChord.Runtime.View.Persistent.Localization
{
    /// <summary>
    ///     マスターデータの日本語の文を、選択中の言語で表示し続けます。
    ///     Localizationの初期化が終わったときと言語が変わったときに、訳し直して適用します。
    /// </summary>
    public sealed class LocalizedMasterText : IDisposable
    {
        /// <summary>
        ///     選択中の言語の文を適用し、言語の変更通知を購読します。
        /// </summary>
        /// <param name="source"> マスターデータの日本語の文です。 </param>
        /// <param name="applyText"> 表示テキストを適用する処理です。 </param>
        /// <exception cref="ArgumentNullException"> テキスト適用処理がnullの場合に発生します。 </exception>
        public LocalizedMasterText(string source, Action<string> applyText)
        {
            _source = source;
            _applyText = applyText ?? throw new ArgumentNullException(nameof(applyText));

            bool isInitialized = LocalizationSettings.InitializationOperation.IsDone;
            Apply();
            LocalizationSettings.SelectedLocaleChanged += HandleSelectedLocaleChanged;
            if (!isInitialized)
            {
                // 初期化前は日本語のまま表示されるため、終わった時点で訳し直す。
                LocalizationInitializer.RunWhenInitialized(_ => Apply());
            }
        }

        /// <summary>
        ///     言語の変更通知を解除します。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            LocalizationSettings.SelectedLocaleChanged -= HandleSelectedLocaleChanged;
            _isDisposed = true;
        }

        private readonly string _source;
        private readonly Action<string> _applyText;
        private bool _isDisposed;

        /// <summary>
        ///     言語が変わったときに、新しい言語の文を適用します。
        /// </summary>
        /// <param name="locale"> 新しく選択された言語です。 </param>
        private void HandleSelectedLocaleChanged(Locale locale)
        {
            Apply();
        }

        /// <summary>
        ///     選択中の言語の文を適用します。破棄した後は何もしません。
        /// </summary>
        private void Apply()
        {
            if (_isDisposed)
            {
                return;
            }

            _applyText(MasterTextLocalizer.Localize(_source));
        }
    }
}
