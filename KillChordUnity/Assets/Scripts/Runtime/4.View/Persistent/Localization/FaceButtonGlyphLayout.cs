using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.View.Persistent.Localization
{
    /// <summary>
    ///     決定・キャンセルの入力アイコンを、ゲームパッドのボタン配置に合わせます。
    ///     <para>
    ///         UICommonの <c>ui.input.glyph.submit</c> などは日本式（決定=右ボタン、キャンセル=下ボタン）で書かれているため、
    ///         海外式のときは右ボタンと下ボタンのアイコンを入れ替えます。
    ///         攻撃や回避のように配置の設定で変わらない操作には使いません。
    ///     </para>
    /// </summary>
    [NoAutoStaticsCleanup]
    public static partial class FaceButtonGlyphLayout
    {
        /// <summary>
        ///     翻訳に含まれる右ボタンと下ボタンのアイコンを、ボタン配置に合わせます。
        /// </summary>
        /// <param name="glyph"> TMPのスプライトタグを含む入力アイコンの翻訳です。 </param>
        /// <param name="isJapaneseButtonLayout"> 日本式の場合はtrueです。 </param>
        /// <returns> ボタン配置に合わせた入力アイコンの文字列です。 </returns>
        public static string Apply(string glyph, bool isJapaneseButtonLayout)
        {
            if (string.IsNullOrEmpty(glyph))
            {
                return string.Empty;
            }

            return isJapaneseButtonLayout ? glyph : SPRITE_TAG_PATTERN.Replace(glyph, SwapFaceButton);
        }

        /// <summary> スプライト名だけを取り出すパターンです。 </summary>
        private static readonly Regex SPRITE_TAG_PATTERN = new("(?<=<sprite name=\")[^\"]+(?=\">)", RegexOptions.Compiled);

        /// <summary> 日本式と海外式で入れ替える、右ボタンと下ボタンのスプライト名の組です。 </summary>
        private static readonly Dictionary<string, string> FACE_BUTTON_SWAP = new()
        {
            { "xb", "xa" }, { "xa", "xb" },
            { "po", "px" }, { "px", "po" },
            { "na", "nb" }, { "nb", "na" },
            { "fe", "fs" }, { "fs", "fe" },
        };

        /// <summary>
        ///     右ボタンと下ボタンのスプライト名を入れ替えます。ほかのアイコンはそのまま返します。
        /// </summary>
        /// <param name="match"> スプライト名の一致結果です。 </param>
        /// <returns> 入れ替え後のスプライト名です。 </returns>
        private static string SwapFaceButton(Match match)
        {
            return FACE_BUTTON_SWAP.TryGetValue(match.Value, out string swapped) ? swapped : match.Value;
        }
    }
}
