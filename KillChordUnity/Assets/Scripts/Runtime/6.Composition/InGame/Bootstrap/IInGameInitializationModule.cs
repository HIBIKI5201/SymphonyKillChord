using KillChord.Runtime.Composition.Bootstrap;

namespace KillChord.Runtime.Composition.InGame.Bootstrap
{
    /// <summary>
    ///     インゲーム初期化モジュールの共通インターフェースです。
    /// </summary>
    public interface IInGameInitializationModule : IInitializationModule
    {
        /// <summary>
        ///     今回のプレイ構成を受け取ります。
        ///     <para> Compositionが、Initフェーズより前に一度だけ呼びます。 </para>
        /// </summary>
        /// <param name="playConfiguration"> 今回のプレイ構成です。 </param>
        void ApplyPlayConfiguration(InGamePlayConfiguration playConfiguration);
    }
}
