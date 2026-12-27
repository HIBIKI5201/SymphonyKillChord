using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace KillChord.Runtime.View.Persistent.Localization
{
    /// <summary>
    ///     言語が変わったことを知らせます。
    ///     複数の文をまとめて作り直す画面が、開いたまま言語を変えられたときに使います。
    /// </summary>
    public sealed class LanguageChangeNotifier : IDisposable
    {
        /// <summary>
        ///     言語の変更通知を購読します。
        /// </summary>
        /// <param name="onChanged"> 言語が変わった後に呼ぶ処理です。 </param>
        /// <exception cref="ArgumentNullException"> 処理がnullの場合に発生します。 </exception>
        public LanguageChangeNotifier(Action onChanged)
        {
            _onChanged = onChanged ?? throw new ArgumentNullException(nameof(onChanged));
            LocalizationSettings.SelectedLocaleChanged += HandleSelectedLocaleChanged;
        }

        /// <summary>
        ///     言語の変更通知を解除します。
        /// </summary>
        public void Dispose()
        {
            LocalizationSettings.SelectedLocaleChanged -= HandleSelectedLocaleChanged;
        }

        private readonly Action _onChanged;

        /// <summary>
        ///     言語が変わったことを知らせます。
        /// </summary>
        /// <param name="locale"> 新しく選択された言語です。 </param>
        private void HandleSelectedLocaleChanged(Locale locale)
        {
            _onChanged();
        }
    }
}
