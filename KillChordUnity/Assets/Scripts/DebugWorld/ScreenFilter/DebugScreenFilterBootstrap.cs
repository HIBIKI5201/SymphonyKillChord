using UnityEngine;

namespace KillChord.DebugWorld.ScreenFilter
{
    /// <summary>
    ///     開発ビルドとエディタの起動時に、画面の明るさと白黒化の切り替えを用意するクラスです。
    ///     <para> 本番のシーンは変更しません。 </para>
    /// </summary>
    public static class DebugScreenFilterBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateView()
        {
            GameObject viewObject = new(nameof(DebugScreenFilterView));
            Object.DontDestroyOnLoad(viewObject);
            viewObject.AddComponent<DebugScreenFilterView>();
        }
    }
}
