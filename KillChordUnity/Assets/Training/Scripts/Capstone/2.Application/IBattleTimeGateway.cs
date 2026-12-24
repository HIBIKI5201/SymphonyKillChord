namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     戦闘で使う経過時間を取得する契約。
    /// </summary>
    public interface IBattleTimeGateway
    {
        /// <summary> 前のフレームから経過した秒数。 </summary>
        public float DeltaTime { get; }
    }
}
