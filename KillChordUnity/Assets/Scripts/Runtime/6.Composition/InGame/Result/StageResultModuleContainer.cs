using KillChord.Runtime.Adaptor.InGame.Result;
using KillChord.Runtime.View.InGame.Result;

namespace KillChord.Runtime.Composition.InGame.Result
{
    /// <summary>
    ///     ステージリザルトモジュールの公開物を保持するContainerです。
    /// </summary>
    public sealed class StageResultModuleContainer
    {
        /// <summary>
        ///     Containerを生成します。
        /// </summary>
        /// <param name="view"> リザルトViewです。 </param>
        public StageResultModuleContainer(StageResultView view)
        {
            View = view;
        }

        /// <summary> リザルトViewです。 </summary>
        public StageResultView View { get; }

        /// <summary> リザルトPresenterです。 </summary>
        public StageResultPresenter Presenter { get; private set; }

        /// <summary> リザルトControllerです。 </summary>
        public StageResultController Controller { get; private set; }

        /// <summary>
        ///     他モジュールへ公開するPresenterを設定します。
        /// </summary>
        /// <param name="presenter"> 公開するPresenterです。 </param>
        public void SetPresenter(StageResultPresenter presenter)
        {
            Presenter = presenter;
        }

        /// <summary>
        ///     他モジュールへ公開するControllerを設定します。
        /// </summary>
        /// <param name="controller"> 公開するControllerです。 </param>
        public void SetController(StageResultController controller)
        {
            Controller = controller;
        }
    }
}
