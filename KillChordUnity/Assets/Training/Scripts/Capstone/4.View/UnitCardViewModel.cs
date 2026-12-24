using System;
using KillChord.Training.Capstone.Adaptor;
using R3;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     カード1枚分の表示状態を持つ。
    /// </summary>
    public sealed class UnitCardViewModel : IUnitCardViewModel, IDisposable
    {
        /// <summary> ユニットの名前。 </summary>
        public ReadOnlyReactiveProperty<string> Name => _name;

        /// <summary> 出すときに使う兵力。 </summary>
        public ReadOnlyReactiveProperty<int> Cost => _cost;

        /// <summary> 今すぐ出せるか。 </summary>
        public ReadOnlyReactiveProperty<bool> CanSpawn => _canSpawn;

        /// <inheritdoc />
        public void Apply(in UnitCardDto dto)
        {
            _name.Value = dto.Name;
            _cost.Value = dto.Cost;
            _canSpawn.Value = dto.CanSpawn;
        }

        /// <summary>
        ///     表示状態を破棄する。
        /// </summary>
        public void Dispose()
        {
            _name.Dispose();
            _cost.Dispose();
            _canSpawn.Dispose();
        }

        private readonly ReactiveProperty<string> _name = new(string.Empty);
        private readonly ReactiveProperty<int> _cost = new(0);
        private readonly ReactiveProperty<bool> _canSpawn = new(false);
    }
}
