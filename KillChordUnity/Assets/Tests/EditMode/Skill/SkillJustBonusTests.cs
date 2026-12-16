using KillChord.Runtime.Domain.InGame.Skill;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Skill
{
    /// <summary>
    ///     スキル入力のJustボーナスの計算を検証します。
    /// </summary>
    public sealed class SkillJustBonusTests
    {
        /// <summary>
        ///     全部通常なら基準の割合、全部Justなら最大の割合、その間は直線になることを確認します。
        /// </summary>
        [TestCase(0, 4, 1f)]
        [TestCase(2, 4, 1.5f)]
        [TestCase(4, 4, 2f)]
        [TestCase(6, 4, 2f)]
        [TestCase(-1, 4, 1f)]
        [TestCase(0, 0, 1f)]
        public void CalculateEffectRate_IsLinearInJustRatio(int justCount, int inputCount, float expected)
        {
            SkillJustBonus bonus = SkillJustBonus.CreateDefault();

            float rate = bonus.CalculateEffectRate(justCount, inputCount);

            Assert.That(rate, Is.EqualTo(expected).Within(TOLERANCE));
        }

        /// <summary>
        ///     強くするパラメータにだけ割合を掛け、ほかのパラメータは変えないことを確認します。
        /// </summary>
        [Test]
        public void ApplyTo_ScalesOnlyTargetParameters()
        {
            SkillJustBonus bonus = SkillJustBonus.CreateDefault();
            SkillEffectSpec spec = new SkillEffectSpec(
                SkillEffectType.Skill00,
                SkillTargetingType.None,
                new[]
                {
                    new SkillEffectParameter(SkillEffectParameterId.DamageMultiplier, 4d, SkillEffectValueFormat.Number),
                    new SkillEffectParameter(SkillEffectParameterId.DurationSeconds, 5d, SkillEffectValueFormat.Number),
                });

            SkillEffectSpec scaled = bonus.ApplyTo(spec, 2f);

            Assert.That(scaled.GetRequiredValue(SkillEffectParameterId.DamageMultiplier), Is.EqualTo(8d).Within(TOLERANCE));
            Assert.That(scaled.GetRequiredValue(SkillEffectParameterId.DurationSeconds), Is.EqualTo(5d).Within(TOLERANCE));
        }

        /// <summary>
        ///     基準の割合が負、または最大の割合が基準の割合より小さいなら例外になることを確認します。
        /// </summary>
        [TestCase(-0.1f, 2f)]
        [TestCase(1f, 0.5f)]
        public void Constructor_ThrowsForOutOfRangeRate(float baseRate, float maxRate)
        {
            Assert.That(
                () => new SkillJustBonus(baseRate, maxRate, new[] { SkillEffectParameterId.DamageMultiplier }),
                Throws.TypeOf<System.ArgumentOutOfRangeException>());
        }

        private const double TOLERANCE = 1e-5;
    }
}
