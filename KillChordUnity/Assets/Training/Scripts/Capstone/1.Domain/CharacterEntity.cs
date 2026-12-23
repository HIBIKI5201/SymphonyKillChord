using System;

namespace KillChord.Training.Capstone.Domain
{
    /// <summary>
    ///     戦場にいるミニオン1体。位置・体力・攻撃の待ち時間を持つ。
    /// </summary>
    public sealed class CharacterEntity : IBattleTarget
    {
        /// <summary>
        ///     ミニオンを作成する。
        /// </summary>
        /// <param name="id"> 識別子。 </param>
        /// <param name="side"> 所属する陣営。 </param>
        /// <param name="spec"> 能力。 </param>
        /// <param name="position"> 最初の位置。 </param>
        public CharacterEntity(CharacterId id, BattleSide side, in CharacterSpec spec, PositionValue position)
        {
            Id = id;
            Side = side;
            _spec = spec;
            _health = spec.Health;
            _position = position;
            _destination = position;
        }

        /// <summary> 識別子。 </summary>
        public CharacterId Id { get; }

        /// <inheritdoc />
        public BattleSide Side { get; }

        /// <summary> ミニオンの種類。 </summary>
        public CharacterKind Kind => _spec.Kind;

        /// <summary> 移動速度。 </summary>
        public MoveSpeedValue MoveSpeed => _spec.MoveSpeed;

        /// <summary> 攻撃の能力。 </summary>
        public AttackSpecValue Attack => _spec.Attack;

        /// <inheritdoc />
        public DefenceValue Defence => _spec.Defence;

        /// <summary> 現在の体力。 </summary>
        public HealthValue Health => _health;

        /// <summary> 現在の位置。 </summary>
        public PositionValue Position => _position;

        /// <summary> 移動先。 </summary>
        public PositionValue Destination => _destination;

        /// <summary> 移動中か。 </summary>
        public bool IsMoving => _isMoving;

        /// <inheritdoc />
        public bool IsDead => _health.IsEmpty;

        /// <summary> 今すぐ攻撃できるか。 </summary>
        public bool CanAttack => !IsDead && Attack.IsAttackable && _attackCooldown <= 0f;

        /// <inheritdoc />
        public PositionValue GetClosestPoint(PositionValue from)
        {
            return _position;
        }

        /// <summary>
        ///     対象が攻撃距離に入っているかを返す。
        /// </summary>
        /// <param name="target"> 調べる対象。 </param>
        /// <returns> 攻撃が届くならtrue。 </returns>
        public bool IsInAttackRange(IBattleTarget target)
        {
            return _position.GetDistanceTo(target.GetClosestPoint(_position)) <= Attack.AttackRange;
        }

        /// <summary>
        ///     画面上で動いた結果の位置を記録する。
        /// </summary>
        /// <param name="position"> 新しい位置。 </param>
        public void RecordPosition(PositionValue position)
        {
            _position = position;
        }

        /// <summary>
        ///     移動先を決めて動き始める。
        /// </summary>
        /// <param name="destination"> 移動先。 </param>
        public void MoveTo(PositionValue destination)
        {
            _destination = destination;
            _isMoving = true;
        }

        /// <summary>
        ///     移動をやめる。
        /// </summary>
        public void Stop()
        {
            _destination = _position;
            _isMoving = false;
        }

        /// <summary>
        ///     攻撃の待ち時間を進める。
        /// </summary>
        /// <param name="deltaTime"> 経過した秒数。 </param>
        public void AdvanceCooldown(float deltaTime)
        {
            _attackCooldown = MathF.Max(0f, _attackCooldown - deltaTime);
        }

        /// <summary>
        ///     攻撃したことを記録し、次の攻撃までの待ち時間を始める。
        /// </summary>
        public void RecordAttack()
        {
            _attackCooldown = Attack.AttackInterval;
        }

        /// <inheritdoc />
        public void TakeDamage(float damage)
        {
            _health = _health.Subtract(damage);
        }

        private readonly CharacterSpec _spec;
        private HealthValue _health;
        private PositionValue _position;
        private PositionValue _destination;
        private float _attackCooldown;
        private bool _isMoving;
    }
}
