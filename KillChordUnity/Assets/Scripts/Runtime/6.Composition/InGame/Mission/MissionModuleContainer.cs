using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Application.InGame.Mission;

namespace KillChord.Runtime.Composition.InGame.Mission
{
    /// <summary>
    ///     ミッションモジュールの公開物を保持するContainerです。
    /// </summary>
    public sealed class MissionModuleContainer
    {
        /// <summary>
        ///     Containerを生成します。
        /// </summary>
        /// <param name="missionRuntimeService"> ミッション実行時サービスです。 </param>
        /// <param name="missionEventController"> ミッションイベント制御です。 </param>
        /// <param name="hudVisibilityState"> 目標ステップで個別に隠すインゲームのUIの状態です。 </param>
        /// <param name="rhythmClockState"> チュートリアルで出す時計型のリズムUIの状態です。使わない場合はnull。 </param>
        public MissionModuleContainer(
            MissionRuntimeService missionRuntimeService,
            MissionEventController missionEventController,
            MissionHudVisibilityState hudVisibilityState,
            RhythmClockState rhythmClockState = null)
        {
            MissionRuntimeService = missionRuntimeService;
            MissionEventController = missionEventController;
            HudVisibilityState = hudVisibilityState;
            RhythmClockState = rhythmClockState;
        }

        /// <summary> ミッション実行時サービスです。 </summary>
        public MissionRuntimeService MissionRuntimeService { get; }

        /// <summary> ミッションイベント制御です。 </summary>
        public MissionEventController MissionEventController { get; }

        /// <summary> 目標ステップで個別に隠すインゲームのUIの状態です。 </summary>
        public MissionHudVisibilityState HudVisibilityState { get; }

        /// <summary> チュートリアルで出す時計型のリズムUIの状態です。使わない場合はnull。 </summary>
        public RhythmClockState RhythmClockState { get; }
    }
}
