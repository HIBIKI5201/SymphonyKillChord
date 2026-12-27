namespace KillChord.Runtime.Adaptor.Persistent.Localization
{
    /// <summary>
    ///     マスターデータの日本語の文を、選択中の言語で取得します。
    ///     表示する直前に訳すことで、言語を切り替えた後も前の言語の文が残らないようにします。
    /// </summary>
    public interface IMasterTextProvider
    {
        /// <summary>
        ///     マスターデータの日本語の文に対応する、選択中の言語の文を取得します。
        /// </summary>
        /// <param name="source"> マスターデータの日本語の文です。 </param>
        /// <returns> 選択中の言語の文です。取得できないときは <paramref name="source"/> を返します。 </returns>
        string GetText(string source);
    }
}
