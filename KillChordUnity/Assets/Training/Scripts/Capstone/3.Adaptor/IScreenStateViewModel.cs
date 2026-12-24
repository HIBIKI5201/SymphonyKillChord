namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     表示する画面を View 層へ渡す契約。
    /// </summary>
    public interface IScreenStateViewModel
    {
        /// <summary>
        ///     表示する画面を反映する。
        /// </summary>
        /// <param name="dto"> 反映する内容。 </param>
        public void Apply(in ScreenStateDto dto);
    }
}
