using KillChord.Runtime.Adaptor.Persistent.Localization;

namespace KillChord.Runtime.View.Persistent.Localization
{
    /// <summary>
    ///     MasterText テーブルから、選択中の言語の文を取得します。
    /// </summary>
    public sealed class MasterTextProvider : IMasterTextProvider
    {
        /// <summary>
        ///     マスターデータの日本語の文に対応する、選択中の言語の文を取得します。
        /// </summary>
        /// <param name="source"> マスターデータの日本語の文です。 </param>
        /// <returns> 選択中の言語の文です。取得できないときは <paramref name="source"/> を返します。 </returns>
        public string GetText(string source)
        {
            return MasterTextLocalizer.Localize(source);
        }
    }
}
