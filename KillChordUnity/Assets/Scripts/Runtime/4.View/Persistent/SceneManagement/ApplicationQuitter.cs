using UnityEngine;

namespace KillChord.Runtime.View.Persistent.SceneManagement
{
    /// <summary>
    ///     アプリケーションを終了するクラス。エディターではPlayモードを止める。
    /// </summary>
    public sealed class ApplicationQuitter
    {
        /// <summary>
        ///     この端末でゲームから終了してよいかどうか。
        ///     iOSはアプリが自分から終了することを推奨していないため false。
        /// </summary>
        public bool IsQuitSupported => UnityEngine.Application.platform != RuntimePlatform.IPhonePlayer;

        /// <summary>
        ///     アプリケーションを終了する。エディターではPlayモードを止める。
        /// </summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            UnityEngine.Application.Quit();
#endif
        }
    }
}
