using System;
using SymphonyFramework.ManuscriptModule;

namespace Research.SaveSystem
{
    /// <summary>
    ///     セーブデータの親クラス。
    ///     SaveStoreが扱えるようにSymphonyFrameworkのSaveDataContentを継承する。
    /// </summary>
    [Serializable]
    public abstract class SaveDataBase : Content
    {
        /// <summary>バージョン番号</summary>
        public string Version { get; set; }
    }
}