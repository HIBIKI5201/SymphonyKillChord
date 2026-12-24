using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     戦闘の状態を、仕様で決まった値から組み立てる。
    /// </summary>
    public sealed class BattleFactory
    {
        /// <summary>
        ///     戦闘を作成する。
        /// </summary>
        /// <returns> 開始前の戦闘。 </returns>
        public BattleEntity Create()
        {
            CastleEntity playerCastle = CreateCastle(BattleSide.Player, -CASTLE_DISTANCE);
            CastleEntity enemyCastle = CreateCastle(BattleSide.Enemy, CASTLE_DISTANCE);
            ArmyPointEntity armyPoint = new(ARMY_POINT_MAX, ARMY_POINT_RECOVERY);
            return new BattleEntity(playerCastle, enemyCastle, armyPoint);
        }

        private const float CASTLE_DISTANCE = 7.5f;
        private const float CASTLE_SIZE = 3f;
        private const float CASTLE_HEALTH = 1000f;

        // 城の防御力は仕様に書かれていないため、最低値の1を使う。
        private const float CASTLE_DEFENCE = 1f;
        private const float ARMY_POINT_MAX = 10f;
        private const float ARMY_POINT_RECOVERY = 1f;

        /// <summary>
        ///     城を作成する。
        /// </summary>
        /// <param name="side"> 所属する陣営。 </param>
        /// <param name="z"> 縦方向の位置。 </param>
        /// <returns> 作成した城。 </returns>
        private static CastleEntity CreateCastle(BattleSide side, float z)
        {
            return new CastleEntity(
                side,
                new PositionValue(0f, z),
                CASTLE_SIZE,
                new HealthValue(CASTLE_HEALTH),
                new DefenceValue(CASTLE_DEFENCE));
        }
    }
}
