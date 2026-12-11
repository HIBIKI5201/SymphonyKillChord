namespace KillChord.Runtime.InfraStructure.Repository
{
    /// <summary>
    ///     アセットから作った検索用のキャッシュを持つリポジトリ。
    ///     エディタではPlayモードの開始時などに外から破棄し、アセットの編集を反映する。
    /// </summary>
    public interface IRepositoryCache
    {
        /// <summary>
        ///     検索用のキャッシュを破棄する。次の検索で作り直す。
        /// </summary>
        void InvalidateCache();
    }
}
