namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     カードが選ばれたことを Adaptor 層へ伝える契約。
    /// </summary>
    public interface IUnitSpawnSignal
    {
        /// <summary> 通知を受け取るイベント。 </summary>
        public event UnitSpawnRequestHandler OnRequested;

        /// <summary>
        ///     ユニットを出すことを要求する。
        /// </summary>
        /// <param name="dto"> 通知の内容。 </param>
        public void Request(in UnitSpawnRequestDto dto);
    }
}
