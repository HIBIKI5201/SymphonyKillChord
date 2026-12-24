using KillChord.Runtime.View.InGame.Camera;
using KillChord.Runtime.View.InGame.Camera.Calculation;
using NUnit.Framework;
using UnityEngine;

namespace KillChord.Tests.EditMode.Camera
{
    /// <summary>
    ///     ロックオン中の見下ろし角と、ジャスト回避の画角演出の優先度を検証します。
    /// </summary>
    public sealed class CameraJustActionTests
    {
        /// <summary>
        ///     既定値のカメラ設定を用意します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CameraConfig>();
            _calculator = new CameraLockOnRotationCalculator(_config);
            _fovPunch = new CameraFovPunchCalculator();
        }

        /// <summary>
        ///     生成した設定と再生中の演出を片付けます。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _fovPunch.Cancel();
            Object.DestroyImmediate(_config);
        }

        /// <summary>
        ///     対象が正面でも左右に離れていても、見下ろし角を保つことを検証します。
        /// </summary>
        [TestCase(0f)]
        [TestCase(60f)]
        [TestCase(-60f)]
        public void LockOn_見下ろし角を保つ(float currentYaw)
        {
            bool isCalculated = _calculator.TryGetTargetRotation(
                Vector3.zero,
                new Vector3(0f, 0f, 5f),
                Quaternion.Euler(0f, currentYaw, 0f),
                out Quaternion target);

            Assert.That(isCalculated, Is.True);
            Assert.That(target.eulerAngles.x, Is.EqualTo(_config.LookDownAngle).Within(ANGLE_TOLERANCE));
            Assert.That(Mathf.DeltaAngle(0f, target.eulerAngles.z), Is.Zero.Within(ANGLE_TOLERANCE));
        }

        /// <summary>
        ///     追従速度の倍率が大きいほど、対象との角度差が速く縮まることを検証します。
        /// </summary>
        [Test]
        public void LockOn_追従速度の倍率で回転の速さが変わる()
        {
            float slowGap = GetYawGapAfterUpdate(0.2f);
            float defaultGap = GetYawGapAfterUpdate(1f);
            float fastGap = GetYawGapAfterUpdate(2f);

            Assert.That(slowGap, Is.GreaterThan(defaultGap));
            Assert.That(defaultGap, Is.GreaterThan(fastGap));
        }

        /// <summary>
        ///     優先度の高いシェイクの間は、画角の演出を始めないことを検証します。
        /// </summary>
        [TestCase(0, true)]
        [TestCase(1500, true)]
        [TestCase(2000, false)]
        public void FovPunch_優先度の高いシェイク中は再生しない(int activeShakePriority, bool expected)
        {
            bool isPlayed = _fovPunch.TryPlay(2.5f, 0.17f, 1500, activeShakePriority);

            Assert.That(isPlayed, Is.EqualTo(expected));
            Assert.That(_fovPunch.FovOffset, Is.EqualTo(expected ? 2.5f : 0f).Within(ANGLE_TOLERANCE));
        }

        /// <summary>
        ///     打ち切ると画角の上乗せがなくなることを検証します。
        /// </summary>
        [Test]
        public void FovPunch_打ち切ると元の画角に戻る()
        {
            _fovPunch.TryPlay(2.5f, 0.17f, 1500, int.MinValue);

            _fovPunch.Cancel();

            Assert.That(_fovPunch.FovOffset, Is.Zero);
        }

        private const float ANGLE_TOLERANCE = 0.01f;

        private CameraConfig _config;
        private CameraLockOnRotationCalculator _calculator;
        private CameraFovPunchCalculator _fovPunch;

        /// <summary>
        ///     対象から90度外れた向きから1フレーム回転させ、残った角度差を求めます。
        /// </summary>
        /// <param name="settingSpeedScale"> 設定画面の追従速度による倍率です。 </param>
        /// <returns> 目標の回転との角度差です。 </returns>
        private float GetYawGapAfterUpdate(float settingSpeedScale)
        {
            Vector3 targetPosition = new Vector3(0f, 0f, 5f);
            Quaternion start = Quaternion.Euler(0f, 90f, 0f);
            _calculator.TryGetTargetRotation(Vector3.zero, targetPosition, start, out Quaternion goal);
            Quaternion rotation = start;
            CameraUpdateContext context = new CameraUpdateContext(Vector3.zero, Vector2.zero, Vector2.zero, 0.02f);
            _calculator.Update(ref rotation, context, targetPosition, settingSpeedScale);
            return Quaternion.Angle(rotation, goal);
        }
    }
}
