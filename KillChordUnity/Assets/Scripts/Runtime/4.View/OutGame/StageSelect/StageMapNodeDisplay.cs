namespace KillChord.Runtime.View.OutGame.StageSelect
{
    /// <summary>
    ///     作戦マップに置く1ノード分の表示情報。
    /// </summary>
    public readonly struct StageMapNodeDisplay
    {
        /// <summary>
        ///     表示情報を初期化する。
        /// </summary>
        /// <param name="stageId"> ステージIDの値。 </param>
        /// <param name="column"> 配置する列（左から0始まり）。 </param>
        /// <param name="row"> 配置する行（上から0始まり）。 </param>
        /// <param name="isBattle"> バトルステージの場合はtrue。 </param>
        /// <param name="stageName"> ノードに表示する、マスターデータの日本語のステージ名。 </param>
        public StageMapNodeDisplay(int stageId, int column, int row, bool isBattle, string stageName)
        {
            StageId = stageId;
            Column = column;
            Row = row;
            IsBattle = isBattle;
            StageName = stageName;
        }

        /// <summary> ステージIDの値。 </summary>
        public int StageId { get; }

        /// <summary> 配置する列（左から0始まり）。 </summary>
        public int Column { get; }

        /// <summary> 配置する行（上から0始まり）。 </summary>
        public int Row { get; }

        /// <summary> バトルステージの場合はtrue。 </summary>
        public bool IsBattle { get; }

        /// <summary> ノードに表示する、マスターデータの日本語のステージ名。 </summary>
        public string StageName { get; }
    }
}
