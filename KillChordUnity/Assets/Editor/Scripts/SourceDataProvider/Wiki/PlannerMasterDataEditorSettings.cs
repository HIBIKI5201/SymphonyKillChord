using KillChord.Editor.Utility;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace KillChord.Editor.SourceDataProvider.Wiki
{
    /// <summary>
    ///     プランナー向けマスターデータ画面のページ定義を保持します。
    /// </summary>
    [FilePath(
        ProviderConst.PROJECT_SETTINGS_PATH + "PlannerMasterDataEditorSettings.asset",
        FilePathAttribute.Location.ProjectFolder)]
    /// <summary>
    ///     Planner Master Data ウィンドウのページ定義を保持するエディタ設定。
    /// </summary>
    internal sealed class PlannerMasterDataEditorSettings : ScriptableSingleton<PlannerMasterDataEditorSettings>
    {
        /// <summary> 登録済みのページ一覧です。 </summary>
        public IReadOnlyList<PageDefinition> Pages
        {
            get
            {
                EnsureDefaults();
                return _pages;
            }
        }

        /// <summary>
        ///     設定をProjectSettingsへ保存します。
        /// </summary>
        public void SaveSettings()
        {
            EnsureDefaults();
            Save(true);
        }

        [SerializeField, Tooltip("プランナー向け画面のページ定義一覧です。")]
        private List<PageDefinition> _pages = CreateDefaultPages();

        [SerializeField, HideInInspector, Tooltip("既定値で初期化済みかどうかです。")]
        private bool _isInitialized;

        /// <summary>
        ///     初期ページ定義が未設定の場合に既定値を補完します。
        /// </summary>
        private void EnsureDefaults()
        {
            if (_isInitialized)
            {
                return;
            }

            if (_pages == null || _pages.Count == 0)
            {
                _pages = CreateDefaultPages();
            }

            _isInitialized = true;
        }

        /// <summary>
        ///     初期ページ定義を生成します。
        /// </summary>
        /// <returns> 初期ページ定義一覧です。 </returns>
        private static List<PageDefinition> CreateDefaultPages()
        {
            // ページ名・表示するデータアセットのキー・表示するコレクションキーの組。
            return new List<PageDefinition>
            {
                new(
                    "Stage Select",
                    new List<string>
                    {
                        "StageTreeAsset",
                        "EnemyWaveDefinitionRepository",
                        "EnemyDefinitionRepository",
                        "EnemyMissionKeyRepository",
                        "MissionDefinitionRepository"
                    },
                    new List<string>
                    {
                        "StageAsset",
                        "StageBind",
                        "Wave",
                        "EnemyData",
                        "EnemyMissionKey",
                        "Mission"
                    }),
                new(
                    "Player",
                    new List<string>
                    {
                        "Player",
                        "PlayerConfig",
                        "OutGameSkillRepository"
                    },
                    new List<string>
                    {
                        "PlayerAttack",
                        "Skill"
                    }),
                new(
                    "UI",
                    new List<string>
                    {
                        "CameraConfig",
                        "SkillInputProgressViewConfigAsset",
                        "RhythmJudgmentDefinitionAsset",
                        "TitleScreenRuleData",
                        "OutGameScreenRuleData"
                    },
                    new List<string>
                    {
                        "TitleScreenRule",
                        "OutGameScreenRule"
                    }),
                new(
                    "Enemy",
                    new List<string>
                    {
                        "ExampleEnemyMoveData",
                        "InfantryEnemyMoveData",
                        "ShellAttackData",
                        "BossAttackEntryRepo",
                        "EnemyDefinitionRepository",
                        "CharacterDefinitionRepository",
                        "ExampleBattleMusicData",
                        "ExampleEncountMusicData",
                        "ShellMusicData"
                    },
                    new List<string>
                    {
                        "BossAttackEntry",
                        "EnemyData",
                        "Character"
                    }),
                new(
                    "Skill Tree",
                    new List<string>
                    {
                        "SkillNodeDataRepo",
                        "SkillNodeBindRepo",
                        "OutGameSkillRepository",
                        "SkillNodePhaseBindDataRepo"
                    },
                    new List<string>
                    {
                        "SkillNode",
                        "SkillNodeBind",
                        "Skill",
                        "SkillNodePhaseBind"
                    }),
                new(
                    "Scenario",
                    new List<string>
                    {
                        "BackgroundCatalogAsset",
                        "AnimationCatalogAsset",
                        "PortraitCatalogAsset",
                        "ScenarioSettingsAsset"
                    },
                    new List<string>
                    {
                        "ScenarioBackground",
                        "ScenarioAnimation",
                        "ScenarioPortrait"
                    })
            };
        }

        /// <summary>
        ///     1ページ分の定義を保持します。
        /// </summary>
        [Serializable]
        internal sealed class PageDefinition
        {
            /// <summary>
            ///     ページ定義を初期化します。
            /// </summary>
            /// <param name="displayName"> 表示名です。 </param>
            /// <param name="dataAssetAddressableKeys"> 紐づくDataAssetキー一覧です。 </param>
            /// <param name="collectionCategories"> 紐づくcollectionカテゴリ一覧です。 </param>
            public PageDefinition(
                string displayName,
                List<string> dataAssetAddressableKeys,
                List<string> collectionCategories)
            {
                _displayName = displayName;
                _dataAssetAddressableKeys = dataAssetAddressableKeys ?? new List<string>();
                _collectionCategories = collectionCategories ?? new List<string>();
            }

            /// <summary> ページの表示名です。 </summary>
            public string DisplayName => _displayName;

            /// <summary> ページで扱うDataAssetキー一覧です。 </summary>
            public IReadOnlyList<string> DataAssetAddressableKeys => _dataAssetAddressableKeys;

            /// <summary> ページで扱うcollectionカテゴリ一覧です。 </summary>
            public IReadOnlyList<string> CollectionCategories => _collectionCategories;

            [SerializeField, Tooltip("サイドバーへ表示するページ名です。")]
            private string _displayName;

            [FormerlySerializedAs("_sourceAssetAddressableKeys")]
            [SerializeField, Tooltip("このページで扱うデータアセットのAddressableキー一覧です。")]
            private List<string> _dataAssetAddressableKeys = new();

            [SerializeField, Tooltip("このページで扱うcollectionカテゴリ一覧です。")]
            private List<string> _collectionCategories = new();
        }
    }
}
