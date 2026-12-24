namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     ミニオン1体の移動の指示を View 層へ渡す契約。
    /// </summary>
    public interface ICharacterViewModel
    {
        /// <summary>
        ///     ミニオン1体の移動の指示を反映する。
        /// </summary>
        /// <param name="dto"> 反映する内容。 </param>
        public void Apply(in CharacterViewDto dto);
    }
}
