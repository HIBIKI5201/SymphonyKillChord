using KillChord.Runtime.Adaptor.Persistent.Environment;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.View.Persistent.Environment;
using SymphonyFramework.PartituraModule;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Environment
{
    /// <summary>
    ///     解像度・画質・明るさ・表示言語をデバイスへ適用するAdaptorの初期化をする。
    /// </summary>
    [AddComponentMenu("KillChord/Composition/Environment/EnvironmentAppliersInitializer")]
    public sealed class EnvironmentAppliersInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(EnvironmentAppliersInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 32;

        /// <summary>
        ///     各適用先を構築して登録する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Build()
        {
            // スマートフォンは端末の画面に合わせて表示するため、解像度を変更しない適用先を使う。
            _resolutionApplier = UnityEngine.Application.isMobilePlatform
                ? new FixedResolutionApplier()
                : new ResolutionApplier();
            _qualityApplier = new QualityApplier();
            _brightnessApplier = new BrightnessApplier(transform);
            _languageApplier = new LanguageApplier();

            if (!Partitura.Register<IResolutionApplier>(_resolutionApplier, LifetimeEnum.Persistent)
                || !Partitura.Register(_qualityApplier, LifetimeEnum.Persistent)
                || !Partitura.Register(_brightnessApplier, LifetimeEnum.Persistent)
                || !Partitura.Register(_languageApplier, LifetimeEnum.Persistent))
            {
                Debug.LogError(
                    $"[{nameof(EnvironmentAppliersInitializer)}] 環境設定の適用先を登録できませんでした。",
                    this);
                return false;
            }

            return true;
        }

        /// <summary>
        ///     登録済みの適用先を解除する。
        /// </summary>
        public override void Shutdown()
        {
            if (Partitura.TryGet(out IResolutionApplier registeredResolutionApplier)
                && ReferenceEquals(registeredResolutionApplier, _resolutionApplier))
            {
                Partitura.Unregister<IResolutionApplier>();
            }

            if (Partitura.TryGet(out QualityApplier registeredQualityApplier)
                && ReferenceEquals(registeredQualityApplier, _qualityApplier))
            {
                Partitura.Unregister<QualityApplier>();
            }

            if (Partitura.TryGet(out BrightnessApplier registeredBrightnessApplier)
                && ReferenceEquals(registeredBrightnessApplier, _brightnessApplier))
            {
                Partitura.Unregister<BrightnessApplier>();
            }

            if (Partitura.TryGet(out LanguageApplier registeredLanguageApplier)
                && ReferenceEquals(registeredLanguageApplier, _languageApplier))
            {
                Partitura.Unregister<LanguageApplier>();
            }

            _resolutionApplier = null;
            _qualityApplier = null;
            _brightnessApplier = null;
            _languageApplier = null;
        }

        private IResolutionApplier _resolutionApplier;
        private QualityApplier _qualityApplier;
        private BrightnessApplier _brightnessApplier;
        private LanguageApplier _languageApplier;
    }
}
