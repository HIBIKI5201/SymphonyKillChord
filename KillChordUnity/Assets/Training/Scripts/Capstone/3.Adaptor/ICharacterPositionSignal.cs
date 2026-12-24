namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     ミニオンが画面上で動いた結果の位置を Adaptor 層へ伝える契約。
    /// </summary>
    public interface ICharacterPositionSignal
    {
        /// <summary> 通知を受け取るイベント。 </summary>
        public event CharacterPositionHandler OnReported;

        /// <summary>
        ///     位置を伝える。
        /// </summary>
        /// <param name="dto"> 通知の内容。 </param>
        public void Report(in CharacterPositionDto dto);
    }
}
