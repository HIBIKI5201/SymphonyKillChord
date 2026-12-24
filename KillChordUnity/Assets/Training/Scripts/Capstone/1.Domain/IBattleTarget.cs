namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     攻撃の対象になるもの（ミニオンと城）の共通の契約。
    /// </summary>
    public interface IBattleTarget
    {
        /// <summary> 所属する陣営。 </summary>
        public BattleSide Side { get; }

        /// <summary> 防御力。 </summary>
        public DefenceValue Defence { get; }

        /// <summary> 体力が無くなっているか。 </summary>
        public bool IsDead { get; }

        /// <summary>
        ///     指定した位置から見て最も近い、対象の表面の位置を返す。
        /// </summary>
        /// <param name="from"> 基準の位置。 </param>
        /// <returns> 最も近い位置。 </returns>
        public PositionValue GetClosestPoint(PositionValue from);

        /// <summary>
        ///     ダメージを受けて体力を減らす。
        /// </summary>
        /// <param name="damage"> ダメージ。 </param>
        public void TakeDamage(float damage);
    }
}
