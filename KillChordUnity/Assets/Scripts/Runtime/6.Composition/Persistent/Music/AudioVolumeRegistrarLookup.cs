using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.View.Persistent.Audio;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Music
{
    /// <summary>
    ///     常駐の音量管理が公開する登録窓口を取り出す静的クラス。
    /// </summary>
    internal static class AudioVolumeRegistrarLookup
    {
        /// <summary>
        ///     登録窓口を返す。見つからない場合は、音量設定が効かなくなることをログに出してnullを返す。
        /// </summary>
        /// <param name="ownerName"> 取り出す側のクラス名です。 </param>
        /// <param name="logContext"> ログに添えるオブジェクトです。 </param>
        /// <returns> 登録窓口。見つからない場合はnull。 </returns>
        public static IAudioVolumeRegistrar GetOrLogError(string ownerName, Object logContext)
        {
            IAudioVolumeRegistrar registrar = ServiceLookup.GetOrNull<IAudioVolumeRegistrar>();
            if (registrar == null)
            {
                Debug.LogError(
                    $"[{nameof(AudioVolumeRegistrarLookup)}] {ownerName} が使う {nameof(IAudioVolumeRegistrar)} が見つかりません。生成した音源に音量設定が反映されません。",
                    logContext);
            }

            return registrar;
        }
    }
}
