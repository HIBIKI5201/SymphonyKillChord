namespace KillChord.Runtime.Adaptor.InGame.PostEffect
{
    /// <summary>
    ///     リズムガイドの全画面演出の再生指示を受け取るViewModelインターフェース。
    /// </summary>
    public interface IRhythmGuidePostEffectViewModel
    {
        /// <summary>
        ///     全画面演出を一度だけ再生する。
        /// </summary>
        /// <param name="dto"> 反映する表示データ。 </param>
        void Play(in RhythmGuidePostEffectDto dto);

        /// <summary>
        ///     ジャスト回避の全画面演出（ジャスト攻撃の金と対になる蒼白〜シアンのエッジ発光）を一度だけ再生する。
        /// </summary>
        void PlayJustDodge();
    }
}
