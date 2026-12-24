namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     画面上で動いたミニオンの位置を伝えるデータ。
    /// </summary>
    public readonly ref struct CharacterPositionDto
    {
        /// <summary>
        ///     受け渡す値を指定して作成する。
        /// </summary>
        /// <param name="characterId"> ミニオンの識別番号。 </param>
        /// <param name="x"> 横方向の位置。 </param>
        /// <param name="z"> 縦方向の位置。 </param>
        public CharacterPositionDto(int characterId, float x, float z)
        {
            CharacterId = characterId;
            X = x;
            Z = z;
        }

        /// <summary> ミニオンの識別番号。 </summary>
        public int CharacterId { get; }

        /// <summary> 横方向の位置。 </summary>
        public float X { get; }

        /// <summary> 縦方向の位置。 </summary>
        public float Z { get; }
    }
}
