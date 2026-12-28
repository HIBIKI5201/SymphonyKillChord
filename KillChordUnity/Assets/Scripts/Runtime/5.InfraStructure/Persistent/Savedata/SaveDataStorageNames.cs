using KillChord.Runtime.InfraStructure.Persistent.Achievement;
using System;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     保存する型ごとの、ファイル名と以前のローダーのキーを決める。
    ///     <para> 型の名前や置き場所を変えても配布済みのセーブデータを読めるよう、<see cref="SaveDataContent"/> は以前の名前を使い続ける。 </para>
    /// </summary>
    public static class SaveDataStorageNames
    {
        /// <summary>
        ///     保存ファイルの名前を、拡張子を付けずに取得する。
        /// </summary>
        /// <param name="dataType"> 保存する型。 </param>
        /// <returns> 拡張子の無いファイル名。 </returns>
        public static string GetFileName(Type dataType)
        {
            if (dataType == typeof(SaveDataContent))
            {
                return SAVE_DATA_FILE_NAME;
            }

            return dataType == typeof(AchievementSaveDataContent) ? ACHIEVEMENT_FILE_NAME : dataType.Name;
        }

        /// <summary>
        ///     以前のローダーがPlayerPrefsへ保存したときのキーを取得する。
        /// </summary>
        /// <param name="dataType"> 保存する型。 </param>
        /// <returns> PlayerPrefsのキー。 </returns>
        public static string GetLegacyKey(Type dataType)
        {
            return dataType == typeof(SaveDataContent) ? SAVE_DATA_LEGACY_KEY : dataType.FullName;
        }

        private const string SAVE_DATA_FILE_NAME = "SaveData";
        private const string ACHIEVEMENT_FILE_NAME = "AchievementSaveData";
        private const string SAVE_DATA_LEGACY_KEY = "KillChord.Runtime.Domain.Persistent.Savedata.SaveData";
    }
}
