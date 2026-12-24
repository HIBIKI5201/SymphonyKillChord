using System;
using KillChord.Training.Capstone.Adaptor;
using R3;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     兵力と城の体力の表示状態を持つ。
    /// </summary>
    public sealed class BattleHudViewModel : IBattleHudViewModel, IDisposable
    {
        /// <summary> 現在の兵力。 </summary>
        public ReadOnlyReactiveProperty<float> ArmyPoint => _armyPoint;

        /// <summary> 兵力ゲージの割合（0〜1）。 </summary>
        public ReadOnlyReactiveProperty<float> ArmyPointRate => _armyPointRate;

        /// <summary> プレイヤーの城の体力。 </summary>
        public ReadOnlyReactiveProperty<float> PlayerCastleHealth => _playerCastleHealth;

        /// <summary> 敵の城の体力。 </summary>
        public ReadOnlyReactiveProperty<float> EnemyCastleHealth => _enemyCastleHealth;

        /// <inheritdoc />
        public void Apply(in BattleHudDto dto)
        {
            _armyPoint.Value = dto.ArmyPoint;
            _armyPointRate.Value = dto.ArmyPointMax > 0f ? dto.ArmyPoint / dto.ArmyPointMax : 0f;
            _playerCastleHealth.Value = dto.PlayerCastleHealth;
            _enemyCastleHealth.Value = dto.EnemyCastleHealth;
        }

        /// <summary>
        ///     表示状態を破棄する。
        /// </summary>
        public void Dispose()
        {
            _armyPoint.Dispose();
            _armyPointRate.Dispose();
            _playerCastleHealth.Dispose();
            _enemyCastleHealth.Dispose();
        }

        private readonly ReactiveProperty<float> _armyPoint = new(0f);
        private readonly ReactiveProperty<float> _armyPointRate = new(0f);
        private readonly ReactiveProperty<float> _playerCastleHealth = new(0f);
        private readonly ReactiveProperty<float> _enemyCastleHealth = new(0f);
    }
}
