using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Domain.Persistent.Input;
using KillChord.Runtime.View.Persistent.Music;

namespace KillChord.Runtime.Composition.InGame.Bootstrap
{
    /// <summary>
    ///     シーン依存オブジェクトを公開するContainerです。
    /// </summary>
    public sealed class SceneDependencyModuleContainer
    {
        /// <summary>
        ///     Containerを生成します。
        /// </summary>
        /// <param name="stageSceneInstance"> ステージシーン参照です。 </param>
        /// <param name="musicPlayer"> 音楽プレイヤーです。 </param>
        /// <param name="bufferedInputBuffer"> 先行入力のバッファです。 </param>
        /// <param name="mainCamera"> メインカメラです。 </param>
        public SceneDependencyModuleContainer(
            IStageSceneInstance stageSceneInstance,
            MusicPlayer musicPlayer,
            InputBufferingQueue bufferedInputBuffer,
            UnityEngine.Camera mainCamera)
        {
            StageSceneInstance = stageSceneInstance;
            MusicPlayer = musicPlayer;
            BufferedInputBuffer = bufferedInputBuffer;
            MainCamera = mainCamera;
        }

        /// <summary> ステージシーン参照です。 </summary>
        public IStageSceneInstance StageSceneInstance { get; }

        /// <summary> 音楽プレイヤーです。 </summary>
        public MusicPlayer MusicPlayer { get; }

        /// <summary> 先行入力のバッファです。 </summary>
        public InputBufferingQueue BufferedInputBuffer { get; }

        /// <summary> メインカメラです。 </summary>
        public UnityEngine.Camera MainCamera { get; }
    }
}
