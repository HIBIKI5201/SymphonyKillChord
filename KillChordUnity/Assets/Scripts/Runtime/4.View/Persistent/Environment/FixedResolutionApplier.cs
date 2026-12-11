using KillChord.Runtime.Adaptor.Persistent.Environment;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.View.Persistent.Environment
{
    /// <summary>
    ///     スマートフォンなど、端末の画面に合わせて表示する端末向けの解像度の適用先。
    ///     <para>
    ///         解像度・画面モードは変更しない。保存済みの値も適用しないため、
    ///         以前に縦長の解像度などを保存してUIが崩れた端末も、起動し直すと端末の画面どおりの表示に戻る。
    ///     </para>
    /// </summary>
    public sealed class FixedResolutionApplier : IResolutionApplier
    {
        /// <summary> プレイヤーが画面モードと解像度を選べるかどうか。 </summary>
        public bool IsResolutionSelectable => false;

        /// <summary>
        ///     選択可能な解像度の一覧を取得する。選べないため常に空を返す。
        /// </summary>
        public IReadOnlyList<ResolutionOption> GetAvailableResolutions()
        {
            return Array.Empty<ResolutionOption>();
        }

        /// <summary>
        ///     解像度と画面モードを適用する。端末の画面に任せるため何もしない。
        /// </summary>
        public void Apply(int width, int height, bool isFullScreen)
        {
        }
    }
}
