using System;
using KillChord.Training.Capstone.Adaptor;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     ユニットのカード1枚分の UI。押されたらユニットを出すことを要求する。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(UnitCardView))]
    public sealed class UnitCardView : MonoBehaviour
    {
        /// <summary> カードが表すユニットのID。 </summary>
        public string UnitId => _unitId;

        /// <summary>
        ///     表示と入力の受付を始める。
        /// </summary>
        /// <param name="viewModel"> 表示状態。 </param>
        /// <param name="signal"> カードが選ばれたことを伝える通知。 </param>
        public void Bind(UnitCardViewModel viewModel, IUnitSpawnSignal signal)
        {
            Unbind();
            _signal = signal ?? throw new ArgumentNullException(nameof(signal));
            _subscriptions = new CompositeDisposable();
            viewModel.Name.Subscribe(unitName => _nameText.SetText(unitName)).AddTo(_subscriptions);
            viewModel.Cost.Subscribe(cost => _costText.SetText(COST_FORMAT, cost)).AddTo(_subscriptions);
            viewModel.CanSpawn.Subscribe(canSpawn => _button.interactable = canSpawn).AddTo(_subscriptions);
            _button.onClick.AddListener(HandleClicked);
        }

        /// <summary>
        ///     表示状態の購読と入力の受付をやめる。
        /// </summary>
        public void Unbind()
        {
            _button.onClick.RemoveListener(HandleClicked);
            _subscriptions?.Dispose();
            _subscriptions = null;
            _signal = null;
        }

        private const string COST_FORMAT = "Cost {0}";

        [SerializeField, Tooltip("カードが表すユニットのID。ユニットのデータと同じ文字にする。")]
        private string _unitId;

        [SerializeField, Tooltip("カードのボタン。")]
        private Button _button;

        [SerializeField, Tooltip("ユニットの名前を出すテキスト。")]
        private TMP_Text _nameText;

        [SerializeField, Tooltip("コストを出すテキスト。")]
        private TMP_Text _costText;

        private CompositeDisposable _subscriptions;
        private IUnitSpawnSignal _signal;

        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>
        ///     カードが押されたことを処理する。
        /// </summary>
        private void HandleClicked()
        {
            UnitSpawnRequestDto dto = new(_unitId);
            _signal.Request(in dto);
        }
    }
}
