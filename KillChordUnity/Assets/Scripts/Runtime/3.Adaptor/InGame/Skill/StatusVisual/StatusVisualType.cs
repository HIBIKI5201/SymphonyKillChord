namespace KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     スキルの効果が続いている間の表示の種類。
    ///     アセットに値を保存するため、既存の値は変えない。
    /// </summary>
    public enum StatusVisualType
    {
        /// <summary> スキル4：バリアを保持している間。 </summary>
        Barrier = 0,

        /// <summary> スキル6：与えたダメージで回復する間。 </summary>
        LifeSteal = 1,

        /// <summary> スキル7：攻撃力が上がっている間。 </summary>
        AttackPowerIncrease = 2,

        /// <summary> スキル9：範囲内の敵への会心が強くなる間。 </summary>
        CriticalField = 3,

        /// <summary> スキル10：受けるダメージが減る間。 </summary>
        DamageReduction = 4,

        /// <summary> スキル2：敵が受けるダメージが増える間。 </summary>
        DamageTakenIncrease = 5,

        /// <summary> スキル7：敵の攻撃力が下がっている間。 </summary>
        AttackPowerReduction = 6,

        /// <summary> スキル8：敵が感染している間。 </summary>
        Infection = 7,

        /// <summary> スキル4：バリアが攻撃を防いだ瞬間。 </summary>
        BarrierGuard = 8,

        /// <summary> スキル4：攻撃を受けてバリアが無くなった瞬間。 </summary>
        BarrierBreak = 9,
    }
}
