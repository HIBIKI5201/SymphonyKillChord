namespace KillChord.Runtime.Adaptor.InGame.Player
{
    /// <summary>
    ///     ジャスト攻撃・ジャスト回避の足元の演出の再生指示を受け取るViewModelインターフェース。
    /// </summary>
    public interface IJustActionEffectViewModel
    {
        /// <summary>
        ///     ジャスト攻撃の音波リングを出す。
        /// </summary>
        void PlayJustAttack();

        /// <summary>
        ///     ジャスト回避の音波リングと、回避の軌道に残る光の粒を出す。
        /// </summary>
        void PlayJustDodge();
    }
}
