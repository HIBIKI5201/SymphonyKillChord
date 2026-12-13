using KillChord.Runtime.Adaptor.InGame.Music;
using System;

namespace KillChord.Runtime.View.InGame.Music
{
    /// <summary>
    ///     メトロノーム型のリズムUIのViewを毎フレーム更新するViewModelです。
    /// </summary>
    public sealed class RhythmClockViewModel : IDisposable
    {
        /// <summary>
        ///     ViewとPresenterを指定して生成し、Viewの更新を購読します。
        /// </summary>
        /// <param name="view"> メトロノーム型のリズムUIのViewです。 </param>
        /// <param name="presenter"> 時計型のリズムUIの表示内容を作るPresenterです。 </param>
        public RhythmClockViewModel(RhythmMetronomeView view, RhythmClockPresenter presenter)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            _view.OnUpdate += Update;
        }

        /// <summary>
        ///     Viewの更新の購読を解除します。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            if (_view != null)
            {
                _view.OnUpdate -= Update;
            }
        }

        private readonly RhythmMetronomeView _view;
        private readonly RhythmClockPresenter _presenter;
        private bool _isDisposed;

        /// <summary> 今のフレームの表示内容をViewへ反映します。 </summary>
        private void Update()
        {
            RhythmClockDto dto = _presenter.CreateDto();
            _view.Render(dto);
        }
    }
}
