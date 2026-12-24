namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     画面を切り替える操作を Adaptor 層へ伝える契約。
    /// </summary>
    public interface IScreenTransitionSignal
    {
        /// <summary> 通知を受け取るイベント。 </summary>
        public event ScreenTransitionRequestHandler OnRequested;

        /// <summary>
        ///     画面の切り替えを要求する。
        /// </summary>
        /// <param name="dto"> 通知の内容。 </param>
        public void Request(in ScreenTransitionRequestDto dto);
    }
}
