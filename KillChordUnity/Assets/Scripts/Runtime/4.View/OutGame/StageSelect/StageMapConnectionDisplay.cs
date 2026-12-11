namespace KillChord.Runtime.View.OutGame.StageSelect
{
    /// <summary>
    ///     作戦マップに引く1本の接続線の表示情報。
    /// </summary>
    public readonly struct StageMapConnectionDisplay
    {
        /// <summary>
        ///     表示情報を初期化する。
        /// </summary>
        /// <param name="fromStageId"> 接続元のステージIDの値。 </param>
        /// <param name="toStageId"> 接続先のステージIDの値。 </param>
        public StageMapConnectionDisplay(int fromStageId, int toStageId)
        {
            FromStageId = fromStageId;
            ToStageId = toStageId;
        }

        /// <summary> 接続元のステージIDの値。 </summary>
        public int FromStageId { get; }

        /// <summary> 接続先のステージIDの値。 </summary>
        public int ToStageId { get; }
    }
}
