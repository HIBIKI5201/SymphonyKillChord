namespace KillChord.Runtime.View.Persistent.Audio
{
    /// <summary>
    ///     音量管理の登録窓口を受け取る音源の共通インターフェース。
    /// </summary>
    public interface IAudioVolumeRegistrarReceiver
    {
        /// <summary>
        ///     音量管理の登録窓口を受け取る。有効な間に受け取った場合は、すぐに登録する。
        /// </summary>
        /// <param name="registrar"> 登録窓口です。 </param>
        void BindVolumeRegistrar(IAudioVolumeRegistrar registrar);
    }
}
