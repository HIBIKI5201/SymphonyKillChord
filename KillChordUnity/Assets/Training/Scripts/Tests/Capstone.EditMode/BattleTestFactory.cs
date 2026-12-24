using System.Collections.Generic;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Tests.EditMode
{
    /// <summary>
    ///     テストで使う戦闘と、決まった値を返す依存を作る。
    /// </summary>
    internal static class BattleTestFactory
    {
        /// <summary> テストで使うユニットのID。 </summary>
        public const string UNIT_ID = "FighterSquad";

        /// <summary>
        ///     仕様どおりの歩兵の能力を作る。
        /// </summary>
        /// <returns> 歩兵の能力。 </returns>
        public static CharacterSpec CreateFighterSpec()
        {
            return new CharacterSpec(
                CharacterKind.Fighter,
                new HealthValue(100f),
                new DefenceValue(20f),
                new MoveSpeedValue(5f),
                new AttackSpecValue(20f, 2f, 2f, 20f, 2f));
        }

        /// <summary>
        ///     歩兵を1体作る。
        /// </summary>
        /// <param name="side"> 所属する陣営。 </param>
        /// <param name="position"> 位置。 </param>
        /// <param name="id"> 識別番号。 </param>
        /// <returns> 作成した歩兵。 </returns>
        public static CharacterEntity CreateFighter(BattleSide side, PositionValue position, int id = 1)
        {
            CharacterSpec spec = CreateFighterSpec();
            return new CharacterEntity(new CharacterId(id), side, in spec, position);
        }

        /// <summary>
        ///     決まった乱数を返す。
        /// </summary>
        internal sealed class FixedRandomGateway : IRandomGateway
        {
            /// <summary>
            ///     返す値を決める。
            /// </summary>
            /// <param name="value"> 返す値。 </param>
            public FixedRandomGateway(float value)
            {
                _value = value;
            }

            /// <inheritdoc />
            public float GetValue()
            {
                return _value;
            }

            private readonly float _value;
        }

        /// <summary>
        ///     決まった経過時間を返す。
        /// </summary>
        internal sealed class FixedTimeGateway : IBattleTimeGateway
        {
            /// <summary>
            ///     返す値を決める。
            /// </summary>
            /// <param name="deltaTime"> 経過した秒数。 </param>
            public FixedTimeGateway(float deltaTime)
            {
                DeltaTime = deltaTime;
            }

            /// <inheritdoc />
            public float DeltaTime { get; }
        }

        /// <summary>
        ///     歩兵分隊だけを返すマスタデータ。
        /// </summary>
        internal sealed class FakeMasterRepository : IUnitMasterRepository, ICharacterMasterRepository
        {
            /// <inheritdoc />
            public IReadOnlyList<UnitSpec> Units { get; } = new[]
            {
                new UnitSpec(
                    UNIT_ID,
                    "Fighter Squad",
                    new UnitCostValue(2),
                    new[] { new UnitMemberSpec(CharacterKind.Fighter, 5) }),
            };

            /// <inheritdoc />
            public bool TryGet(string unitId, out UnitSpec unit)
            {
                unit = Units[0];
                return unitId == UNIT_ID;
            }

            /// <inheritdoc />
            public bool TryGet(CharacterKind kind, out CharacterSpec spec)
            {
                spec = CreateFighterSpec();
                return kind == CharacterKind.Fighter;
            }
        }
    }
}
