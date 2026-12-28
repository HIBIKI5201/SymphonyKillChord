using KillChord.Runtime.Domain.Persistent.Achievement;
using SymphonyFramework.ManuscriptModule;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.Persistent.Achievement
{
    /// <summary>
    ///     <see cref="AchievementSaveData"/> を Manuscript（SymphonyFramework の保存基盤）で読み書きするための保存用の型。
    ///     <para> フィールド名がそのまま保存ファイルのJSONのキーになるため、名前を変えない。 </para>
    ///     <para> ゲームの進行とは別の型にして別のファイルへ保存するため、セーブデータの初期化では消えない。 </para>
    /// </summary>
    [Serializable]
    public sealed class AchievementSaveDataContent : Content
    {
        /// <summary> 実績の保存データ。 </summary>
        public AchievementSaveData Data => _data;

        [SerializeField, Tooltip("実績の保存データ。")]
        private AchievementSaveData _data = new();
    }
}
