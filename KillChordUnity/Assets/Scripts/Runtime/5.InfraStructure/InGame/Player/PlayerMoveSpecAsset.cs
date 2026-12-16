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
        /// <summary> 回避で攻撃範囲を出てから、その攻撃が来るまでをジャスト回避と認める猶予時間。 </summary>
        public JustDodgeGraceTime JustDodgeGraceTime => new JustDodgeGraceTime(_justDodgeGraceSeconds);

        /// <summary>
        ///     ScriptableObjectからドメインパラメータへ変換する。回避クールダウンは拍数で持つため、BPMから秒へ直す。
        /// </summary>
        /// <param name="bpm"> 戦闘のBPM。0以下の場合は回避クールダウンを0秒にする。 </param>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> ドメインパラメータ。 </returns>
        public PlayerMoveSpec ToDomain(double bpm, float attackRecoveryBeatsOverride = 0f)
        {
            float secondsPerBeat = bpm > 0d ? (float)(MusicConstants.SECONDS_PER_MINUTE / bpm) : 0f;
            return new PlayerMoveSpec(
                new MoveSpeed(_moveSpeed),
                new AttackRotationSpeed(_attackRotationSpeed),
                new DodgeSpeed(_dodgeSpeed),
                new DodgeDuration(_dodgeDuration),
                new DodgeCooldown(_dodgeCooldownBeats * secondsPerBeat),
                new AttackCooldown(_attackCooldown),
                new AttackRecoveryBeats(ResolveAttackRecoveryBeats(attackRecoveryBeatsOverride)));
        }

        /// <summary>
        ///     スキルの攻撃硬直に掛ける倍率を求める。裏世界で通常攻撃の攻撃硬直を変えたときだけ、同じ割合でスキルの硬直も変える。
        /// </summary>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> スキルの攻撃硬直に掛ける倍率。変えない場合は1。 </returns>
        public float GetSkillRecoveryBeatsRate(float attackRecoveryBeatsOverride)
        {
            return _attackRecoveryBeats > 0f
                ? ResolveAttackRecoveryBeats(attackRecoveryBeatsOverride) / _attackRecoveryBeats
                : 1f;
        }

        /// <summary>
        ///     攻撃硬直に対する移動硬直の倍率を求める。攻撃硬直のあと、この倍率の長さになるまで移動できない。
        /// </summary>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <param name="moveRecoveryBeatsOverride"> 裏世界で決めた移動硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> 攻撃硬直に対する移動硬直の倍率。1未満にはしない。 </returns>
        public float GetMoveRecoveryRate(float attackRecoveryBeatsOverride, float moveRecoveryBeatsOverride)
        {
            float attackRecoveryBeats = ResolveAttackRecoveryBeats(attackRecoveryBeatsOverride);
            float moveRecoveryBeats = moveRecoveryBeatsOverride > 0f ? moveRecoveryBeatsOverride : _moveRecoveryBeats;
            return attackRecoveryBeats > 0f
                ? Mathf.Max(1f, moveRecoveryBeats / attackRecoveryBeats)
                : 1f;
        }

        /// <summary> 通常攻撃の攻撃硬直の既定値（拍数）。 </summary>
        private const float DEFAULT_ATTACK_RECOVERY_BEATS = 0.25f;

        /// <summary> 通常攻撃の移動硬直の既定値（拍数）。 </summary>
        private const float DEFAULT_MOVE_RECOVERY_BEATS = 0.5f;

        /// <summary> 回避クールダウンの既定値（拍数）。 </summary>
        private const float DEFAULT_DODGE_COOLDOWN_BEATS = 1f;

        /// <summary> ジャスト回避の猶予時間の既定値（秒）。 </summary>
        private const float DEFAULT_JUST_DODGE_GRACE_SECONDS = 0.2f;

        [SerializeField, Tooltip("通常移動速度。回避を立ち回りの中心にするため、抑えめにする。")]
        private float _moveSpeed;
        [SerializeField,Tooltip("攻撃した際の回転速度")] 
        private float _attackRotationSpeed;

        [Space]
        [SerializeField, Tooltip("回避移動速度。")]
        private float _dodgeSpeed;

        [SerializeField, Tooltip("回避継続時間。")]
        private float _dodgeDuration;

        [SerializeField, Min(0f), Tooltip("回避クールダウン（拍数）。BPMが変わっても拍に合わせる。")]
        private float _dodgeCooldownBeats = DEFAULT_DODGE_COOLDOWN_BEATS;

        [SerializeField, Min(0f), Tooltip("ジャスト回避の猶予時間（秒）。回避で攻撃範囲の外へ出てから、この時間以内にその攻撃が来ればジャスト回避にする。大きくするほど早めの回避でも成立する。0なら範囲の外へ出た回避は対象にしない。")]
        private float _justDodgeGraceSeconds = DEFAULT_JUST_DODGE_GRACE_SECONDS;

        [SerializeField, Tooltip("回避の後に攻撃できない時間（拍数）。")]
        private float _attackCooldown;

        [SerializeField, Min(0f), Tooltip("通常攻撃の攻撃硬直（拍数）。この間は移動・攻撃できない。BPMが変わっても拍に合わせる。")]
        private float _attackRecoveryBeats = DEFAULT_ATTACK_RECOVERY_BEATS;

        [SerializeField, Min(0f), Tooltip("通常攻撃の移動硬直（拍数）。攻撃してからこの間は移動できない。攻撃硬直より短い場合は攻撃硬直と同じ。")]
        private float _moveRecoveryBeats = DEFAULT_MOVE_RECOVERY_BEATS;

        /// <summary>
        ///     使う攻撃硬直（拍数）を決める。
        /// </summary>
        /// <param name="attackRecoveryBeatsOverride"> 裏世界で決めた攻撃硬直（拍数）。0以下ならアセットの値を使う。 </param>
        /// <returns> 使う攻撃硬直（拍数）。 </returns>
        private float ResolveAttackRecoveryBeats(float attackRecoveryBeatsOverride)
        {
            return attackRecoveryBeatsOverride > 0f ? attackRecoveryBeatsOverride : _attackRecoveryBeats;
        }
    }
}
