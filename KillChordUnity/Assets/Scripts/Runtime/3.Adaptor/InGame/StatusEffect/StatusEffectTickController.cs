using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Domain.InGame.Character;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Adaptor.InGame.StatusEffect
{
    /// <summary>
    ///     戦闘の経過時間を受け取り、プレイヤーと出現中の敵の状態効果を進めるController。
    /// </summary>
    public sealed class StatusEffectTickController
    {
        /// <summary>
        ///     進める対象を受け取って初期化する。
        /// </summary>
        /// <param name="playerEntity"> プレイヤーのEntityです。 </param>
        /// <param name="targetEntityRegistry"> 出現中の敵の登録簿です。 </param>
        public StatusEffectTickController(CharacterEntity playerEntity, TargetEntityRegistry targetEntityRegistry)
        {
            _playerEntity = playerEntity ?? throw new ArgumentNullException(nameof(playerEntity));
            _targetEntityRegistry = targetEntityRegistry ?? throw new ArgumentNullException(nameof(targetEntityRegistry));
        }

        /// <summary>
        ///     経過時間の分だけ状態効果を進め、期限が切れた効果を取り除かせる。
        /// </summary>
        /// <param name="deltaTime"> 経過時間です。 </param>
        public void Tick(float deltaTime)
        {
            _playerEntity.StatusEffectSystem.Tick(deltaTime);

            _targetEntityRegistry.CopyEntitiesTo(_enemyEntities);
            for (int i = 0; i < _enemyEntities.Count; i++)
            {
                _enemyEntities[i].StatusEffectSystem.Tick(deltaTime);
            }
        }

        private readonly CharacterEntity _playerEntity;
        private readonly TargetEntityRegistry _targetEntityRegistry;
        private readonly List<CharacterEntity> _enemyEntities = new();
    }
}
