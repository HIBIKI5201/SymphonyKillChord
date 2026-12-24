namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     カードが選ばれたことを伝えるデータ。
    /// </summary>
    public readonly ref struct UnitSpawnRequestDto
    {
        /// <summary>
        ///     受け渡す値を指定して作成する。
        /// </summary>
        /// <param name="unitId"> 出したいユニットのID。 </param>
        public UnitSpawnRequestDto(string unitId)
        {
            UnitId = unitId;
        }

        /// <summary> 出したいユニットのID。 </summary>
        public string UnitId { get; }
    }
}
