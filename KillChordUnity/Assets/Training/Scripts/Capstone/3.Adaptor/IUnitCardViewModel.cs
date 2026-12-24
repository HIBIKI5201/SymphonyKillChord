namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     カード1枚分の内容を View 層へ渡す契約。
    /// </summary>
    public interface IUnitCardViewModel
    {
        /// <summary>
        ///     カード1枚分の内容を反映する。
        /// </summary>
        /// <param name="dto"> 反映する内容。 </param>
        public void Apply(in UnitCardDto dto);
    }
}
