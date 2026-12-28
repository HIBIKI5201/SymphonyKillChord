using KillChord.Runtime.Adaptor.Persistent.Achievement;
using System;

namespace KillChord.Runtime.Composition.Persistent.Achievement
{
    /// <summary>
    ///     実績モジュールの公開物を保持するContainer。
    /// </summary>
    public sealed class AchievementModuleContainer
    {
        /// <summary>
        ///     実績モジュールの公開物を初期化する。
        /// </summary>
        /// <param name="controller"> ゲーム内の出来事を実績へ伝えるController。 </param>
        /// <param name="presenter"> 実績画面の表示内容を作るPresenter。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        public AchievementModuleContainer(AchievementController controller, AchievementPresenter presenter)
        {
            Controller = controller ?? throw new ArgumentNullException(nameof(controller));
            Presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        }

        /// <summary> ゲーム内の出来事を実績へ伝えるController。 </summary>
        public AchievementController Controller { get; }

        /// <summary> 実績画面の表示内容を作るPresenter。 </summary>
        public AchievementPresenter Presenter { get; }
    }
}
