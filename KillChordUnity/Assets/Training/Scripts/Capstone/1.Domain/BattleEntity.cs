using System;
using System.Collections.Generic;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     1回の戦闘の状態。両陣営の城、プレイヤーの兵力、戦場のミニオンをまとめて持つ。
    /// </summary>
    public sealed class BattleEntity
    {
        /// <summary>
        ///     戦闘を作成する。
        /// </summary>
        /// <param name="playerCastle"> プレイヤーの城。 </param>
        /// <param name="enemyCastle"> 敵の城。 </param>
        /// <param name="playerArmyPoint"> プレイヤーの兵力。 </param>
        public BattleEntity(CastleEntity playerCastle, CastleEntity enemyCastle, ArmyPointEntity playerArmyPoint)
        {
            PlayerCastle = playerCastle ?? throw new ArgumentNullException(nameof(playerCastle));
            EnemyCastle = enemyCastle ?? throw new ArgumentNullException(nameof(enemyCastle));
            PlayerArmyPoint = playerArmyPoint ?? throw new ArgumentNullException(nameof(playerArmyPoint));
        }

        /// <summary> プレイヤーの城。 </summary>
        public CastleEntity PlayerCastle { get; }

        /// <summary> 敵の城。 </summary>
        public CastleEntity EnemyCastle { get; }

        /// <summary> プレイヤーの兵力。 </summary>
        public ArmyPointEntity PlayerArmyPoint { get; }

        /// <summary> 戦場にいるミニオン。 </summary>
        public IReadOnlyList<CharacterEntity> Characters => _characters;

        /// <summary> 戦闘中か。 </summary>
        public bool IsRunning => _isRunning;

        /// <summary> プレイヤーが勝ったか。 </summary>
        public bool IsPlayerVictory => EnemyCastle.IsDead;

        /// <summary>
        ///     すべてを最初の状態に戻して戦闘を始める。
        /// </summary>
        public void Start()
        {
            _characters.Clear();
            PlayerCastle.Restore();
            EnemyCastle.Restore();
            PlayerArmyPoint.Reset();
            _isRunning = true;
        }

        /// <summary>
        ///     戦闘を終える。
        /// </summary>
        public void Finish()
        {
            _isRunning = false;
        }

        /// <summary>
        ///     ミニオンを戦場に加える。
        /// </summary>
        /// <param name="character"> 加えるミニオン。 </param>
        public void AddCharacter(CharacterEntity character)
        {
            _characters.Add(character ?? throw new ArgumentNullException(nameof(character)));
        }

        /// <summary>
        ///     識別子からミニオンを探す。
        /// </summary>
        /// <param name="id"> 識別子。 </param>
        /// <param name="character"> 見つかったミニオン。 </param>
        /// <returns> 見つかったならtrue。 </returns>
        public bool TryGetCharacter(CharacterId id, out CharacterEntity character)
        {
            foreach (CharacterEntity candidate in _characters)
            {
                if (candidate.Id.Equals(id))
                {
                    character = candidate;
                    return true;
                }
            }

            character = null;
            return false;
        }

        /// <summary>
        ///     倒れたミニオンを戦場から取り除く。
        /// </summary>
        /// <param name="removedIds"> 取り除いたミニオンの識別子を追加するリスト。 </param>
        public void RemoveDeadCharacters(List<CharacterId> removedIds)
        {
            for (int i = _characters.Count - 1; i >= 0; i--)
            {
                if (!_characters[i].IsDead)
                {
                    continue;
                }

                removedIds.Add(_characters[i].Id);
                _characters.RemoveAt(i);
            }
        }

        /// <summary>
        ///     最も近い他陣営の相手（ミニオンまたは城）を返す。
        /// </summary>
        /// <param name="attacker"> 基準のミニオン。 </param>
        /// <returns> 最も近い相手。 </returns>
        public IBattleTarget FindNearestOpponent(CharacterEntity attacker)
        {
            IBattleTarget nearest = attacker.Side == BattleSide.Player ? EnemyCastle : PlayerCastle;
            float nearestDistance = GetDistance(attacker, nearest);

            foreach (CharacterEntity candidate in _characters)
            {
                if (candidate.Side == attacker.Side || candidate.IsDead)
                {
                    continue;
                }

                float distance = GetDistance(attacker, candidate);
                if (distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private readonly List<CharacterEntity> _characters = new();
        private bool _isRunning;

        /// <summary>
        ///     ミニオンから対象の表面までの距離を返す。
        /// </summary>
        /// <param name="attacker"> 基準のミニオン。 </param>
        /// <param name="target"> 対象。 </param>
        /// <returns> 距離（メートル）。 </returns>
        private static float GetDistance(CharacterEntity attacker, IBattleTarget target)
        {
            return attacker.Position.GetDistanceTo(target.GetClosestPoint(attacker.Position));
        }
    }
}
