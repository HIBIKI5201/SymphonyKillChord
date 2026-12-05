using KillChord.Runtime.Adaptor.OutGame.Scenario;
using KillChord.Runtime.Domain.OutGame.Scenario;
using KillChord.Runtime.Domain.OutGame.StageSelect;
using KillChord.Runtime.InfraStructure.OutGame.Scenario;
using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using KillChord.Runtime.Utility.Identity;
using NUnit.Framework;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KillChord.Tests.EditMode.Scenario
{
    /// <summary>
    ///     シナリオCSV（第1〜12話）の読み込み・カタログ整合性と、シナリオ選択状態を検証します。
    /// </summary>
    public sealed class ScenarioAuthoringCsvTests
    {
        /// <summary>
        ///     第1〜12話のシナリオCSVがすべて読み込め、各話に本文イベントが含まれることを確認します。
        /// </summary>
        [Test]
        public async Task FindByIdAsync_LoadsAllTwelveEpisodesWithTextEvents()
        {
            ScenarioRepository repository = new();
            for (int episode = 1; episode <= EPISODE_COUNT; episode++)
            {
                string scenarioId = $"Episode_{episode}";
                ScenarioDefinition definition = await repository.FindByIdAsync(scenarioId, CancellationToken.None);

                Assert.That(definition, Is.Not.Null, $"{scenarioId} が null です。");
                Assert.That(definition.Events.Count, Is.GreaterThan(0), $"{scenarioId} のイベントが空です。");

                int textCount = 0;
                for (int i = 0; i < definition.Events.Count; i++)
                {
                    if (definition.Events[i] is TextEvent)
                    {
                        textCount++;
                    }
                }

                Assert.That(textCount, Is.GreaterThan(0), $"{scenarioId} に TextEvent がありません。");
            }
        }

        /// <summary>
        ///     第1〜12話が参照する背景ID・立ち絵IDがカタログへ登録されており、TextBox立ち絵を使わないことを確認します。
        /// </summary>
        [Test]
        public async Task FindByIdAsync_UsesRegisteredBackgroundAndPortraitIds()
        {
            BackgroundCatalogAsset backgroundCatalog = AssetDatabase.LoadAssetAtPath<BackgroundCatalogAsset>(
                BACKGROUND_CATALOG_PATH);
            PortraitCatalogAsset portraitCatalog = AssetDatabase.LoadAssetAtPath<PortraitCatalogAsset>(
                PORTRAIT_CATALOG_PATH);
            Assert.That(backgroundCatalog, Is.Not.Null, "BackgroundCatalogAsset が見つかりません。");
            Assert.That(portraitCatalog, Is.Not.Null, "PortraitCatalogAsset が見つかりません。");

            // BackgroundCatalogAsset 内の全エントリのDataIDハッシュが焼き込まれていることも確認する。
            SerializedObject serializedCatalog = new(backgroundCatalog);
            SerializedProperty entriesProperty = serializedCatalog.FindProperty("_entries");
            Assert.That(entriesProperty, Is.Not.Null, "_entries プロパティが見つかりません。");

            for (int i = 0; i < entriesProperty.arraySize; i++)
            {
                SerializedProperty entryProperty = entriesProperty.GetArrayElementAtIndex(i);
                SerializedProperty idProperty = entryProperty.FindPropertyRelative("Id");
                string idString = idProperty.FindPropertyRelative("_id").stringValue;
                int hashId = idProperty.FindPropertyRelative("_hashId").intValue;
                int expectedHash = DataIDHasher.Compute("ScenarioBackground", idString);
                Assert.That(
                    hashId,
                    Is.EqualTo(expectedHash),
                    $"BackgroundCatalogAsset の '{idString}' のハッシュが未更新です。正: {expectedHash}");
            }

            BackgroundRepository backgroundRepository = new(backgroundCatalog);
            PortraitRepository portraitRepository = new(portraitCatalog);
            PortraitId textBoxPortraitId = new(DataIDHasher.Compute("ScenarioPortrait", "TextBox"));
            ScenarioRepository scenarioRepository = new();

            for (int episode = 1; episode <= EPISODE_COUNT; episode++)
            {
                string scenarioId = $"Episode_{episode}";
                ScenarioDefinition definition = await scenarioRepository.FindByIdAsync(
                    scenarioId,
                    CancellationToken.None);

                for (int i = 0; i < definition.Events.Count; i++)
                {
                    IScenarioEvent scenarioEvent = definition.Events[i];
                    if (scenarioEvent is BackgroundEvent bgEvent)
                    {
                        Assert.That(
                            backgroundRepository.TryFindById(bgEvent.BackgroundId, out _),
                            Is.True,
                            $"{scenarioId} が未登録の背景ID ({bgEvent.BackgroundId.Value}) を参照しています。");
                    }
                    else if (scenarioEvent is PortraitEvent portraitEvent)
                    {
                        Assert.That(
                            portraitEvent.PortraitId.Value,
                            Is.Not.EqualTo(textBoxPortraitId.Value),
                            $"{scenarioId} に仮の TextBox 立ち絵が残っています。");
                        Assert.That(
                            portraitRepository.TryFindById(portraitEvent.PortraitId, out _),
                            Is.True,
                            $"{scenarioId} が未登録の立ち絵ID ({portraitEvent.PortraitId.Value}) を参照しています。");
                    }
                }
            }
        }

        /// <summary>
        ///     SelectedScenarioState のカスタム帰還先指定、通常選択、クリアの挙動を確認します。
        /// </summary>
        [Test]
        public void SelectedScenarioState_TracksCustomReturnSceneAndClear()
        {
            SelectedScenarioState state = new();
            ScenarioStageDefinition stage = new(
                new StageId(100),
                "第12話「終幕」",
                "説明",
                StageReward.Empty,
                StageReward.Empty,
                "Scenario",
                "Episode_12");

            state.SelectScenario(stage, "DebugHub");
            Assert.That(state.HasSelectedScenario, Is.True);
            Assert.That(state.HasCustomReturnScene, Is.True);
            Assert.That(state.ReturnSceneName, Is.EqualTo("DebugHub"));
            Assert.That(state.IsOpeningTutorialScenario, Is.False);
            Assert.That(state.CurrentScenarioId, Is.EqualTo("Episode_12"));

            int revision = state.SelectionRevision;
            state.SelectScenario(stage);
            Assert.That(state.HasCustomReturnScene, Is.False);
            Assert.That(state.ReturnSceneName, Is.Empty);
            Assert.That(state.TryClear(revision), Is.False);

            Assert.That(state.TryClear(state.SelectionRevision), Is.True);
            Assert.That(state.HasSelectedScenario, Is.False);
            Assert.That(state.HasCustomReturnScene, Is.False);
            Assert.That(state.ReturnSceneName, Is.Empty);
        }

        /// <summary>
        ///     DebugHub シーンの DebugHubInitializer に第1〜12話のシナリオステージがすべて設定されていることを確認します。
        /// </summary>
        [Test]
        public void DebugHubScene_BindsAllTwelveScenarioStageAssets()
        {
            Scene existingScene = SceneManager.GetSceneByPath(DEBUG_HUB_SCENE_PATH);
            bool wasLoaded = existingScene.isLoaded;
            Scene scene = wasLoaded
                ? existingScene
                : EditorSceneManager.OpenScene(DEBUG_HUB_SCENE_PATH, OpenSceneMode.Additive);

            try
            {
                Assert.That(scene.isLoaded, Is.True, "DebugHub.unity を読み込めませんでした。");
                SerializedProperty scenarioAssetsProperty = FindDebugHubScenarioStageAssetsProperty(scene);
                Assert.That(scenarioAssetsProperty, Is.Not.Null, "DebugHubInitializer._scenarioStageAssets が見つかりません。");
                Assert.That(scenarioAssetsProperty.arraySize, Is.EqualTo(EPISODE_COUNT));

                for (int i = 0; i < EPISODE_COUNT; i++)
                {
                    ScenarioStageAsset stageAsset =
                        scenarioAssetsProperty.GetArrayElementAtIndex(i).objectReferenceValue as ScenarioStageAsset;
                    Assert.That(stageAsset, Is.Not.Null, $"_scenarioStageAssets[{i}] が未設定です。");
                    ScenarioStageDefinition definition = stageAsset.Create(null).Definition as ScenarioStageDefinition;
                    Assert.That(definition, Is.Not.Null);
                    Assert.That(definition.ScenarioId, Is.EqualTo($"Episode_{i + 1}"));
                }
            }
            finally
            {
                if (!wasLoaded && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private const int EPISODE_COUNT = 12;
        private const string BACKGROUND_CATALOG_PATH = "Assets/Level/Data/Master/Scenario/BackgroundCatalogAsset.asset";
        private const string PORTRAIT_CATALOG_PATH = "Assets/Level/Data/Master/Scenario/PortraitCatalogAsset.asset";
        private const string DEBUG_HUB_SCENE_PATH = "Assets/Level/Scenes/Debug/DebugHub.unity";

        /// <summary>
        ///     DebugHub シーン内から _scenarioStageAssets プロパティを検索します。
        /// </summary>
        /// <param name="scene"> 検索対象のシーンです。 </param>
        /// <returns> 見つかったプロパティ。見つからない場合は null です。 </returns>
        private static SerializedProperty FindDebugHubScenarioStageAssetsProperty(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                MonoBehaviour[] components = roots[i].GetComponentsInChildren<MonoBehaviour>(true);
                for (int j = 0; j < components.Length; j++)
                {
                    if (components[j] == null)
                    {
                        continue;
                    }

                    SerializedObject serializedObject = new(components[j]);
                    SerializedProperty property = serializedObject.FindProperty("_scenarioStageAssets");
                    if (property != null)
                    {
                        return property;
                    }
                }
            }

            return null;
        }
    }
}
