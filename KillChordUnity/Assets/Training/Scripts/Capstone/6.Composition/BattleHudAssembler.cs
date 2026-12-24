using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Adaptor;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.View;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     戦闘画面の UI（兵力・カード・城の体力）を組み立てる。
    /// </summary>
    public sealed class BattleHudAssembler : IDisposable
    {
        /// <summary>
        ///     組み立てに使うものを受け取る。
        /// </summary>
        /// <param name="hudView"> 戦闘画面の UI。 </param>
        /// <param name="playerCastleView"> プレイヤーの城の表示。 </param>
        /// <param name="enemyCastleView"> 敵の城の表示。 </param>
        public BattleHudAssembler(BattleHudView hudView, CastleView playerCastleView, CastleView enemyCastleView)
        {
            _hudView = hudView;
            _playerCastleView = playerCastleView;
            _enemyCastleView = enemyCastleView;
        }

        /// <summary>
        ///     ViewModel と Presenter を作り、UI とつなぐ。
        /// </summary>
        /// <param name="queryService"> 戦闘の状態の取得元。 </param>
        /// <param name="spawnSignal"> カードが選ばれたことを伝える通知。 </param>
        /// <returns> 戦闘画面の Presenter。 </returns>
        public BattleHudPresenter Build(BattleQueryService queryService, IUnitSpawnSignal spawnSignal)
        {
            _hudViewModel = new BattleHudViewModel();
            BattleHudPresenter presenter = new(queryService, _hudViewModel);
            _hudView.Bind(_hudViewModel);
            _playerCastleView.Bind(_hudViewModel.PlayerCastleHealth);
            _enemyCastleView.Bind(_hudViewModel.EnemyCastleHealth);

            foreach (UnitCardView cardView in _hudView.Cards)
            {
                UnitCardViewModel cardViewModel = new();
                _cardViewModels.Add(cardViewModel);
                cardView.Bind(cardViewModel, spawnSignal);
                presenter.RegisterCard(cardView.UnitId, cardViewModel);
            }

            return presenter;
        }

        /// <summary>
        ///     作成した ViewModel を破棄する。
        /// </summary>
        public void Dispose()
        {
            foreach (UnitCardViewModel cardViewModel in _cardViewModels)
            {
                cardViewModel.Dispose();
            }

            _cardViewModels.Clear();
            _hudViewModel?.Dispose();
            _hudViewModel = null;
        }

        private readonly BattleHudView _hudView;
        private readonly CastleView _playerCastleView;
        private readonly CastleView _enemyCastleView;
        private readonly List<UnitCardViewModel> _cardViewModels = new();
        private BattleHudViewModel _hudViewModel;
    }
}
