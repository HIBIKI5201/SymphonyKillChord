using KillChord.Runtime.View.Persistent.Localization;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Input
{
    /// <summary>
    ///     決定ボタンの入力アイコンが、ゲームパッドのボタン配置に合うことを確認するテストです。
    /// </summary>
    public sealed class FaceButtonGlyphLayoutTests
    {
        /// <summary>
        ///     海外式のとき、右ボタンのアイコンが下ボタンのアイコンに替わることを確認します。
        /// </summary>
        /// <param name="glyph"> 日本式で書かれた入力アイコンです。 </param>
        /// <param name="expected"> 海外式で表示する入力アイコンです。 </param>
        [TestCase("<sprite name=\"xb\">", "<sprite name=\"xa\">")]
        [TestCase("<sprite name=\"po\">", "<sprite name=\"px\">")]
        [TestCase("<sprite name=\"na\">", "<sprite name=\"nb\">")]
        [TestCase("<sprite name=\"enter\">", "<sprite name=\"enter\">")]
        [TestCase("-", "-")]
        [TestCase(null, "")]
        public void Apply_OverseasLayout_SwapsFaceButtons(string glyph, string expected)
        {
            Assert.That(FaceButtonGlyphLayout.Apply(glyph, false), Is.EqualTo(expected));
        }

        /// <summary>
        ///     日本式のときは、翻訳のアイコンをそのまま使うことを確認します。
        /// </summary>
        [Test]
        public void Apply_JapaneseLayout_KeepsGlyph()
        {
            Assert.That(FaceButtonGlyphLayout.Apply("<sprite name=\"xb\">", true), Is.EqualTo("<sprite name=\"xb\">"));
        }
    }
}
