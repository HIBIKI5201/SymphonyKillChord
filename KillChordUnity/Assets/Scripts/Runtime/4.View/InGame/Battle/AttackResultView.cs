using KillChord.Runtime.Adaptor.Persistent.Localization;
using KillChord.Runtime.View.Persistent.Localization;
using System;
using TMPro;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Battle
{
    /// <summary>
    ///     攻撃結果を表示するビュークラス。
    /// </summary>
    [AddComponentMenu("KillChord/View/Battle/AttackResultView")]
    public class AttackResultView : MonoBehaviour
    {
        /// <summary>
        ///     ViewModelを購読して攻撃結果の変化を反映するためのメソッド。
        /// </summary>
        /// <param name="viewModel"></param>
        public void Bind(AttackResultViewModel viewModel)
        {
            if (viewModel == null) throw new ArgumentNullException(nameof(viewModel));
            if (_viewModel != null)
            {
                _viewModel.OnChanged -= HandleChanged;
            }

            _viewModel = viewModel;
            _viewModel.OnChanged += HandleChanged;
        }

        private const string CRITICAL_TEXT_KEY = "ui.battle.critical";
        private const string CRITICAL_TEXT_FALLBACK = "Critical!";

        [SerializeField, Tooltip("ダメージ量を表示するテキスト。")] private TMP_Text _damageText;
        [SerializeField, Tooltip("会心かどうかを表示するテキスト。")] private TMP_Text _criticalText;

        private readonly UiCommonTextProvider _textProvider = new();
        private AttackResultViewModel _viewModel;

        /// <summary>
        ///     ViewModelから攻撃結果の変化を受け取り、UIテキストを更新するメソッド。
        /// </summary>
        /// <param name="damage"></param>
        /// <param name="isCritical"></param>
        private void HandleChanged(float damage, bool isCritical)
        {
            _damageText.text = damage.ToString();
            _criticalText.text = isCritical
                ? UiText.Get(_textProvider, CRITICAL_TEXT_KEY, CRITICAL_TEXT_FALLBACK)
                : string.Empty;
        }

        /// <summary>
        ///     テキストの参照を確認し、未設定の場合はコンポーネントを無効にする。
        /// </summary>
        private void Awake()
        {
            if (_damageText == null || _criticalText == null)
            {
                Debug.LogError($"[{nameof(AttackResultView)}] TMP_Text が未設定です。", this);
                enabled = false;
            }
        }

        /// <summary>
        ///     ViewModel の変更イベントの購読を解除する。
        /// </summary>
        private void OnDestroy()
        {
            if (_viewModel != null)
                _viewModel.OnChanged -= HandleChanged;
        }
    }
}
