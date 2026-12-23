using KillChord.Runtime.Adaptor.InGame.UI;
using LitMotion;
using LitMotion.Extensions;
using R3;
using SymphonyFramework.Attribute;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KillChord.Runtime.View.InGame.UI
{
    /// <summary>
    ///     HPバーHUDのViewクラス。
    /// </summary>
    [AddComponentMenu("KillChord/View/UI/HealthHudView")]
    public class HealthHudView : MonoBehaviour
    {
        /// <summary>
        ///     依存関係構築、及びReactivePropertyの購読。
        /// </summary>
        /// <param name="vm"></param>
        public void Bind(IHealthHudViewModel vm)
        {
            if (vm == null) throw new ArgumentNullException(nameof(vm), "HP HUDのViewModelがNULL。");
            _vm = vm;
            _vm.CurrentHealth.Subscribe(UpdateCurrentHealthText).RegisterTo(destroyCancellationToken);
            _vm.MaxHealth.Subscribe(UpdateMaxHealthText).RegisterTo(destroyCancellationToken);
            _vm.HealthRatio.Subscribe(PlayHealthBarMotion).RegisterTo(destroyCancellationToken);
        }

        /// <summary>
        ///     UI の参照が設定されているかを確認する。
        /// </summary>
        private void Awake()
        {
            if (_healthBarImage == null
                || _healthBarImageRed == null
                || _currentHealthText == null
                || _maxHealthText == null)
            {
                Debug.LogError($"[{nameof(HealthHudView)}] UIの参照が失っています。", this);
            }
        }

        /// <summary>
        ///     再生中のアニメーションを停止する。
        ///     シーンのアンロード後もモーションが動き続け、破棄済みのImageを触らないようにする。
        /// </summary>
        private void OnDestroy()
        {
            _healthBarDamageMotion.TryCancel();
        }

        [SerializeField, Tooltip("HP バーの Image。")] private Image _healthBarImage;
        [SerializeField, Tooltip("減った HP を遅れて示す赤いバーの Image。")] private Image _healthBarImageRed;
        [SerializeField, Tooltip("現在 HP を表示するテキスト。")] private TextMeshProUGUI _currentHealthText;
        [SerializeField, Tooltip("最大 HP を表示するテキスト。")] private TextMeshProUGUI _maxHealthText;

        [Header("アニメーション関連")]
        [SerializeField, Tooltip("HP変化分の反映アニメーションの長さ（秒）")]
        private float _healthBarTransitionDur = 0.5f;
        [SerializeField, Tooltip("HP変化後アニメーション開始までの間隔（秒）")]
        private float _animationStartDelay = 0.5f;
        [SerializeField, Tooltip("赤いバーが緑のバーに追いつくときのイージング。")]
        private Ease _healthBarEase = Ease.OutExpo;

#if UNITY_EDITOR
        [Header("デバッグ用")]
        [SerializeField, Tooltip("デバッグ用のキー操作を有効にするか。")]
        private bool _debugFlg = false;
        [DisplayText("ZキーでHPゲージ減少、Xキーで満タン")]
        [SerializeField, Tooltip("デバッグ操作で1回に減らす HP の割合。")]
        private float _decreasePercent = 0.2f;
#endif

        private IHealthHudViewModel _vm;

        // MotionHandleのキャッシュ。ダメージが連続発生する場合に制御用
        private MotionHandle _healthBarDamageMotion;

        /// <summary>
        ///     現在HPのテキストを更新する。
        /// </summary>
        /// <param name="currentHealth"> 現在HP。 </param>
        private void UpdateCurrentHealthText(float currentHealth)
        {
            if (_currentHealthText == null) { return; }

            // 端数を切り上げて整数表示にする。
            _currentHealthText.SetText("{0}", Mathf.CeilToInt(currentHealth));
        }

        /// <summary>
        ///     最大HPのテキストを更新する。
        /// </summary>
        /// <param name="maxHealth"> 最大HP。 </param>
        private void UpdateMaxHealthText(float maxHealth)
        {
            if (_maxHealthText == null) { return; }

            _maxHealthText.SetText("{0}", Mathf.CeilToInt(maxHealth));
        }

        /// <summary>
        ///     HPの割合をバーへ反映し、赤いバーが遅れて追いつくアニメーションを再生する。
        /// </summary>
        /// <param name="healthRatio"> 最大HPに対する現在HPの割合。 </param>
        private void PlayHealthBarMotion(float healthRatio)
        {
            if (_healthBarImage == null || _healthBarImageRed == null) { return; }

            // 緑ゲージ即減少
            _healthBarImage.fillAmount = healthRatio;

            // 赤ゲージが追いつく
            // 連続ダメージの場合、再生中のアニメーションを停止し、新たにアニメーションを開始する
            PlayRedBarCatchUpMotion();
        }

        /// <summary>
        ///     赤いバーを緑のバーの位置まで遅れて縮めるアニメーションを再生する。
        /// </summary>
        private void PlayRedBarCatchUpMotion()
        {
            _healthBarDamageMotion.TryCancel();
            _healthBarDamageMotion = LMotion.Create(_healthBarImageRed.fillAmount, _healthBarImage.fillAmount, _healthBarTransitionDur)
                .WithDelay(_animationStartDelay)
                .WithEase(_healthBarEase)
                .BindToFillAmount(_healthBarImageRed);
        }

#if UNITY_EDITOR
        /// <summary>
        ///     デバッグ操作が有効な場合、キー入力で HP ゲージを増減させる。
        /// </summary>
        private void Update()
        {
            if (!_debugFlg) return;
            if (Keyboard.current == null) return;
            if (Keyboard.current.zKey.wasPressedThisFrame)
            {
                _healthBarImage.fillAmount = _healthBarImage.fillAmount < _decreasePercent ? 0f : _healthBarImage.fillAmount - _decreasePercent;
                PlayRedBarCatchUpMotion();
            }
            else if (Keyboard.current.xKey.wasPressedThisFrame)
            {
                _healthBarImage.fillAmount = 1f;
                _healthBarImageRed.fillAmount = 1f;
            }
        }
#endif
    }
}
