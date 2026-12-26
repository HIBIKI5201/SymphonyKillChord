namespace KillChord.Editor.Voice
{
    /// <summary>
    ///     口の形を作る3つのシェイプの重み（0〜1）。
    /// </summary>
    internal readonly struct MouthShapeWeights
    {
        /// <summary>
        ///     シェイプごとの重みを指定して生成する。
        /// </summary>
        /// <param name="a"> 「あ」の口の重み。 </param>
        /// <param name="i"> 「い」の口の重み。 </param>
        /// <param name="teeth"> 歯の開きの重み。 </param>
        public MouthShapeWeights(float a, float i, float teeth)
        {
            A = a;
            I = i;
            Teeth = teeth;
        }

        /// <summary> 「あ」の口の重み。 </summary>
        public float A { get; }

        /// <summary> 「い」の口の重み。 </summary>
        public float I { get; }

        /// <summary> 歯の開きの重み。 </summary>
        public float Teeth { get; }

        /// <summary>
        ///     重みを足し合わせる。
        /// </summary>
        public static MouthShapeWeights operator +(MouthShapeWeights left, MouthShapeWeights right)
        {
            return new MouthShapeWeights(left.A + right.A, left.I + right.I, left.Teeth + right.Teeth);
        }

        /// <summary>
        ///     重みを一律に掛ける。
        /// </summary>
        public static MouthShapeWeights operator *(MouthShapeWeights weights, float scale)
        {
            return new MouthShapeWeights(weights.A * scale, weights.I * scale, weights.Teeth * scale);
        }
    }
}
