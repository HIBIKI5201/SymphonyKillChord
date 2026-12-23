using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     タイトル・戦闘・勝利の画面の進行を調停する。
    /// </summary>
    public sealed class BattleScreenCoordinator : IDisposable
    {
        /// <summary>
        ///     必要な依存を受け取り、画面の切り替えの受け取りを始める。
        /// </summary>
        /// <param name="signal"> 画面を切り替える操作の通知。 </param>
        /// <param name="viewModel"> 表示する画面の反映先。 </param>
        /// <param name="gameFlowController"> 戦闘の開始を受け持つ Controller。 </param>
        /// <param name="hudPresenter"> 戦闘画面の Presenter。 </param>
        /// <param name="registry"> ミニオンの対応表。 </param>
        /// <param name="lifecycle"> ミニオンの表示の破棄。 </param>
        /// <param name="tickSystem"> 戦闘を進めるクラス。 </param>
        /// <param name="queryService"> 戦闘の状態の取得元。 </param>
        public BattleScreenCoordinator(
            IScreenTransitionSignal signal,
            IScreenStateViewModel viewModel,
            GameFlowController gameFlowController,
            BattleHudPresenter hudPresenter,
            CharacterRegistry registry,
            ICharacterLifecycle lifecycle,
            BattleTickSystem tickSystem,
            BattleQueryService queryService)
        {
            _signal = signal ?? throw new ArgumentNullException(nameof(signal));
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            _gameFlowController = gameFlowController ?? throw new ArgumentNullException(nameof(gameFlowController));
            _hudPresenter = hudPresenter ?? throw new ArgumentNullException(nameof(hudPresenter));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
            _tickSystem = tickSystem ?? throw new ArgumentNullException(nameof(tickSystem));
            _queryService = queryService ?? throw new ArgumentNullException(nameof(queryService));
            _signal.OnRequested += HandleRequested;
        }

        /// <summary>
        ///     タイトル画面を表示する。
        /// </summary>
        public void ShowTitle()
        {
            ChangeScreen(ScreenKind.Title);
            _hudPresenter.Present();
        }

        /// <summary>
        ///     戦闘画面を1フレーム分進める。ほかの画面では何もしない。
        /// </summary>
        public void Tick()
        {
            if (_state.Current != ScreenKind.InGame)
            {
                return;
            }

            _removedBuffer.Clear();
            _tickSystem.Tick(_removedBuffer);

            foreach (CharacterId id in _removedBuffer)
            {
                _lifecycle.Remove(id);
            }

            _registry.PresentAll();
            _hudPresenter.Present();

            if (_queryService.IsPlayerVictory)
            {
                ChangeScreen(ScreenKind.Victory);
            }
        }

        /// <summary>
        ///     通知の受け取りをやめる。
        /// </summary>
        public void Dispose()
        {
            _signal.OnRequested -= HandleRequested;
        }

        private readonly IScreenTransitionSignal _signal;
        private readonly IScreenStateViewModel _viewModel;
        private readonly GameFlowController _gameFlowController;
        private readonly BattleHudPresenter _hudPresenter;
        private readonly CharacterRegistry _registry;
        private readonly ICharacterLifecycle _lifecycle;
        private readonly BattleTickSystem _tickSystem;
        private readonly BattleQueryService _queryService;
        private readonly BattleScreenState _state = new();
        private readonly List<CharacterId> _removedBuffer = new();

        /// <summary>
        ///     画面を切り替える操作を処理する。
        /// </summary>
        /// <param name="dto"> 次に表示する画面。 </param>
        private void HandleRequested(in ScreenTransitionRequestDto dto)
        {
            if (dto.Next == ScreenKind.InGame)
            {
                _gameFlowController.StartBattle();
            }

            ChangeScreen(dto.Next);
        }

        /// <summary>
        ///     表示する画面を変えて、ViewModel へ渡す。
        /// </summary>
        /// <param name="next"> 次の画面。 </param>
        private void ChangeScreen(ScreenKind next)
        {
            _state.ChangeTo(next);
            ScreenStateDto dto = new(next);
            _viewModel.Apply(in dto);
        }
    }
}
