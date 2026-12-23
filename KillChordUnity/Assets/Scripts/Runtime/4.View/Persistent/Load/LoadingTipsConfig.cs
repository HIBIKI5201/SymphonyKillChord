using UnityEngine;
using UnityEngine.Serialization;

namespace KillChord.Runtime.View.Persistent.Load
{
    /// <summary>
    ///     ロード画面に表示されるTipsの設定を保持するScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = nameof(LoadingTipsConfig),
        menuName = "KillChord/Persistent/LoadingTipsConfig")]
    public class LoadingTipsConfig : ScriptableObject
    {
        /// <summary>
        ///     ランダムにTipsを取得する
        /// </summary>
        /// <returns> ランダムに選ばれたTips。Tipsが1件も存在しない場合はデフォルト値。 </returns>
        public LoadingTip GetRandomTip()
        {
            if (_tips == null || _tips.Length == 0)
            {
                return default;
            }

            return _tips[Random.Range(0, _tips.Length)];
        }

        [SerializeField, FormerlySerializedAs("tips"), Tooltip("ロード画面にランダムに表示されるTips")]
        private LoadingTip[] _tips;
    }
}
