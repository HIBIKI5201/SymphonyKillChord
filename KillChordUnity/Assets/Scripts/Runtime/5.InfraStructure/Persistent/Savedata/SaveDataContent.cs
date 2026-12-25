using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.Persistent.Savedata;
using SymphonyFramework.ManuscriptModule;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     <see cref="SaveData"/> を Manuscript（SymphonyFramework の保存基盤）で読み書きするための保存用の型。
    ///     <para> フィールド名がそのまま保存ファイルのJSONのキーになるため、名前を変えない。 </para>
    ///     <para>
    ///         読み込みの直後に旧形式のデータを移行し、結果を <see cref="Data"/> へ渡す。
    ///         保存の直前に <see cref="Data"/> の内容を保存用のフィールドへ写す。
    ///     </para>
    /// </summary>
    [Serializable]
    public sealed class SaveDataContent : Content, ISerializationCallbackReceiver
    {
        /// <summary> ゲームが使うセーブデータ。読み直しや削除の後も同じインスタンスを保つ。 </summary>
        public SaveData Data => _data;

        /// <summary>
        ///     保存の直前に、セーブデータの内容を保存用のフィールドへ写す。
        /// </summary>
        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            _skillUnlock = _data.SkillUnlock;
            _skillBuild = _data.SkillBuild;
            _stageProgress = _data.StageProgress;
            _tutorial = _data.Tutorial;
            _audioSettings = _data.AudioSettings;
            _resourceInventory = _data.ResourceInventory;
            _environmentSettings = _data.EnvironmentSettings;
            _isLegacyPointMigrated = true;
        }

        /// <summary>
        ///     読み込みの直後に、旧形式のデータを移行してセーブデータへ渡す。
        /// </summary>
        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            _data.ReplaceContents(
                _skillUnlock,
                _skillBuild,
                _stageProgress,
                _tutorial,
                _audioSettings,
                _resourceInventory,
                _environmentSettings);

            if (!_isLegacyPointMigrated)
            {
                MigrateLegacyPoints(_data);
            }

            // Manuscript は既定値を上書きしてから保存内容を上書きする。
            // このフィールドが無い旧形式を読んだときに前の値が残ると移行が飛ばされるため、毎回falseへ戻す。
            _isLegacyPointMigrated = false;
        }

        [NonSerialized]
        private readonly SaveData _data = new();

        [SerializeField, Tooltip("プレイヤーのスキル解放情報のセーブデータ")]
        private SkillUnlockData _skillUnlock;
        [SerializeField, Tooltip("プレイヤーの装備スキル構成のセーブデータ")]
        private SkillBuildData _skillBuild;
        [SerializeField, Tooltip("プレイヤーのステージ進行状況のセーブデータ")]
        private StageProgressData _stageProgress;
        [SerializeField, Tooltip("プレイヤーのチュートリアル進行状況のセーブデータ")]
        private TutorialData _tutorial;
        [SerializeField, Tooltip("プレイヤーの音量設定")]
        private AudioSettingsData _audioSettings;
        [SerializeField, Tooltip("プレイヤーが所持するゲーム内リソースのセーブデータ")]
        private ResourceInventoryData _resourceInventory;
        [SerializeField, Tooltip("旧形式のポイントをリソース所持数へ移行済みの場合はtrue")]
        private bool _isLegacyPointMigrated;
        [SerializeField, Tooltip("プレイヤーの環境設定")]
        private EnvironmentSettingsData _environmentSettings;

        /// <summary>
        ///     SkillBuild と SkillUnlock に保存されていた旧形式のポイントを、リソースの所持数へ移す。
        /// </summary>
        /// <param name="saveData"> 移行対象のセーブデータ。 </param>
        private static void MigrateLegacyPoints(SaveData saveData)
        {
            AddLegacyPoint(
                saveData.ResourceInventory,
                GameResourceIds.SkillLevelupPoint,
                saveData.SkillBuild.SkillLevelupPoint);
            AddLegacyPoint(
                saveData.ResourceInventory,
                GameResourceIds.ResearchPoint,
                saveData.SkillUnlock.ResearchPoint);
            saveData.SkillBuild.SetSkillLevelupPoint(0);
            saveData.SkillUnlock.SetResearchPoint(0);
        }

        /// <summary>
        ///     旧形式のポイントをリソースの所持数へ足す。
        ///     <para> 破損したセーブでも読み込みを止めないよう、結果を0以上かつintの範囲に収める。 </para>
        /// </summary>
        /// <param name="inventory"> リソースの所持数。 </param>
        /// <param name="resourceId"> 足す先のリソースID。 </param>
        /// <param name="legacyPoint"> 旧形式のポイント。負の値は0として扱う。 </param>
        private static void AddLegacyPoint(ResourceInventoryData inventory, GameResourceId resourceId, int legacyPoint)
        {
            long total = (long)inventory.GetAmount(resourceId) + Math.Max(0, legacyPoint);
            inventory.SetAmount(resourceId, (int)Math.Clamp(total, 0L, int.MaxValue));
        }
    }
}
