using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Player;
using KillChord.Runtime.Utility.Constant;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.InGame.Player
{
    /// <summary>
    ///     プレイヤー移動と回避の設定値を保持するScriptableObject。
    /// </summary>
    [CreateAssetMenu(fileName = nameof(PlayerMoveSpecAsset), menuName = "KillChord/InGame/PlayerMoveSpecAsset")]
    public sealed class PlayerMoveSpecAsset : ScriptableObject
    {
        /// <summary>
        ///     試遊の案で、スキルの攻撃硬直に掛ける倍率を求める。通常攻撃の攻撃硬直を既定値から調整値へ変えた割合と同じにする。
        /// </summary>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> スキルの攻撃硬直に掛ける倍率。 </returns>
        public float GetTunedRecoveryBeatsRate(float attackRecoveryBeatsOverride)
        {
            return _attackRecoveryBeats > 0f
                ? ResolveTunedAttackRecoveryBeats(attackRecoveryBeatsOverride) / _attackRecoveryBeats
                : 1f;
        }

        /// <summary>
        ///     試遊の案で、攻撃硬直に対する移動硬直の倍率を求める。攻撃硬直のあと、この倍率の長さになるまで移動できない。
        /// </summary>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <param name="moveRecoveryBeatsOverride"> 裏世界で決めた移動硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> 攻撃硬直に対する移動硬直の倍率。 </returns>
        public float GetTunedMoveRecoveryRate(float attackRecoveryBeatsOverride, float moveRecoveryBeatsOverride)
        {
            float attackRecoveryBeats = ResolveTunedAttackRecoveryBeats(attackRecoveryBeatsOverride);
            float moveRecoveryBeats = moveRecoveryBeatsOverride > 0f ? moveRecoveryBeatsOverride : _tunedMoveRecoveryBeats;
            return attackRecoveryBeats > 0f
                ? Mathf.Max(1f, moveRecoveryBeats / attackRecoveryBeats)
                : 1f;
        }

        /// <summary> 通常攻撃の攻撃硬直の既定値（拍数）。 </summary>
        private const float DEFAULT_ATTACK_RECOVERY_BEATS = 0.25f;

        [SerializeField, Tooltip("通常移動速度。")]
        private float _moveSpeed;
        [SerializeField,Tooltip("攻撃した際の回転速度")] 
        private float _attackRotationSpeed;

        [Space]
        [SerializeField, Tooltip("回避移動速度。")]
        private float _dodgeSpeed;

        [SerializeField, Tooltip("回避継続時間。")]
        private float _dodgeDuration;

        [SerializeField, Tooltip("回避クールダウン時間。")]
        private float _dodgeCooldown;

        [SerializeField, Tooltip("回避の後に攻撃できない時間（拍数）。")]
        private float _attackCooldown;

        [SerializeField, Min(0f), Tooltip("通常攻撃の攻撃硬直（拍数）。この間は移動・攻撃できない。BPMが変わっても拍に合わせる。")]
        private float _attackRecoveryBeats = DEFAULT_ATTACK_RECOVERY_BEATS;

        [Header("試遊の案：移動・回避・硬直の調整（ゲージ注視の改善案）")]
        [SerializeField, Range(0f, 1f), Tooltip("通常移動速度に掛ける倍率。下げて、回避を立ち回りの中心にする。")]
        private float _tunedMoveSpeedRate = 0.7f;

        [SerializeField, Min(0f), Tooltip("回避クールダウン（拍数）。議事録の案は4拍子の1拍。")]
        private float _tunedDodgeCooldownBeats = 1f;

        [SerializeField, Min(0f), Tooltip("通常攻撃の攻撃硬直（拍数）。この間は次の攻撃ができない。スキルの攻撃硬直も同じ割合で変える。")]
        private float _tunedAttackRecoveryBeats = 0.35f;

        [SerializeField, Min(0f), Tooltip("通常攻撃の移動硬直（拍数）。攻撃してからこの間は移動できない。攻撃硬直より短い場合は攻撃硬直と同じ。")]
        private float _tunedMoveRecoveryBeats = 0.5f;

        /// <summary> ScriptableObjectからドメインパラメータへ変換する。 </summary>
        public PlayerMoveSpec ToDomain()
            => new PlayerMoveSpec(
                new MoveSpeed(_moveSpeed),
                new AttackRotationSpeed(_attackRotationSpeed),
                new DodgeSpeed(_dodgeSpeed),
                new DodgeDuration(_dodgeDuration),
                new DodgeCooldown(_dodgeCooldown),
                new AttackCooldown(_attackCooldown),
                new AttackRecoveryBeats(_attackRecoveryBeats)
            );

        /// <summary>
        ///     試遊の案（移動・回避・硬直の調整）の値で、ドメインパラメータへ変換する。
        ///     回避クールダウンは拍数で持つため、BPMから秒へ直す。
        /// </summary>
        /// <param name="bpm"> 戦闘のBPM。 </param>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> 調整した値のドメインパラメータ。 </returns>
        public PlayerMoveSpec ToTunedDomain(double bpm, float attackRecoveryBeatsOverride)
        {
            float secondsPerBeat = bpm > 0d ? (float)(MusicConstants.SECONDS_PER_MINUTE / bpm) : 0f;
            return new PlayerMoveSpec(
                new MoveSpeed(_moveSpeed * _tunedMoveSpeedRate),
                new AttackRotationSpeed(_attackRotationSpeed),
                new DodgeSpeed(_dodgeSpeed),
                new DodgeDuration(_dodgeDuration),
                new DodgeCooldown(bpm > 0d ? _tunedDodgeCooldownBeats * secondsPerBeat : _dodgeCooldown),
                new AttackCooldown(_attackCooldown),
                new AttackRecoveryBeats(ResolveTunedAttackRecoveryBeats(attackRecoveryBeatsOverride)));
        }

        /// <summary>
        ///     試遊の案で使う攻撃硬直（拍数）を決める。
        /// </summary>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> 使う攻撃硬直（拍数）。 </returns>
        private float ResolveTunedAttackRecoveryBeats(float attackRecoveryBeatsOverride)
        {
            return attackRecoveryBeatsOverride > 0f ? attackRecoveryBeatsOverride : _tunedAttackRecoveryBeats;
        }
    }
}

