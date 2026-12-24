using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     兵力・城の体力・カードの状態を DTO に変換し、ViewModel へ渡す。
    /// </summary>
    public sealed class BattleHudPresenter
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="queryService"> 戦闘の状態の取得元。 </param>
        /// <param name="hudViewModel"> 兵力と城の体力の反映先。 </param>
        public BattleHudPresenter(BattleQueryService queryService, IBattleHudViewModel hudViewModel)
        {
            _queryService = queryService ?? throw new ArgumentNullException(nameof(queryService));
            _hudViewModel = hudViewModel ?? throw new ArgumentNullException(nameof(hudViewModel));
        }

        /// <summary>
        ///     カードの反映先を登録する。
        /// </summary>
        /// <param name="unitId"> カードが表すユニットのID。 </param>
        /// <param name="cardViewModel"> カードの反映先。 </param>
        public void RegisterCard(string unitId, IUnitCardViewModel cardViewModel)
        {
            _cards.Add(unitId, cardViewModel ?? throw new ArgumentNullException(nameof(cardViewModel)));
        }

        /// <summary>
        ///     現在の状態を ViewModel へ渡す。
        /// </summary>
        public void Present()
        {
            BattleHudDto hudDto = new(
                _queryService.ArmyPoint,
                _queryService.ArmyPointMax,
                _queryService.PlayerCastleHealth.Current,
                _queryService.EnemyCastleHealth.Current);
            _hudViewModel.Apply(in hudDto);

            // 出せるかどうかだけを渡し、見た目の切り替えは View に任せる。
            for (int i = 0; i < _queryService.Units.Count; i++)
            {
                UnitSpec unit = _queryService.Units[i];
                if (!_cards.TryGetValue(unit.Id, out IUnitCardViewModel cardViewModel))
                {
                    continue;
                }

                UnitCardDto cardDto = new(unit.Name, unit.Cost.Value, _queryService.CanSpawn(in unit));
                cardViewModel.Apply(in cardDto);
            }
        }

        private readonly BattleQueryService _queryService;
        private readonly IBattleHudViewModel _hudViewModel;
        private readonly Dictionary<string, IUnitCardViewModel> _cards = new();
    }
}
