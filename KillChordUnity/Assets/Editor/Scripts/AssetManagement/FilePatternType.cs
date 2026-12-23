namespace KillChord.Editor.AssetManagement
{
    /// <summary> ファイル除外パターンの種類。 </summary>
    public enum FilePatternType
    {
        /// <summary> ワイルドカード方式 (*, ? による指定)。 </summary>
        Wildcard,
        /// <summary> 正規表現方式。 </summary>
        Regex
    }
}
