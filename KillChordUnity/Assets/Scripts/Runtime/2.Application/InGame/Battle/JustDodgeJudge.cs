using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using System;

namespace KillChord.Runtime.Application.InGame.Battle
{
    /// <summary>
    ///     回避で攻撃範囲の外へ出て攻撃が外れたときに、ジャスト回避とするかを判定する。
    ///     範囲の中にいるまま無敵で避けた場合は、<see cref="CharacterEntity.TakeDamage"/> が判定する。
    /// </summary>
    public sealed class JustDodgeJudge
    {
        /// <summary>
        ///     判定の対象と猶予時間を指定して生成する。
        /// </summary>
        /// <param name="target"> 回避するキャラクター。 </param>
        /// <param name="graceTime"> 範囲を出てから攻撃が来るまでの猶予時間。 </param>
        /// <param name="timeProvider"> 現在の時刻（秒）を返す関数。 </param>
        public JustDodgeJudge(CharacterEntity target, JustDodgeGraceTime graceTime, Func<float> timeProvider)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
            _graceTime = graceTime;
        }

        /// <summary>
        ///     回避の開始を記録する。
        /// </summary>
        public void RecordDodgeStarted()
        {
            _dodgeStartTime = _timeProvider.Invoke();
            _dodgeEndTime = float.PositiveInfinity;
        }

        /// <summary>
        ///     回避の終了を記録する。
        /// </summary>
        public void RecordDodgeEnded()
        {
            _dodgeEndTime = _timeProvider.Invoke();
        }

        /// <summary>
        ///     外れた攻撃がジャスト回避にあたるかを判定し、あたる場合は回避の成功を通知する。
        /// </summary>
        /// <param name="damage"> 避けた攻撃のダメージ。 </param>
        /// <param name="rangeExitTime"> 対象が攻撃範囲を出た時刻（秒）。範囲に入っていなかった場合はnull。 </param>
        /// <returns> ジャスト回避にした場合はtrue。 </returns>
        public bool TryNotifyJustDodge(Damage damage, float? rangeExitTime)
        {
            if (_graceTime.Value <= 0f || !rangeExitTime.HasValue)
            {
                return false;
            }

            // 歩いて範囲を出た場合は対象にしない。
            float exitTime = rangeExitTime.Value;
            if (exitTime < _dodgeStartTime || exitTime > _dodgeEndTime + EXIT_SAMPLING_TOLERANCE_SECONDS)
            {
                return false;
            }

            // 早く避けすぎた場合は対象にしない。
            if (_timeProvider.Invoke() - exitTime > _graceTime.Value)
            {
                return false;
            }

            _target.AvoidDamage(damage);
            return true;
        }

        /// <summary> 範囲を出たことに気付くのがフレーム単位で遅れる分の許容（秒）。 </summary>
        private const float EXIT_SAMPLING_TOLERANCE_SECONDS = 0.05f;

        private readonly CharacterEntity _target;
        private readonly JustDodgeGraceTime _graceTime;
        private readonly Func<float> _timeProvider;
        private float _dodgeStartTime = float.PositiveInfinity;
        private float _dodgeEndTime = float.NegativeInfinity;
    }
}
