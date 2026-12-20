using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.View.InGame.Animation;
using KillChord.Runtime.View.InGame.Player;
using KillChord.Runtime.View.InGame.Skill;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KillChord.Runtime.Composition.InGame.Player
{
    /// <summary>
    ///     ステージのスポーン地点へプレイヤーViewを生成する処理をまとめた静的クラスです。
    /// </summary>
    public static class PlayerViewSpawner
    {
        /// <summary>
        ///     ステージのスポーン地点へプレイヤーViewを生成し、子のスキルViewとアニメーションViewを解決します。
        /// </summary>
        /// <param name="prefab"> 生成するプレイヤーViewのプレハブです。 </param>
        /// <param name="scene"> 生成したプレイヤーを置くシーンです。 </param>
        /// <param name="logContext"> ログに添えるオブジェクトです。 </param>
        /// <param name="player"> 生成したプレイヤーViewです。 </param>
        /// <param name="skillVisuals"> プレイヤー配下のスキルViewです。 </param>
        /// <param name="characterAnimationView"> プレイヤー配下のアニメーションViewです。 </param>
        /// <param name="spawnPointTransform"> 使用したスポーン地点です。 </param>
        /// <returns> 生成に成功した場合はtrue。 </returns>
        public static bool TrySpawn(
            PlayerView prefab,
            Scene scene,
            Object logContext,
            out PlayerView player,
            out SkillView[] skillVisuals,
            out CharacterAnimationView characterAnimationView,
            out Transform spawnPointTransform)
        {
            player = null;
            skillVisuals = null;
            characterAnimationView = null;

            if (!TryResolveSpawnPointTransform(out spawnPointTransform))
            {
                Debug.LogError(
                    $"[{nameof(PlayerViewSpawner)}] {nameof(IStageSceneInstance)} または PlayerSpawnPoint が見つかりません。",
                    logContext);
                return false;
            }

            player = Object.Instantiate(
                prefab,
                spawnPointTransform.position,
                spawnPointTransform.rotation);
            player.name = prefab.name;
            SceneManager.MoveGameObjectToScene(player.gameObject, scene);

            skillVisuals = player.GetComponentsInChildren<SkillView>(true);
            if (!TryResolveCharacterAnimationView(player, out characterAnimationView))
            {
                Object.Destroy(player.gameObject);
                player = null;
                skillVisuals = null;
                Debug.LogError(
                    $"[{nameof(PlayerViewSpawner)}] {nameof(CharacterAnimationView)} の取得に失敗しました。",
                    logContext);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     プレイヤー生成位置のTransformを解決します。
        /// </summary>
        /// <param name="spawnPointTransform"> 解決結果です。 </param>
        /// <returns> 解決に成功した場合はtrue。 </returns>
        private static bool TryResolveSpawnPointTransform(out Transform spawnPointTransform)
        {
            spawnPointTransform = null;

            IStageSceneInstance stageSceneInstance = ServiceLookup.GetOrNull<IStageSceneInstance>();
            if (stageSceneInstance == null || stageSceneInstance.PlayerSpawnPointTransform == null)
            {
                return false;
            }

            spawnPointTransform = stageSceneInstance.PlayerSpawnPointTransform;
            return true;
        }

        /// <summary>
        ///     プレイヤー配下の CharacterAnimationView を解決します。無ければAnimatorへ追加します。
        /// </summary>
        /// <param name="player"> 探す対象のプレイヤーViewです。 </param>
        /// <param name="characterAnimationView"> 解決したViewです。 </param>
        /// <returns> 解決に成功した場合はtrue。 </returns>
        private static bool TryResolveCharacterAnimationView(
            PlayerView player,
            out CharacterAnimationView characterAnimationView)
        {
            characterAnimationView = player.GetComponentInChildren<CharacterAnimationView>(true);
            if (characterAnimationView != null)
            {
                return true;
            }

            Animator animator = player.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                return false;
            }

            characterAnimationView = animator.GetComponent<CharacterAnimationView>();
            if (characterAnimationView != null)
            {
                return true;
            }

            characterAnimationView = animator.gameObject.AddComponent<CharacterAnimationView>();
            return characterAnimationView != null;
        }
    }
}
