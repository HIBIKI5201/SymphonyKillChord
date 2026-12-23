namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     カード1枚分の内容を ViewModel へ渡すデータ。
    /// </summary>
    public readonly ref struct UnitCardDto
    {
        /// <summary>
        ///     受け渡す値を指定して作成する。
        /// </summary>
        /// <param name="name"> ユニットの名前。 </param>
        /// <param name="cost"> 出すときに使う兵力。 </param>
        /// <param name="canSpawn"> 今すぐ出せるか。 </param>
        public UnitCardDto(string name, int cost, bool canSpawn)
        {
            Name = name;
            Cost = cost;
            CanSpawn = canSpawn;
        }

        /// <summary> ユニットの名前。 </summary>
        public string Name { get; }

        /// <summary> 出すときに使う兵力。 </summary>
        public int Cost { get; }

        /// <summary> 今すぐ出せるか。 </summary>
        public bool CanSpawn { get; }
    }
}
