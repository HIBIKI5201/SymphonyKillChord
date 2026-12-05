using KillChord.Runtime.Application.Persistent.Savedata;
using SymphonyFramework.Services;

namespace KillChord.DebugWorld.Scenario
{
    /// <summary>
    ///     裏世界から再生するシナリオのセーブ抑制をServiceLocatorへ登録・解除するクラスです。
    /// </summary>
    public static class DebugScenarioSession
    {
        /// <summary>
        ///     裏世界からのシナリオ再生中のセーブ抑制を有効にします。
        /// </summary>
        public static void Begin()
        {
            End();
            Partitura.Register<ISaveSuppression>(new DebugScenarioSaveSuppression(), ServiceLifetimeEnum.Persistent);
        }

        /// <summary>
        ///     登録したセーブ抑制を解除し、通常のゲームに戻します。
        /// </summary>
        public static void End()
        {
            if (Partitura.TryGet(out ISaveSuppression saveSuppression)
                && saveSuppression is DebugScenarioSaveSuppression)
            {
                Partitura.Unregister<ISaveSuppression>();
            }
        }

        /// <summary>
        ///     裏世界のシナリオ再生中のみセーブを止める状態クラスです。
        /// </summary>
        private sealed class DebugScenarioSaveSuppression : ISaveSuppression
        {
            /// <summary> 裏世界のシナリオ再生中は常にセーブを止めます。 </summary>
            public bool IsSaveSuppressed => true;
        }
    }
}
