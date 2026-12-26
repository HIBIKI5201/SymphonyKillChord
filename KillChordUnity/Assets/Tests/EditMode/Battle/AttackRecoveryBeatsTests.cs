using KillChord.Runtime.Domain.InGame.Battle;
using NUnit.Framework;
using System;

namespace KillChord.Tests.EditMode.Battle
{
    /// <summary>
    ///     攻撃後の硬直を拍で表す AttackRecoveryBeats を検証します。
    /// </summary>
    public sealed class AttackRecoveryBeatsTests
    {
        /// <summary>
        ///     硬直の秒数が、曲の1拍の長さに比例することを確認します。
        /// </summary>
        /// <param name="beats"> 硬直の拍数です。 </param>
        /// <param name="beatLengthSeconds"> 1拍の秒数です。 </param>
        /// <param name="expectedSeconds"> 期待する秒数です。 </param>
        [TestCase(0.5f, 0.5d, 0.25f)]
        [TestCase(0.5f, 1d, 0.5f)]
        [TestCase(0f, 0.5d, 0f)]
        public void ToInterval_ScalesWithBeatLength(float beats, double beatLengthSeconds, float expectedSeconds)
        {
            AttackInterval interval = new AttackRecoveryBeats(beats).ToInterval(beatLengthSeconds);

            Assert.That(interval.Value, Is.EqualTo(expectedSeconds).Within(1e-6f));
        }

        /// <summary>
        ///     1拍の長さが求まらないときは、硬直で操作を止めないことを確認します。
        /// </summary>
        /// <param name="beatLengthSeconds"> 1拍の秒数です。 </param>
        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void ToInterval_InvalidBeatLength_IsZero(double beatLengthSeconds)
        {
            Assert.That(new AttackRecoveryBeats(1f).ToInterval(beatLengthSeconds).Value, Is.Zero);
        }

        /// <summary>
        ///     負の拍数や有限でない拍数を受け付けないことを確認します。
        /// </summary>
        /// <param name="beats"> 硬直の拍数です。 </param>
        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Constructor_InvalidBeats_Throws(float beats)
        {
            Assert.Throws<ArgumentException>(() => new AttackRecoveryBeats(beats));
        }
    }
}
