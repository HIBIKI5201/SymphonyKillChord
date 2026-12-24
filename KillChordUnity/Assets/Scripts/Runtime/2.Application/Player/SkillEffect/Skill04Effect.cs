using KillChord.Runtime.Application.InGame.Buff;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.Player;
using KillChord.Runtime.Utility.Diagnostics;
using UnityEngine;

namespace KillChord.Runtime.Application.Player.SkillEffect
{
    /// <summary>
    ///     スキル04の効果を表すクラス。
    /// </summary>
    public class Skill04Effect : SkillBase
    {
        /// <summary>
        ///     プレイヤーに、与えたダメージに応じてバリアを獲得するバフを付与する。
        /// </summary>
        public override void Execute(in SkillEffectContext context)
        {
            float barrierGainRate = (float)context.EffectSpec.GetRequiredValue(
                SkillEffectParameterId.BarrierGainRate);

            float durationSeconds = (float)context.EffectSpec.GetRequiredValue(
                SkillEffectParameterId.DurationSeconds);

            float barrierCap = context.EffectSpec.TryGetParameter(
                SkillEffectParameterId.BarrierCap,
                out SkillEffectParameter barrierCapParameter)
                ? (float)barrierCapParameter.Value
                : float.PositiveInfinity;

            context.PlayerEntity.StatusEffectSystem.Add(
                new BarrierGainBuff(
                    context.PlayerEntity,
                    barrierGainRate,
                    durationSeconds,
                    context.EffectSpec.ReapplyPolicy,
                    barrierCap));

            DevLog.Log($"[Skill04Effect] 発動 " +
                $"BarrierGainRate: {barrierGainRate}" +
                $", DurationSeconds: {durationSeconds}" +
                $", BarrierCap: {barrierCap}");
        }
    }
}
