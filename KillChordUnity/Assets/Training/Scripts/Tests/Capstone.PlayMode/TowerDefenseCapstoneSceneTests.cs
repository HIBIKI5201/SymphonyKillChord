using System.Collections;
using System.Linq;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Composition;
using KillChord.Training.Capstone.View;
using NUnit.Framework;
using SymphonyFramework.PartituraModule;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace KillChord.Training.Capstone.Tests.PlayMode
{
    /// <summary>
    ///     スターターのシーンを再生し、開始から勝利、やり直し、終了までを確かめる。
    /// </summary>
    public sealed class TowerDefenseCapstoneSceneTests
    {
        /// <summary>
        ///     開始して歩兵分隊を出すと、橋を渡って敵の城を壊し、もう一度遊べることを確かめる。
        /// </summary>
        /// <returns> テストの進行。 </returns>
        [UnityTest]
        [Timeout(TIMEOUT_MILLISECONDS)]
        public IEnumerator Battle_FromStartToVictoryAndRetry()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                SCENE_PATH,
                new LoadSceneParameters(LoadSceneMode.Additive));
            Scene scene = SceneManager.GetSceneByPath(SCENE_PATH);
            TowerDefenseBootstrap bootstrap = Find<TowerDefenseBootstrap>(scene);
            yield return new WaitUntil(() => bootstrap.IsReady);

            Assert.IsTrue(Partitura.TryGet(out BattleModuleContainer container));
            BattleQueryService query = container.QueryService;
            Assert.IsFalse(query.IsRunning);

            Click(scene, START_BUTTON);
            Assert.IsTrue(query.IsRunning);

            Time.timeScale = TIME_SCALE;
            Button card = Find<UnitCardView>(scene).GetComponent<Button>();
            yield return new WaitUntil(() => card.interactable);
            card.onClick.Invoke();
            Assert.AreEqual(SQUAD_COUNT, query.CharacterCount);

            yield return new WaitUntil(() => query.IsPlayerVictory);
            Time.timeScale = 1f;
            yield return null;
            Click(scene, RETRY_BUTTON);
            Assert.IsTrue(query.IsRunning);
            Assert.AreEqual(0, query.CharacterCount);
            Assert.AreEqual(query.EnemyCastleHealth.Max, query.EnemyCastleHealth.Current);

            yield return SceneManager.UnloadSceneAsync(scene);
            Assert.IsFalse(Partitura.TryGet(out BattleModuleContainer _));
        }

        /// <summary>
        ///     失敗したときも、時間の進み方を元に戻す。
        /// </summary>
        [TearDown]
        public void RestoreTimeScale()
        {
            Time.timeScale = 1f;
        }

        private const string SCENE_PATH = "Assets/Training/Scenes/Capstone/TowerDefenseCapstone.unity";
        private const string START_BUTTON = "StartButton";
        private const string RETRY_BUTTON = "RetryButton";
        private const float TIME_SCALE = 4f;
        private const int SQUAD_COUNT = 5;
        private const int TIMEOUT_MILLISECONDS = 60000;

        /// <summary>
        ///     名前の合うボタンを押す。
        /// </summary>
        /// <param name="scene"> 探すシーン。 </param>
        /// <param name="name"> ボタンの名前。 </param>
        private static void Click(Scene scene, string name)
        {
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Button>(false))
                .Single(button => button.name == name)
                .onClick.Invoke();
        }

        /// <summary>
        ///     シーンの中からコンポーネントを1つ探す。
        /// </summary>
        /// <typeparam name="T"> 探す型。 </typeparam>
        /// <param name="scene"> 探すシーン。 </param>
        /// <returns> 見つかったコンポーネント。 </returns>
        private static T Find<T>(Scene scene) where T : UnityEngine.Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .First();
        }
    }
}
