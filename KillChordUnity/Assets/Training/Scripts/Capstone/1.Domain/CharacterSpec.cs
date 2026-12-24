namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     ミニオン1種類分の能力。マスタデータから作り、戦闘中は変わらない。
    /// </summary>
    public readonly struct CharacterSpec
    {
        /// <summary>
        ///     能力を作成する。
        /// </summary>
        /// <param name="kind"> ミニオンの種類。 </param>
        /// <param name="health"> 体力。 </param>
        /// <param name="defence"> 防御力。 </param>
        /// <param name="moveSpeed"> 移動速度。 </param>
        /// <param name="attack"> 攻撃の能力。 </param>
        public CharacterSpec(
            CharacterKind kind,
            HealthValue health,
            DefenceValue defence,
            MoveSpeedValue moveSpeed,
            AttackSpecValue attack)
        {
            Kind = kind;
            Health = health;
            Defence = defence;
            MoveSpeed = moveSpeed;
            Attack = attack;
        }

        /// <summary> ミニオンの種類。 </summary>
        public CharacterKind Kind { get; }

        /// <summary> 体力。 </summary>
        public HealthValue Health { get; }

        /// <summary> 防御力。 </summary>
        public DefenceValue Defence { get; }

        /// <summary> 移動速度。 </summary>
        public MoveSpeedValue MoveSpeed { get; }

        /// <summary> 攻撃の能力。 </summary>
        public AttackSpecValue Attack { get; }
    }
}
