namespace KillChord.Runtime.Domain.InGame.Battle
{
    /// <summary>
    ///     攻撃段階のコンテキストを表す構造体。
    /// </summary>
    public readonly ref struct AttackStepContext
    {
        /// <summary>
        ///     攻撃段階のコンテキストを初期化するコンストラクタ。
        ///     値を直接指定して初期化するためのコンストラクタ。
        /// </summary>
        /// <param name="attackDefinition"></param>
        /// <param name="attacker"></param>
        /// <param name="defender"></param>
        /// <param name="isCriticalForced"> クリティカルヒットが強制されているかどうか </param>
        /// <param name="criticalDamageMultiplierOverride"> この攻撃特有のクリティカルダメージ倍率のオーバーライド </param>
        /// <param name="applyWeaponDamageMultiplier"> 武器のダメージ倍率を適用するかどうか </param>
        /// <param name="applyJustDamageMultiplier"> ジャスト入力時のダメージ倍率を適用するかどうか </param>
        public AttackStepContext(
            AttackDefinition attackDefinition,
            IAttacker attacker, IDefender defender,
            bool isJustHit = false,
            Damage baseDamage = default,
            bool isOutOfRange = false,
            bool isCriticalForced = false,
            float? criticalDamageMultiplierOverride = null,
            bool applyWeaponDamageMultiplier = true,
            bool applyJustDamageMultiplier = true)
        {
            _attackDefinition = attackDefinition;
            _baseDamage = baseDamage;
            _damage = _baseDamage;
            _criticalCount = 0;
            _attacker = attacker;
            _defender = defender;
            _isJustHit = isJustHit;
            _isOutOfRange = isOutOfRange;
            _isCriticalForced = isCriticalForced;
            _criticalDamageMultiplierOverride = criticalDamageMultiplierOverride;
            _applyWeaponDamageMultiplier = applyWeaponDamageMultiplier;
            _applyJustDamageMultiplier = applyJustDamageMultiplier;
        }

        /// <summary>
        ///     攻撃段階のコンテキストを初期化するコンストラクタ。
        ///     同じ攻撃段階の前のコンテキストから値を抽出して初期化するためのコンストラクタ。
        /// </summary>
        /// <param name="damage"></param>
        /// <param name="criticalCount"></param>
        /// <param name="attackStepContext"></param>
        public AttackStepContext(Damage damage, int criticalCount, in AttackStepContext attackStepContext)
        {
            _attackDefinition = attackStepContext._attackDefinition;
            _damage = damage;
            _criticalCount = criticalCount;
            _attacker = attackStepContext._attacker;
            _defender = attackStepContext._defender;
            _isJustHit = attackStepContext._isJustHit;
            _baseDamage = attackStepContext._baseDamage;
            _isOutOfRange = attackStepContext._isOutOfRange;
            _isCriticalForced = attackStepContext._isCriticalForced;
            _criticalDamageMultiplierOverride = attackStepContext._criticalDamageMultiplierOverride;
            _applyWeaponDamageMultiplier = attackStepContext._applyWeaponDamageMultiplier;
            _applyJustDamageMultiplier = attackStepContext._applyJustDamageMultiplier;
        }

        /// <summary> 攻撃定義を取得する。 </summary>
        public AttackDefinition AttackDefinition => _attackDefinition;

        /// <summary> 攻撃力補正前の基礎ダメージ。 </summary>
        public Damage BaseDamage => _baseDamage;

        /// <summary> ダメージ量を取得する。 </summary>
        public Damage Damage => _damage;

        /// <summary> クリティカルヒットの回数を取得する。 </summary>
        public int CriticalCount => _criticalCount;

        /// <summary> 攻撃者を取得する。 </summary>
        public IAttacker Attacker => _attacker;

        /// <summary> 防御者を取得する。 </summary>
        public IDefender Defender => _defender;

        /// <summary> リズムゲームのジャストタイミングで攻撃がヒットしたかを取得する。</summary>
        public bool IsJustHit => _isJustHit;

        /// <summary> 攻撃対象が射程外にいるかを取得する。 </summary>
        public bool IsOutOfRange => _isOutOfRange;

        /// <summary> クリティカルヒットが強制されているかを取得する。 </summary>
        public bool IsCriticalForced => _isCriticalForced;

        /// <summary> この攻撃特有のクリティカルダメージ倍率のオーバーライドを取得する。 </summary>
        public float? CriticalDamageMultiplierOverride => _criticalDamageMultiplierOverride;

        /// <summary> 武器のダメージ倍率を適用するかを取得する。 </summary>
        public bool IsWeaponDamageMultiplierApplied => _applyWeaponDamageMultiplier;

        /// <summary> ジャスト入力時のダメージ倍率を適用するかを取得する。 </summary>
        public bool IsJustDamageMultiplierApplied => _applyJustDamageMultiplier;

        private readonly AttackDefinition _attackDefinition;
        private readonly Damage _damage;
        private readonly Damage _baseDamage;
        private readonly int _criticalCount;
        private readonly IAttacker _attacker;
        private readonly IDefender _defender;
        private readonly bool _isJustHit;
        private readonly bool _isOutOfRange;
        private readonly bool _isCriticalForced;
        private readonly float? _criticalDamageMultiplierOverride;
        private readonly bool _applyWeaponDamageMultiplier;
        private readonly bool _applyJustDamageMultiplier;
    }
}
