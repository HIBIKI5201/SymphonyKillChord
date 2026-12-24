namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     ミニオン1体の移動の指示を ViewModel へ渡すデータ。
    /// </summary>
    public readonly ref struct CharacterViewDto
    {
        /// <summary>
        ///     受け渡す値を指定して作成する。
        /// </summary>
        /// <param name="destinationX"> 移動先の横方向の位置。 </param>
        /// <param name="destinationZ"> 移動先の縦方向の位置。 </param>
        /// <param name="moveSpeed"> 移動速度。 </param>
        /// <param name="isMoving"> 移動中か。 </param>
        public CharacterViewDto(float destinationX, float destinationZ, float moveSpeed, bool isMoving)
        {
            DestinationX = destinationX;
            DestinationZ = destinationZ;
            MoveSpeed = moveSpeed;
            IsMoving = isMoving;
        }

        /// <summary> 移動先の横方向の位置。 </summary>
        public float DestinationX { get; }

        /// <summary> 移動先の縦方向の位置。 </summary>
        public float DestinationZ { get; }

        /// <summary> 移動速度。 </summary>
        public float MoveSpeed { get; }

        /// <summary> 移動中か。 </summary>
        public bool IsMoving { get; }
    }
}
