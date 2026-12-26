using KillChord.Runtime.Adaptor.Persistent.Localization;
using KillChord.Runtime.View.OutGame.SkillTree;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.SkillTree
{
    /// <summary>
    ///     スキルツリー画面の倍率が、選択中の言語の表記になることを確認するテストです。
    /// </summary>
    public sealed class SkillTreeStatValueFormatterTests
    {
        /// <summary>
        ///     翻訳の書式へ、小数点2桁の倍率を埋め込むことを確認します。
        /// </summary>
        [Test]
        public void FormatMultiplier_WithTranslation_UsesTranslatedFormat()
        {
            Assert.That(
                SkillTreeStatValueFormatter.FormatMultiplier(1.5f, new FixedTextProvider("{0}x")),
                Is.EqualTo("1.50x"));
        }

        /// <summary>
        ///     翻訳の取得元が無いときは、日本語で表記することを確認します。
        /// </summary>
        [Test]
        public void FormatMultiplier_WithoutProvider_UsesJapanese()
        {
            Assert.That(SkillTreeStatValueFormatter.FormatMultiplier(1.25f, null), Is.EqualTo("1.25倍"));
        }

        /// <summary>
        ///     翻訳の書式が壊れているときは、日本語で表記することを確認します。
        /// </summary>
        [Test]
        public void FormatMultiplier_WithBrokenFormat_FallsBackToJapanese()
        {
            Assert.That(
                SkillTreeStatValueFormatter.FormatMultiplier(2f, new FixedTextProvider("{0")),
                Is.EqualTo("2.00倍"));
        }

        /// <summary>
        ///     どのキーにも同じ文を返す、テスト用の取得元です。
        /// </summary>
        private sealed class FixedTextProvider : IUiTextProvider
        {
            /// <summary>
            ///     返す文を指定して初期化します。
            /// </summary>
            /// <param name="text"> 返す文です。 </param>
            public FixedTextProvider(string text)
            {
                _text = text;
            }

            /// <inheritdoc />
            public string GetText(string key, string fallback)
            {
                return _text;
            }

            private readonly string _text;
        }
    }
}
