using KillChord.Training.Capstone.Domain;
using UnityEngine;

namespace KillChord.Training.Capstone.Infrastructure
{
    /// <summary>
    ///     ミニオン1種類分のマスタデータ。
    /// </summary>
    [CreateAssetMenu(
        fileName = nameof(CharacterMasterAsset),
        menuName = "KillChord/Training/Capstone/" + nameof(CharacterMasterAsset))]
    public sealed class CharacterMasterAsset : ScriptableObject
    {
        /// <summary> ミニオンの種類。 </summary>
        public CharacterKind Kind => _kind;

        /// <summary>
        ///     Domain 層の能力に変換する。
        /// </summary>
        /// <returns> ミニオンの能力。 </returns>
        public CharacterSpec ToSpec()
        {
            return new CharacterSpec(
                _kind,
                new HealthValue(_health),
                new DefenceValue(_defence),
                new MoveSpeedValue(_moveSpeed),
                new AttackSpecValue(_attackPower, _attackRange, _attackSpeed, _criticalChance, _criticalDamage));
        }

        [SerializeField, Tooltip("ミニオンの種類。")]
        private CharacterKind _kind;

        [SerializeField, Min(1f), Tooltip("体力。")]
        private float _health = 1f;

        [SerializeField, Min(1f), Tooltip("防御力。大きいほど受けるダメージが減る。")]
        private float _defence = 1f;

        [SerializeField, Min(1f), Tooltip("移動速度（メートル毎秒）。")]
        private float _moveSpeed = 1f;

        [SerializeField, Min(0f), Tooltip("攻撃力。")]
        private float _attackPower;

        [SerializeField, Min(0f), Tooltip("攻撃距離（メートル）。")]
        private float _attackRange;

        [SerializeField, Min(0f), Tooltip("1秒間の攻撃回数。")]
        private float _attackSpeed;

        [SerializeField, Range(0f, 100f), Tooltip("クリティカル率（%）。")]
        private float _criticalChance;

        [SerializeField, Min(1f), Tooltip("クリティカル倍率。")]
        private float _criticalDamage = 1f;
    }
}
