using System;

namespace KillChord.Editor.AssetManagement
{
    /// <summary>
    ///     取得元フォルダ ID と配置先パスの組。フォルダ ID は外部から参照/推測される危険性があるため機密扱い。
    ///     DriveImportSecrets側で管理する。
    /// </summary>
    [Serializable]
    public class DriveSourceFolder
    {
        /// <summary> 取得元のDriveフォルダIDです。 </summary>
        public string folderId = "";
        /// <summary> 配置先のパスです。 </summary>
        public string destinationPath = "Assets/Imported";
    }
}
