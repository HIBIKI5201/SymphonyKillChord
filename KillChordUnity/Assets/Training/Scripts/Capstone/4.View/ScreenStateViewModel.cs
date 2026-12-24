using System;
using KillChord.Training.Capstone.Adaptor;
using R3;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     表示する画面の状態を持つ。
    /// </summary>
    public sealed class ScreenStateViewModel : IScreenStateViewModel, IDisposable
    {
        /// <summary> 表示する画面。 </summary>
        public ReadOnlyReactiveProperty<ScreenKind> Current => _current;

        /// <inheritdoc />
        public void Apply(in ScreenStateDto dto)
        {
            _current.Value = dto.Current;
        }

        /// <summary>
        ///     表示状態を破棄する。
        /// </summary>
        public void Dispose()
        {
            _current.Dispose();
        }

        private readonly ReactiveProperty<ScreenKind> _current = new(ScreenKind.Title);
    }
}
