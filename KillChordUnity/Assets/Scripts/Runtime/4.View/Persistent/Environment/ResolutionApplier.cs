using KillChord.Runtime.Adaptor.Persistent.Environment;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Environment
{
    /// <summary>
    ///     PCなど、プレイヤーが解像度・画面モードを選べる端末へ設定を適用するクラス。
    /// </summary>
    public sealed class ResolutionApplier : IResolutionApplier
    {
        /// <summary> プレイヤーが画面モードと解像度を選べるかどうか。 </summary>
        public bool IsResolutionSelectable => true;

        /// <summary>
        ///     選択可能な解像度の一覧を取得する。
        ///     ディスプレイがサポートする解像度から、横長でモニター以下の大きさのものだけを
        ///     リフレッシュレート違いの重複を除いて返す。
        /// </summary>
        public IReadOnlyList<ResolutionOption> GetAvailableResolutions()
        {
            if (_availableResolutions != null)
            {
                return _availableResolutions;
            }

            Resolution[] deviceResolutions = Screen.resolutions;
            List<ResolutionOption> options = new(deviceResolutions.Length);
            HashSet<(int Width, int Height)> addedSizes = new();
            int monitorWidth = Display.main.systemWidth;
            int monitorHeight = Display.main.systemHeight;

            foreach (Resolution resolution in deviceResolutions)
            {
                // 縦長やモニターより大きい解像度は、UIが崩れたり画面からはみ出したりするため選択肢に出さない。
                if (!IsSelectableSize(resolution.width, resolution.height, monitorWidth, monitorHeight))
                {
                    continue;
                }

                (int Width, int Height) size = (resolution.width, resolution.height);
                if (!addedSizes.Add(size))
                {
                    continue;
                }

                options.Add(new ResolutionOption(resolution.width, resolution.height));
            }

            if (options.Count == 0)
            {
                options.Add(new ResolutionOption(Screen.currentResolution.width, Screen.currentResolution.height));
            }

            _availableResolutions = options;
            return _availableResolutions;
        }

        /// <summary>
        ///     解像度と画面モードを適用する。
        /// </summary>
        public void Apply(int width, int height, bool isFullScreen)
        {
            Screen.SetResolution(width, height, isFullScreen);
        }

        private List<ResolutionOption> _availableResolutions;

        /// <summary>
        ///     解像度を選択肢に出してよいかを判定する。
        /// </summary>
        /// <param name="width"> 解像度の幅。 </param>
        /// <param name="height"> 解像度の高さ。 </param>
        /// <param name="monitorWidth"> モニターの幅。取得できない場合は0以下。 </param>
        /// <param name="monitorHeight"> モニターの高さ。取得できない場合は0以下。 </param>
        /// <returns> 横長で、モニター以下の大きさなら true。 </returns>
        private static bool IsSelectableSize(int width, int height, int monitorWidth, int monitorHeight)
        {
            if (width < height)
            {
                return false;
            }

            // モニターの大きさが取得できない環境では、横長であることだけを条件にする。
            if (monitorWidth <= 0 || monitorHeight <= 0)
            {
                return true;
            }

            return width <= monitorWidth && height <= monitorHeight;
        }
    }
}
