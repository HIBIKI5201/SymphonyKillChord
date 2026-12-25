using System;
using UnityEngine;

namespace KillChord.Runtime.Domain.Persistent.Savedata
{
    /// <summary>
    ///     プレイヤーのセーブデータを表すクラス。
    ///     各種セーブデータクラスをメンバー変数として保持している。
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>
        ///     SaveData クラスの新しいインスタンスを初期化する。
        /// </summary>
        public SaveData()
        {
            _skillUnlock = new();
            _skillBuild = new();
            _stageProgress = new();
            _tutorial = new();
            _audioSettings = new();
            _resourceInventory = new();
            _environmentSettings = new();
        }

        /// <summary> プレイヤーのスキル解放情報のセーブデータを表すプロパティ。 </summary>
        public SkillUnlockData SkillUnlock => _skillUnlock;

        /// <summary> プレイヤーの装備スキル構成のセーブデータを表すプロパティ。 </summary>
        public SkillBuildData SkillBuild => _skillBuild;

        /// <summary> プレイヤーのステージ進行状況のセーブデータを表すプロパティ。 </summary>
        public StageProgressData StageProgress => _stageProgress;

        /// <summary> プレイヤーのチュートリアル進行状況のセーブデータを表すプロパティ。 </summary>
        public TutorialData Tutorial => _tutorial;

        /// <summary> プレイヤーの音量設定を表すプロパティ。 </summary>
        public AudioSettingsData AudioSettings => _audioSettings;

        /// <summary> プレイヤーが所持するゲーム内リソースのセーブデータを表すプロパティ。 </summary>
        public ResourceInventoryData ResourceInventory => _resourceInventory;

        /// <summary> プレイヤーの環境設定を表すプロパティ。 </summary>
        public EnvironmentSettingsData EnvironmentSettings => _environmentSettings;

        /// <summary>
        ///     読み込んだ内容へ差し替える。
        ///     <para> このインスタンスを保持している呼び出し元が、読み直し後も同じ参照で新しい内容を見られるようにする。 </para>
        /// </summary>
        /// <param name="skillUnlock"> スキル解放情報。nullの場合は既定値を使う。 </param>
        /// <param name="skillBuild"> 装備スキル構成。nullの場合は既定値を使う。 </param>
        /// <param name="stageProgress"> ステージ進行状況。nullの場合は既定値を使う。 </param>
        /// <param name="tutorial"> チュートリアル進行状況。nullの場合は既定値を使う。 </param>
        /// <param name="audioSettings"> 音量設定。nullの場合は既定値を使う。 </param>
        /// <param name="resourceInventory"> リソースの所持数。nullの場合は既定値を使う。 </param>
        /// <param name="environmentSettings"> 環境設定。nullの場合は既定値を使う。 </param>
        public void ReplaceContents(
            SkillUnlockData skillUnlock,
            SkillBuildData skillBuild,
            StageProgressData stageProgress,
            TutorialData tutorial,
            AudioSettingsData audioSettings,
            ResourceInventoryData resourceInventory,
            EnvironmentSettingsData environmentSettings)
        {
            _skillUnlock = skillUnlock ?? new();
            _skillBuild = skillBuild ?? new();
            _stageProgress = stageProgress ?? new();
            _tutorial = tutorial ?? new();
            _audioSettings = audioSettings ?? new();
            _resourceInventory = resourceInventory ?? new();
            _environmentSettings = environmentSettings ?? new();
        }

        // セーブデータの各種データを保持するメンバー変数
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
        [SerializeField, Tooltip("プレイヤーの環境設定")]
        private EnvironmentSettingsData _environmentSettings;
    }
}
