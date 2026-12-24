using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     戦闘を1フレーム分進める。兵力の回復、ミニオンの移動と攻撃、勝利の判定を行う。
    /// </summary>
    public sealed class BattleTickSystem
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="battle"> 戦闘の状態。 </param>
        /// <param name="attackUseCase"> 攻撃の処理。 </param>
        /// <param name="time"> 経過時間。 </param>
        public BattleTickSystem(BattleEntity battle, AttackUseCase attackUseCase, IBattleTimeGateway time)
        {
            _battle = battle ?? throw new ArgumentNullException(nameof(battle));
            _attackUseCase = attackUseCase ?? throw new ArgumentNullException(nameof(attackUseCase));
            _time = time ?? throw new ArgumentNullException(nameof(time));
        }

        /// <summary>
        ///     戦闘を進める。戦闘中でなければ何もしない。
        /// </summary>
        /// <param name="removedIds"> 倒れたミニオンの識別子を追加するリスト。 </param>
        public void Tick(List<CharacterId> removedIds)
        {
            if (!_battle.IsRunning)
            {
                return;
            }

            float deltaTime = _time.DeltaTime;
            _battle.PlayerArmyPoint.Recover(deltaTime);

            // IReadOnlyList の foreach は毎フレームの GC Alloc になるため、for で回す。
            for (int i = 0; i < _battle.Characters.Count; i++)
            {
                UpdateCharacter(_battle.Characters[i], deltaTime);
            }

            _battle.RemoveDeadCharacters(removedIds);

            if (_battle.IsPlayerVictory)
            {
                _battle.Finish();
            }
        }

        private readonly BattleEntity _battle;
        private readonly AttackUseCase _attackUseCase;
        private readonly IBattleTimeGateway _time;

        /// <summary>
        ///     ミニオン1体を進める。攻撃が届くなら止まって攻撃し、届かないなら近づく。
        /// </summary>
        /// <param name="character"> 対象のミニオン。 </param>
        /// <param name="deltaTime"> 経過した秒数。 </param>
        private void UpdateCharacter(CharacterEntity character, float deltaTime)
        {
            if (character.IsDead)
            {
                return;
            }

            character.AdvanceCooldown(deltaTime);
            IBattleTarget target = _battle.FindNearestOpponent(character);

            if (character.IsInAttackRange(target))
            {
                character.Stop();
                _attackUseCase.TryExecute(character, target);
                return;
            }

            character.MoveTo(target.GetClosestPoint(character.Position));
        }
    }
}
