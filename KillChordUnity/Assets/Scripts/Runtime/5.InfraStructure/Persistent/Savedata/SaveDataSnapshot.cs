using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     保存に失敗した場合にキャッシュを戻すための、セーブデータの変更前状態。
    ///     <para>
    ///         対象は進行・報酬・スキルのデータ。音量と環境設定は各リポジトリが自分で戻すため含めない。
    ///     </para>
    ///     <para>
    ///         各データのインスタンスを保ったままJSONで上書きして戻す。
    ///         インスタンスを差し替えないのは、参照を保持している呼び出し元が古いインスタンスを見続けることを防ぐため。
    ///     </para>
    /// </summary>
    internal sealed class SaveDataSnapshot
    {
        /// <summary>
        ///     セーブデータの現在の内容を複製して保持する。
        /// </summary>
        /// <param name="saveData"> 複製元のセーブデータ。 </param>
        private SaveDataSnapshot(SaveData saveData)
        {
            // ResourceInventory プロパティを介さずJSONから複製し、移行前の所持数と移行フラグも復元可能にする。
            SnapshotState snapshotState =
                JsonUtility.FromJson<SnapshotState>(JsonUtility.ToJson(saveData))
                ?? new SnapshotState();
            _resourceInventoryJson = JsonUtility.ToJson(snapshotState.ResourceInventory);
            _isLegacyPointMigrated = snapshotState.IsLegacyPointMigrated;
            _stageProgressJson = JsonUtility.ToJson(saveData.StageProgress);
            _tutorialJson = JsonUtility.ToJson(saveData.Tutorial);
            _skillBuildJson = JsonUtility.ToJson(saveData.SkillBuild);
            _skillUnlockJson = JsonUtility.ToJson(saveData.SkillUnlock);
        }

        /// <summary>
        ///     セーブデータの現在の内容を複製する。
        /// </summary>
        /// <param name="saveData"> 複製元のセーブデータ。 </param>
        /// <returns> 変更前状態。 </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="saveData"/> がnullの場合。 </exception>
        public static SaveDataSnapshot Capture(SaveData saveData)
        {
            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            return new SaveDataSnapshot(saveData);
        }

        /// <summary>
        ///     保持している内容をセーブデータへ書き戻す。
        /// </summary>
        /// <param name="saveData"> 書き戻す先のセーブデータ。 </param>
        public void Restore(SaveData saveData)
        {
            // 復元用アクセスで旧ポイント移行が再実行されないよう、一時的に移行済みとして扱う。
            JsonUtility.FromJsonOverwrite(LEGACY_POINT_MIGRATED_JSON, saveData);
            JsonUtility.FromJsonOverwrite(_resourceInventoryJson, saveData.ResourceInventory);
            JsonUtility.FromJsonOverwrite(_stageProgressJson, saveData.StageProgress);
            JsonUtility.FromJsonOverwrite(_tutorialJson, saveData.Tutorial);
            JsonUtility.FromJsonOverwrite(_skillBuildJson, saveData.SkillBuild);
            JsonUtility.FromJsonOverwrite(_skillUnlockJson, saveData.SkillUnlock);
            JsonUtility.FromJsonOverwrite(
                _isLegacyPointMigrated
                    ? LEGACY_POINT_MIGRATED_JSON
                    : LEGACY_POINT_NOT_MIGRATED_JSON,
                saveData);
        }

        private const string LEGACY_POINT_MIGRATED_JSON = "{\"_isLegacyPointMigrated\":true}";
        private const string LEGACY_POINT_NOT_MIGRATED_JSON = "{\"_isLegacyPointMigrated\":false}";

        private readonly string _resourceInventoryJson;
        private readonly bool _isLegacyPointMigrated;
        private readonly string _stageProgressJson;
        private readonly string _tutorialJson;
        private readonly string _skillBuildJson;
        private readonly string _skillUnlockJson;

        /// <summary>
        ///     SaveData の非公開シリアライズフィールドから、移行前の状態を読み取るための一時データ。
        /// </summary>
        [Serializable]
        private sealed class SnapshotState
        {
            /// <summary> 移行を発生させずに取得したリソース所持数。 </summary>
            internal ResourceInventoryData ResourceInventory => _resourceInventory ?? new ResourceInventoryData();

            /// <summary> 旧形式ポイントを移行済みの場合はtrue。 </summary>
            internal bool IsLegacyPointMigrated => _isLegacyPointMigrated;

            [SerializeField, Tooltip("移行を発生させずに複製したリソース所持数。")]
            private ResourceInventoryData _resourceInventory;

            [SerializeField, Tooltip("旧形式ポイントを移行済みの場合はtrue。")]
            private bool _isLegacyPointMigrated;
        }
    }
}
