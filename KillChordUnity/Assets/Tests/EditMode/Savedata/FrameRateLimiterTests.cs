using KillChord.Runtime.View.Persistent.Environment;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     画面のリフレッシュレートから、目標FPSになる垂直同期の間隔を選ぶことを確認するテストです。
    /// </summary>
    public sealed class FrameRateLimiterTests
    {
        /// <summary>
        ///     目標FPSの倍数の画面では垂直同期を使い、それ以外では使わないことを確認します。
        /// </summary>
        /// <param name="refreshRate"> 画面のリフレッシュレートです。 </param>
        /// <param name="expected"> 垂直同期の間隔です。0は垂直同期を使わないことを表します。 </param>
        [TestCase(60d, 1)]
        [TestCase(59.94d, 1)]
        [TestCase(119.88d, 2)]
        [TestCase(240d, 4)]
        [TestCase(75d, 0)]
        [TestCase(144d, 0)]
        [TestCase(165d, 0)]
        [TestCase(360d, 0)]
        [TestCase(30d, 0)]
        [TestCase(0d, 0)]
        public void CalculateVSyncCount_TargetSixty_ReturnsInterval(double refreshRate, int expected)
        {
            Assert.That(FrameRateLimiter.CalculateVSyncCount(refreshRate, 60), Is.EqualTo(expected));
        }
    }
}
