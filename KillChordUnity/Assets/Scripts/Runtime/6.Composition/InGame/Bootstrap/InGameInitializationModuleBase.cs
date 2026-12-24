using KillChord.Runtime.Composition.Bootstrap;

namespace KillChord.Runtime.Composition.InGame.Bootstrap
{
    /// <summary>
    ///     インゲーム初期化モジュールの基底クラスです。
    /// </summary>
    public abstract class InGameInitializationModuleBase : InitializationModuleBase, IInGameInitializationModule
    {
        /// <summary> 非アクティブ状態でシーンに配置されていても初期化対象に含めるかどうかです。 </summary>
        public virtual bool IsIncludedWhenInactive => false;

        /// <summary>
        ///     今回のプレイ構成です。
        ///     <para> Compositionから受け取る前は、本番の既定値です。 </para>
        /// </summary>
        protected InGamePlayConfiguration PlayConfiguration => _playConfiguration ?? InGamePlayConfiguration.ProductionDefault;

        /// <inheritdoc/>
        public void ApplyPlayConfiguration(InGamePlayConfiguration playConfiguration)
        {
            _playConfiguration = playConfiguration;
        }

        private InGamePlayConfiguration _playConfiguration;
    }
}
