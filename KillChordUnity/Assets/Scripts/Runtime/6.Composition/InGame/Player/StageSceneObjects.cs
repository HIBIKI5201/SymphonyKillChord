using SymphonyFramework.PartituraModule;
using UnityEngine;
using KillChord.Runtime.View.InGame.Player;

namespace KillChord.Runtime.Composition.InGame.Player
{
    /// <summary>
    ///     ステージシーン内で共有する参照を登録するクラス。
    /// </summary>
    [AddComponentMenu("KillChord/Composition/Player/StageSceneObjects")]
    public class StageSceneObjects : MonoBehaviour, IStageSceneInstance
    {
        [SerializeField, Tooltip("プレイヤーの生成位置です。")]
        private PlayerSpawnPoint _playerSpawnPoint;

        /// <summary> プレイヤーの生成位置です。 </summary>
        public Transform PlayerSpawnPointTransform => _playerSpawnPoint != null ? _playerSpawnPoint.transform : null;

        /// <summary> サービスロケーターへシーン参照を登録する。 </summary>
        private void Awake()
        {
            Partitura.Register<IStageSceneInstance>(this, LifetimeEnum.Scene);
        }

        /// <summary>
        ///     サービスロケーターから自身の登録を解除する。
        /// </summary>
        private void OnDestroy()
        {
            Partitura.Unregister<IStageSceneInstance>(this);
        }
    }
}
