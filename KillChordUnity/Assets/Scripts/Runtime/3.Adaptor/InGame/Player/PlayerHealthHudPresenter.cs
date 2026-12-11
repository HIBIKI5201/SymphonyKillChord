using KillChord.Runtime.Adaptor.InGame.UI;
using KillChord.Runtime.Domain.InGame.Battle;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Player
{
    /// <summary>
    ///     プレイヤーのHPをHUDに反映するPresenter。
    /// </summary>
    public class PlayerHealthHudPresenter : IHealthHudPresenter
    {
        /// <summary>
        ///     プレイヤーのエンティティと HP 表示の ViewModel を指定して生成する。
        /// </summary>
        public PlayerHealthHudPresenter(IDefender entity, IHealthHudViewModel healthHudViewModel)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity), "プレイヤーEntityがNULL。");
            if (healthHudViewModel == null) throw new ArgumentNullException(nameof(healthHudViewModel), "プレイヤーHPのViewModelがNULL。");
            _entity = entity;
            _healthHudViewModel = healthHudViewModel;

            _entity.OnHealthChanged += UpdateHealthHud;
            _isActive = true;
        }

        /// <summary>
        ///     被弾時に発火。
        ///     ViewでのSE再生用。
        /// </summary>
        public event Action OnDamaged;

        /// <summary>
        ///     HP 変化イベントの購読を解除する。
        /// </summary>
        public void Dispose()
        {
            // 状態も合わせて戻し、破棄後に Activate しても二重購読にならないようにする。
            Deactivate();
        }

        /// <summary>
        ///     有効化処理。
        /// </summary>
        public void Activate()
        {
            if (_isActive) return;
            _entity.OnHealthChanged += UpdateHealthHud;
            _isActive = true;
        }

        /// <summary>
        ///     無効化処理。
        /// </summary>
        public void Deactivate()
        {
            if (!_isActive) return;
            _entity.OnHealthChanged -= UpdateHealthHud;
            _isActive = false;
        }

        /// <summary>
        ///     HP HUDを更新する処理。
        /// </summary>
        /// <param name="currentHealth">現在HP</param>
        /// <param name="maxHealth">最大HP</param>
        /// <param name="amountChanged">HPの変化量</param>
        public void UpdateHealthHud(float currentHealth, float maxHealth, float amountChanged)
        {
            // TODO amountChangedを使ってダメージ表示など
            _healthHudViewModel.UpdateHealth(new HealthHudDTO(currentHealth, maxHealth));


            if (amountChanged < 0f)
            {
                OnDamaged?.Invoke();
            }
        }

        private IDefender _entity;
        private IHealthHudViewModel _healthHudViewModel;
        private bool _isActive;
    }
}
