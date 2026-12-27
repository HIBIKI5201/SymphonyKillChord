using System;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Environment
{
    /// <summary>
    ///     端末の種類ごとの目標FPSを適用するクラス。
    /// </summary>
    public static class FrameRateLimiter
    {
        /// <summary>
        ///     目標FPSを適用する。画質プリセットを変えたあとに毎回呼ぶ。
        /// </summary>
        public static void Apply()
        {
            // スマートフォンは垂直同期の設定を使わず、目標FPSだけで上限が決まる。
            if (UnityEngine.Application.isMobilePlatform)
            {
                UnityEngine.Application.targetFrameRate = MOBILE_TARGET_FRAME_RATE;
                return;
            }

            UnityEngine.Application.targetFrameRate = STANDALONE_TARGET_FRAME_RATE;

            // エディタで書き換えると、プロジェクトの画質設定が変わるため触らない。
            // 垂直同期を使わない画質では、目標FPSだけで上限が決まる。
            if (UnityEngine.Application.isEditor || QualitySettings.vSyncCount == 0)
            {
                return;
            }

            QualitySettings.vSyncCount = CalculateVSyncCount(
                Screen.currentResolution.refreshRateRatio.value,
                STANDALONE_TARGET_FRAME_RATE);
        }

        /// <summary>
        ///     目標FPSになる垂直同期の間隔を求める。
        /// </summary>
        /// <param name="refreshRate"> 画面のリフレッシュレート（Hz）。 </param>
        /// <param name="targetFrameRate"> 目標FPS。 </param>
        /// <returns>
        ///     何回の画面更新ごとに描画するか。リフレッシュレートが目標FPSの倍数でない場合は、
        ///     垂直同期を使わず目標FPSだけで制限するため0を返す。
        /// </returns>
        public static int CalculateVSyncCount(double refreshRate, int targetFrameRate)
        {
            double ratio = refreshRate / targetFrameRate;
            double count = Math.Round(ratio);
            bool isMultiple = count >= 1d
                && count <= MAX_VSYNC_COUNT
                && Math.Abs(ratio - count) <= REFRESH_RATE_TOLERANCE * count;
            return isMultiple ? (int)count : 0;
        }

        /// <summary> スマートフォンの目標FPS。 </summary>
        private const int MOBILE_TARGET_FRAME_RATE = 30;
        /// <summary> PCの目標FPS。 </summary>
        private const int STANDALONE_TARGET_FRAME_RATE = 60;
        /// <summary> Unityが受け付ける垂直同期の間隔の上限。 </summary>
        private const int MAX_VSYNC_COUNT = 4;
        /// <summary> 59.94Hzや119.88Hzなどを倍数とみなす許容幅（割合）。 </summary>
        private const double REFRESH_RATE_TOLERANCE = 0.01d;
    }
}
