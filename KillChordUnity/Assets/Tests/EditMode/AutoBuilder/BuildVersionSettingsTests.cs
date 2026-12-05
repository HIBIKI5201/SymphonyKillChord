using KillChord.Editor.AutoBuilder;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.AutoBuilder
{
    /// <summary>
    ///     <see cref="BuildVersionSettings"/> の RC 版を含むバージョン解析と versionCode 単調増加を検証します。
    /// </summary>
    public sealed class BuildVersionSettingsTests
    {
        /// <summary>
        ///     正式版と RC 版のパースおよび単調増加を確認します。
        /// </summary>
        [Test]
        public void TryParseVersion_MaintainsMonotonicOrderAcrossRcAndRelease()
        {
            Assert.That(BuildVersionSettings.TryParseVersion("4.2.0-rc.1", out string rc1Bundle, out int rc1Code), Is.True);
            Assert.That(BuildVersionSettings.TryParseVersion("4.2.0-rc.2", out string rc2Bundle, out int rc2Code), Is.True);
            Assert.That(BuildVersionSettings.TryParseVersion("4.2.0", out string relBundle, out int relCode), Is.True);
            Assert.That(BuildVersionSettings.TryParseVersion("4.2.1-rc.1", out string nextRcBundle, out int nextRcCode), Is.True);

            Assert.That(rc1Bundle, Is.EqualTo("4.2.0-rc.1"));
            Assert.That(rc2Bundle, Is.EqualTo("4.2.0-rc.2"));
            Assert.That(relBundle, Is.EqualTo("4.2.0"));
            Assert.That(nextRcBundle, Is.EqualTo("4.2.1-rc.1"));

            // 既版 4.1.0（旧式 4001000）より大きく、rc.1 < rc.2 < 正式版 < 次パッチ rc.1 を満たす。
            Assert.That(rc1Code, Is.GreaterThan(4001000));
            Assert.That(rc1Code, Is.LessThan(rc2Code));
            Assert.That(rc2Code, Is.LessThan(relCode));
            Assert.That(relCode, Is.LessThan(nextRcCode));
            Assert.That(nextRcCode, Is.LessThanOrEqualTo(2100000000));
        }

        /// <summary>
        ///     上限付近の版番号が Android versionCode の最大値に収まることを確認します。
        /// </summary>
        [Test]
        public void TryParseVersion_AcceptsMaximumBoundsWithinAndroidLimit()
        {
            Assert.That(BuildVersionSettings.TryParseVersion("209.99.999", out _, out int maxCode), Is.True);
            Assert.That(maxCode, Is.LessThanOrEqualTo(2100000000));
        }

        /// <summary>
        ///     不正形式や範囲外の RC・版番号を拒否することを確認します。
        /// </summary>
        [TestCase("")]
        [TestCase("4.2")]
        [TestCase("v4.2.0")]
        [TestCase("4.2.0-rc.0")]
        [TestCase("4.2.0-rc.99")]
        [TestCase("4.100.0")]
        [TestCase("210.0.0")]
        public void TryParseVersion_RejectsInvalidVersions(string input)
        {
            Assert.That(BuildVersionSettings.TryParseVersion(input, out _, out _), Is.False);
        }
    }
}
