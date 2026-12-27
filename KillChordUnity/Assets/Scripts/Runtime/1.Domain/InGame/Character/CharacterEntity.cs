using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using System;

namespace KillChord.Runtime.Domain.InGame.Character
{
    /// <summary>
    ///     キャラクターの基本的な情報を保持するクラス。
    /// </summary>
    public class CharacterEntity : IAttacker, IDefender, IBarrierHolder
    {
        /// <summary>
        ///     コンストラクタ。
        /// </summary>
        /// <param name="name"></param>
        /// <param name="health"></param>
        /// <param name="combatSpec"></param>
        /// <param name="criticalChance"> 会心率。武器ではなくキャラクターが持つ。 </param>
        public CharacterEntity(CharacterName name,
            HealthEntity health,
            CharacterCombatSpec combatSpec,
            Damage baseDamage,
            IStatusEffectSystem statusEffectSystem,
            CriticalChance criticalChance = default
        )
        {
            if (health is null)
                throw new ArgumentNullException(nameof(health));
            if (combatSpec is null)
                throw new ArgumentNullException(nameof(combatSpec));

            _name = name;
            _health = health;
            _combatSpec = combatSpec;
            _attackIntervalEntity = new AttackIntervalEntity();
            _baseDamage = baseDamage;
            _statusEffectSystem = statusEffectSystem ?? throw new ArgumentNullException(nameof(statusEffectSystem));
            _criticalChance = criticalChance;
        }

        /// <summary>
        ///     HPに変化があった時に発火するイベント。<br/>
        ///     引数は、現在HP、最大HP、変化量（ダメージは負、回復は正）
        /// </summary>
        public event Action<float, float, float> OnHealthChanged;

        /// <summary>
        ///     被弾によってHPが実際に減ったときに発火するイベント。<br/>
        ///     HP消費（<see cref="ConsumeHealth"/>）や回復では発火しない。引数は実際に減ったHP。
        /// </summary>
        public event Action<Damage> OnDamageTaken;

        /// <summary> キャラクター死亡時に発火するイベント。 </summary>
        public event Action<CharacterEntity> OnDied;

        /// <summary> 回避成功時に発火するイベント。 </summary>
        public event Action<Damage> OnDamageAvoided;

        /// <inheritdoc />
        public event Action<float> OnBarrierChanged;

        /// <summary> キャラクター名を取得する。 </summary>
        public CharacterName Name => _name;

        /// <summary> キャラクター固有のIDを取得する。 </summary>
        public Guid Id { get; } = Guid.NewGuid();

        /// <summary> コンバットスペックを取得する。 </summary>
        public CharacterCombatSpec CombatSpec => _combatSpec;

        /// <summary> 現在のHPを取得する。 </summary>
        public Health CurrentHealth => _health.CurrentHealth;

        /// <summary> 最大HPを取得する。 </summary>
        public Health MaxHealth => _health.MaxHealth;

        /// <summary> 死亡しているかどうかを取得する。 </summary>
        public bool IsDead => CurrentHealth.Value <= 0f;

        /// <summary> 無敵状態かどうかを示すプロパティ。 </summary>
        public bool IsInvincible => _isInvincible;

        /// <summary> 攻撃の硬直状態を管理するエンティティを取得する。 </summary>
        public AttackIntervalEntity AttackIntervalEntity => _attackIntervalEntity;
        /// <summary> キャラクターの基本攻撃のダメージを取得する。 </summary>
        public Damage BaseDamage => _baseDamage;

        /// <summary> 状態効果システムを取得する。 </summary>
        public IStatusEffectSystem StatusEffectSystem => _statusEffectSystem;

        /// <summary> キャラクターの会心率を取得する。 </summary>
        public CriticalChance CriticalChance => _criticalChance;

        /// <inheritdoc />
        public bool IsDamageable => !IsDead && !IsInvincible;

        /// <inheritdoc />
        public float CurrentBarrier => _barrierEntity.CurrentValue;

        /// <summary>
        ///     基礎ダメージを変更する。
        /// </summary>
        public void ChangeBaseDamage(Damage newDamage)
        {
            _baseDamage = newDamage;
        }

        /// <inheritdoc />
        public Damage TakeDamage(Damage damage)
        {
            if (IsDead)
            {
                return default;
            }

            if (_isInvincible)
            {
                AvoidDamage(damage);
                return default;
            }

            float prevHealthValue = CurrentHealth.Value;
            float nextHealthValue = Math.Max(0, CurrentHealth.Value - damage.Value);

            Health nextHealth = new Health(nextHealthValue);
            _health.ChangeHealth(nextHealth);

            float amountChanged = CurrentHealth.Value - prevHealthValue;
            OnHealthChanged?.Invoke(CurrentHealth.Value, MaxHealth.Value, amountChanged);

            if (amountChanged < 0f)
            {
                OnDamageTaken?.Invoke(new Damage(-amountChanged));
            }

            if (CurrentHealth.Value <= 0f && !_isDeadNotified)
            {
                _isDeadNotified = true;
                OnDied?.Invoke(this);
            }

            // 実際のダメージ量を返す（回避や無敵状態でダメージが減少する場合があるため）
            return new Damage(prevHealthValue - CurrentHealth.Value);
        }

        /// <summary>
        ///     攻撃を避けたことを通知する。死亡している場合は通知しない。
        /// </summary>
        /// <param name="damage"> 避けた攻撃のダメージ。 </param>
        public void AvoidDamage(Damage damage)
        {
            if (IsDead)
            {
                return;
            }

            OnDamageAvoided?.Invoke(damage);
        }

        /// <summary>
        ///     HPを回復する処理。
        /// </summary>
        /// <param name="healAmount"></param>
        public void Heal(Health healAmount)
        {
            float prevHealthValue = CurrentHealth.Value;
            Health nextHealth = new Health(CurrentHealth.Value + healAmount.Value);
            _health.ChangeHealth(nextHealth);
            float amountChanged = _health.CurrentHealth.Value - prevHealthValue;
            OnHealthChanged?.Invoke(_health.CurrentHealth.Value, _health.MaxHealth.Value, amountChanged);
        }

        /// <summary>
        ///     HPを消費する処理。死亡しないように指定した最低HPを残す。
        ///     バリア等を考慮せず、直接HPを消費する。
        /// </summary>
        /// <param name="healthCost"> 消費するHPの量。 </param>
        /// <param name="minimumHealth"> 消費後に残す最低HP。省略時は1。 </param>
        /// <returns> 実際に消費されたHPの量。 </returns>
        public Health ConsumeHealth(Health healthCost, float minimumHealth = 1f)
        {
            if (!float.IsFinite(minimumHealth) || minimumHealth <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumHealth));
            }

            if (IsDead || healthCost.Value <= 0f)
            {
                return default;
            }

            // 消費可能なHPを計算する
            float maxConsumableHealth = Math.Max(CurrentHealth.Value - minimumHealth, 0f);
            // 実際に消費するHPを計算する
            float consumableHealth = Math.Min(maxConsumableHealth, healthCost.Value);

            if (consumableHealth <= 0f)
            {
                return default;
            }

            float prevHealthValue = CurrentHealth.Value;
            Health nextHealth = new Health(CurrentHealth.Value - consumableHealth);

            _health.ChangeHealth(nextHealth);
            float amountChanged = _health.CurrentHealth.Value - prevHealthValue;
            OnHealthChanged?.Invoke(CurrentHealth.Value, MaxHealth.Value, amountChanged);

            return new Health(consumableHealth);
        }

        /// <summary>
        ///     無敵状態を設定する。
        /// </summary>
        /// <param name="isInvincible"></param>
        public void SetInvincible(bool isInvincible)
        {
            _isInvincible = isInvincible;
        }

        /// <summary>
        ///     再初期化処理。
        /// </summary>
        public void Reset()
        {
            _health.ChangeHealth(new Health(_health.MaxHealth.Value));

            _statusEffectSystem.Clear();
            ClearBarrier();

            _isDeadNotified = false;
            _isInvincible = false;
        }

        /// <inheritdoc />
        public void AddBarrier(float amount)
        {
            // バリアの上限は最大HPと同じ量にする。
            float previousBarrier = CurrentBarrier;
            _barrierEntity.Add(amount, _health.MaxHealth.Value);
            NotifyBarrierChanged(previousBarrier);
        }

        /// <inheritdoc />
        public Damage AbsorbBarrier(Damage damage, out Damage absorbedDamage)
        {
            float previousBarrier = CurrentBarrier;
            Damage remainingDamage = _barrierEntity.Absorb(
                damage,
                out absorbedDamage);
            NotifyBarrierChanged(previousBarrier);
            return remainingDamage;
        }

        /// <inheritdoc />
        public void ClearBarrier()
        {
            float previousBarrier = CurrentBarrier;
            _barrierEntity.Clear();
            NotifyBarrierChanged(previousBarrier);
        }

        private readonly BarrierEntity _barrierEntity = new();
        private CharacterName _name;
        private HealthEntity _health;
        private CharacterCombatSpec _combatSpec;
        private AttackIntervalEntity _attackIntervalEntity;
        private bool _isDeadNotified;
        private bool _isInvincible;
        private Damage _baseDamage;
        private IStatusEffectSystem _statusEffectSystem;
        private CriticalChance _criticalChance;

        /// <summary>
        ///     バリア量が前の値から変わっていれば通知する。
        /// </summary>
        /// <param name="previousBarrier"> 変化前のバリア量。 </param>
        private void NotifyBarrierChanged(float previousBarrier)
        {
            if (previousBarrier == CurrentBarrier)
            {
                return;
            }

            OnBarrierChanged?.Invoke(CurrentBarrier);
        }
    }
}
