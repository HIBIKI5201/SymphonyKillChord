using KillChord.Runtime.Domain.Persistent.Savedata;
using NUnit.Framework;
using UnityEngine;

namespace KillChord.Tests.EditMode.Savedata
{
    /// <summary>
    ///     環境設定のセーブデータで、マニュアルロックオン時の追従速度が正しく扱われることを検証します。
    /// </summary>
    public sealed class EnvironmentSettingsDataTests
    {
        /// <summary>
        ///     追従速度の項目が無い以前のセーブデータでは、既定値になることを確認します。
        /// </summary>
        [Test]
        public void ManualLockOnFollowSpeed_LegacyJson_ReturnsDefault()
        {
            EnvironmentSettingsData settings =
                JsonUtility.FromJson<EnvironmentSettingsData>("{\"_cameraSensitivity\":8}");

            Assert.That(
                settings.ManualLockOnFollowSpeed,
                Is.EqualTo(EnvironmentSettingsData.DEFAULT_MANUAL_LOCK_ON_FOLLOW_SPEED));
            Assert.That(settings.CameraSensitivity, Is.EqualTo(8));
        }

        /// <summary>
        ///     範囲外の値が1～10へ丸められ、複製と読み直しの後も残ることを確認します。
        /// </summary>
        /// <param name="speed"> 設定する追従速度です。 </param>
        /// <param name="expected"> 期待する追従速度です。 </param>
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(10, 10)]
        [TestCase(11, 10)]
        public void ManualLockOnFollowSpeed_IsClampedAndKept(int speed, int expected)
        {
            EnvironmentSettingsData settings = new EnvironmentSettingsData();
            settings.SetManualLockOnFollowSpeed(speed);

            EnvironmentSettingsData restored =
                JsonUtility.FromJson<EnvironmentSettingsData>(JsonUtility.ToJson(settings.Copy()));

            Assert.That(restored.ManualLockOnFollowSpeed, Is.EqualTo(expected));
        }
    }
}
