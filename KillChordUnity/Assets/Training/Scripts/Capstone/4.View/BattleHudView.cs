using System.Collections.Generic;
using R3;
using TMPro;
using UnityEngine;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     戦闘画面の UI。兵力のゲージと数値を表示し、カードを持つ。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(BattleHudView))]
    public sealed class BattleHudView : MonoBehaviour
    {
        /// <summary> 並べているカード。 </summary>
        public IReadOnlyList<UnitCardView> Cards => _cards;

        /// <summary>
        ///     表示を始める。
        /// </summary>
        /// <param name="viewModel"> 表示状態。 </param>
        public void Bind(BattleHudViewModel viewModel)
        {
            Unbind();
            _subscriptions = new CompositeDisposable();
            viewModel.ArmyPoint.Subscribe(ShowArmyPoint).AddTo(_subscriptions);
            viewModel.ArmyPointRate.Subscribe(ShowArmyPointRate).AddTo(_subscriptions);
        }

        /// <summary>
        ///     表示状態の購読をやめる。
        /// </summary>
        public void Unbind()
        {
            _subscriptions?.Dispose();
            _subscriptions = null;
        }

        private const string ARMY_POINT_FORMAT = "{0}";

        [SerializeField, Tooltip("兵力の数値を出すテキスト。")]
        private TMP_Text _armyPointText;

        [SerializeField, Tooltip("兵力ゲージの中身。左端を基準に横方向へ伸び縮みさせる。")]
        private RectTransform _armyPointGauge;

        [SerializeField, Tooltip("並べるカード。")]
        private UnitCardView[] _cards;

        private CompositeDisposable _subscriptions;

        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>
        ///     兵力の数値を表示する。
        /// </summary>
        /// <param name="armyPoint"> 現在の兵力。 </param>
        private void ShowArmyPoint(float armyPoint)
        {
            // 使える分だけを見せるため、小数は切り捨てる。
            _armyPointText.SetText(ARMY_POINT_FORMAT, Mathf.Floor(armyPoint));
        }

        /// <summary>
        ///     兵力のゲージを表示する。
        /// </summary>
        /// <param name="rate"> ゲージの割合（0〜1）。 </param>
        private void ShowArmyPointRate(float rate)
        {
            _armyPointGauge.localScale = new Vector3(rate, 1f, 1f);
        }
    }
}
