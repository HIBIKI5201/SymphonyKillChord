namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     兵力と城の体力を View 層へ渡す契約。
    /// </summary>
    public interface IBattleHudViewModel
    {
        /// <summary>
        ///     兵力と城の体力を反映する。
        /// </summary>
        /// <param name="dto"> 反映する内容。 </param>
        public void Apply(in BattleHudDto dto);
    }
}
