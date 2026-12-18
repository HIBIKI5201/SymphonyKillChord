namespace KillChord.Runtime.Adaptor.OutGame.SkillTree
{
    /// <summary>
    ///     スキルノードのViewModel。
    /// </summary>
    public interface ISkillNodeViewModel
    {
        /// <summary>
        ///     スキルノードを未開放にする。
        /// </summary>
        public void SetUnlocked();
        /// <summary>
        ///     スキルノードを未解放にする。
        /// </summary>
        public void SetLocked();
        /// <summary>
        ///     スキルノードを選択中にする。
        /// </summary>
        public void SetSelected();
        /// <summary>
        ///     スキルノードを未選択にする。
        /// </summary>
        public void SetUnSelected();
        /// <summary>
        ///     体験版などの範囲制限によるロック表示を切り替える。
        /// </summary>
        /// <param name="isDemoLocked"> ロック表示にする場合はtrue。 </param>
        public void SetDemoLocked(bool isDemoLocked);
    }
}
