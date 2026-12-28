using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Battle;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Battle
{
    /// <summary>
    ///     攻撃硬直が、経過時間を進めた分だけで終わることを検証します。
    /// </summary>
    public sealed class AttackIntervalEvaluatorTests
    {
        /// <summary>
        ///     硬直時間が過ぎるまで攻撃中のままになることを確認します。
        /// </summary>
        [Test]
        public void Tick_ReachesDuration_EndsAttack()
        {
            AttackIntervalEvaluator evaluator = new AttackIntervalEvaluator(new AttackIntervalEntity());
            evaluator.StartInterval(new AttackInterval(1f));

            evaluator.Tick(0.5d);
            Assert.That(evaluator.IsAttacking, Is.True);

            evaluator.Tick(0.5d);
            Assert.That(evaluator.IsAttacking, Is.False);
        }

        /// <summary>
        ///     硬直中に次の攻撃を始めると、新しい長さで計り直すことを確認します。
        /// </summary>
        [Test]
        public void StartInterval_WhileAttacking_RestartsWithNewDuration()
        {
            AttackIntervalEvaluator evaluator = new AttackIntervalEvaluator(new AttackIntervalEntity());
            evaluator.StartInterval(new AttackInterval(1f));
            evaluator.Tick(0.75d);

            evaluator.StartInterval(new AttackInterval(1f));
            evaluator.Tick(0.75d);

            Assert.That(evaluator.IsAttacking, Is.True);
        }
    }
}
