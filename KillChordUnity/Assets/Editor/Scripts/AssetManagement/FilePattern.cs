using System;

namespace KillChord.Editor.AssetManagement
{
    /// <summary>
    ///     ファイル除外パターンの定義。
    /// </summary>
    [Serializable]
    public class FilePattern
    {
        /// <summary> 除外パターン文字列。 </summary>
        public string pattern = "";
        /// <summary> パターンの種類 (ワイルドカードまたは正規表現)。 </summary>
        public FilePatternType type = FilePatternType.Wildcard;
    }
}
