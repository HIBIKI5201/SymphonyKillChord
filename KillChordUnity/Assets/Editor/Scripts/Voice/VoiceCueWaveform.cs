namespace KillChord.Editor.Voice
{
    /// <summary>
    ///     CRI Atom Craft のCueと、Cueが使う波形ファイル1つの組。
    /// </summary>
    internal readonly struct VoiceCueWaveform
    {
        /// <summary>
        ///     Cue名と波形ファイルを指定して生成する。
        /// </summary>
        /// <param name="cueName"> Cue名。 </param>
        /// <param name="waveFilePath"> 波形ファイルの絶対パス。 </param>
        public VoiceCueWaveform(string cueName, string waveFilePath)
        {
            CueName = cueName;
            WaveFilePath = waveFilePath;
        }

        /// <summary> Cue名。 </summary>
        public string CueName { get; }

        /// <summary> 波形ファイルの絶対パス。 </summary>
        public string WaveFilePath { get; }
    }
}
