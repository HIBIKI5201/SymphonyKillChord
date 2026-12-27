using System;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.Load
{
    /// <summary>
    ///     ロード画面に表示するTips1件分のデータ。タイトルと本文で構成される。
    /// </summary>
    [Serializable]
    public struct LoadingTip
    {
        /// <summary> マスターデータの日本語のタイトル（例：「○○について」）。表示するときに選択中の言語へ訳す。 </summary>
        public string Title => _title;

        /// <summary> マスターデータの日本語の本文（例：「○○はなんとかかんとかである」）。表示するときに選択中の言語へ訳す。 </summary>
        public string Body => _body;

        [SerializeField, Tooltip("Tipsのタイトル（例：「○○について」）")]
        private string _title;

        [SerializeField, TextArea(1, 4), Tooltip("Tipsの本文")]
        private string _body;
    }
}
