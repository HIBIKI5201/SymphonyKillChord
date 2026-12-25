using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Audio
{
    /// <summary>
    ///     シーンやプレハブの音源へ、音量管理の登録窓口をまとめて渡す静的クラス。
    /// </summary>
    public static class AudioVolumeRegistrarBinder
    {
        /// <summary>
        ///     指定したオブジェクト以下の全音源へ登録窓口を渡す。非アクティブな音源にも渡す。
        /// </summary>
        /// <param name="root"> 対象の最上位オブジェクトです。 </param>
        /// <param name="registrar"> 登録窓口です。 </param>
        public static void BindHierarchy(GameObject root, IAudioVolumeRegistrar registrar)
        {
            if (root == null || registrar == null)
            {
                return;
            }

            foreach (IAudioVolumeRegistrarReceiver receiver in
                root.GetComponentsInChildren<IAudioVolumeRegistrarReceiver>(true))
            {
                receiver.BindVolumeRegistrar(registrar);
            }
        }
    }
}
