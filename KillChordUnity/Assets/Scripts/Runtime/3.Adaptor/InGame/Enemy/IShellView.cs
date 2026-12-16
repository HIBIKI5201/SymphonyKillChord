namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     敵攻撃の砲弾のViewインタフェース。
    /// </summary>
    public interface IShellView
    {
        /// <summary>
        ///     砲弾爆発時処理。
        /// </summary>
        public void Detonate();
        /// <summary>
        ///     爆発時プレイヤーに命中したか確認する。
        /// </summary>
        /// <returns></returns>
        public bool FindDamageTarget();
        /// <summary> 攻撃目標が爆発範囲を出た時刻（秒）。一度も範囲に入っていなければnull。 </summary>
        public float? TargetExitTime { get; }
        /// <summary>
        ///     着弾予告デカールの変化開始タイミングで再生するSEを鳴らす。
        /// </summary>
        public void PlayAreaWarning();
        /// <summary>
        ///     着弾予告SE（２段階目）を鳴らす。
        /// </summary>
        public void PlayAreaWarningSecond();
    }
}
