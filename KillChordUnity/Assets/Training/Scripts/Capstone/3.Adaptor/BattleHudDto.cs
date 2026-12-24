namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     戦闘画面の兵力と城の体力を ViewModel へ渡すデータ。
    /// </summary>
    public readonly ref struct BattleHudDto
    {
        /// <summary>
        ///     受け渡す値を指定して作成する。
        /// </summary>
        /// <param name="armyPoint"> 現在の兵力。 </param>
        /// <param name="armyPointMax"> 兵力の上限。 </param>
        /// <param name="playerCastleHealth"> プレイヤーの城の体力。 </param>
        /// <param name="enemyCastleHealth"> 敵の城の体力。 </param>
        public BattleHudDto(
            float armyPoint,
            float armyPointMax,
            float playerCastleHealth,
            float enemyCastleHealth)
        {
            ArmyPoint = armyPoint;
            ArmyPointMax = armyPointMax;
            PlayerCastleHealth = playerCastleHealth;
            EnemyCastleHealth = enemyCastleHealth;
        }

        /// <summary> 現在の兵力。 </summary>
        public float ArmyPoint { get; }

        /// <summary> 兵力の上限。 </summary>
        public float ArmyPointMax { get; }

        /// <summary> プレイヤーの城の体力。 </summary>
        public float PlayerCastleHealth { get; }

        /// <summary> 敵の城の体力。 </summary>
        public float EnemyCastleHealth { get; }
    }
}
