namespace KillChord.Runtime.View.Persistent.Voice
{
    /// <summary>
    ///     ある時点でのVoiceの再生状況。
    /// </summary>
    public readonly struct VoicePlaybackSnapshot
    {
        /// <summary>
        ///     再生状況を指定して生成する。
        /// </summary>
        /// <param name="playbackId"> 再生ごとに変わる識別子。 </param>
        /// <param name="cueName"> 再生中のCue名。 </param>
        /// <param name="waveSampleCount"> 再生中の波形の総サンプル数。まだ取得できない場合は0。 </param>
        /// <param name="playedSeconds"> 再生済みの時間（秒）。 </param>
        public VoicePlaybackSnapshot(uint playbackId, string cueName, long waveSampleCount, double playedSeconds)
        {
            PlaybackId = playbackId;
            CueName = cueName;
            WaveSampleCount = waveSampleCount;
            PlayedSeconds = playedSeconds;
        }

        /// <summary> 再生ごとに変わる識別子。 </summary>
        public uint PlaybackId { get; }

        /// <summary> 再生中のCue名。 </summary>
        public string CueName { get; }

        /// <summary> 再生中の波形の総サンプル数。まだ取得できない場合は0。 </summary>
        public long WaveSampleCount { get; }

        /// <summary> 再生済みの時間（秒）。ポーズ中は進まない。 </summary>
        public double PlayedSeconds { get; }
    }
}
