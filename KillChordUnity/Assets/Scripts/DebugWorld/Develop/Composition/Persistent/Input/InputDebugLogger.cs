using KillChord.Runtime.Composition;
using KillChord.Runtime.Domain.Persistent.Input;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Input
{
    /// <summary>
    ///     入力バッファの内容をデバッグ出力するクラス。
    /// </summary>
    public class InputDebugLogger : MonoBehaviour
    {
        [SerializeField, Tooltip("入力バッファを持つ入力のCompositionです。")]
        private InputComposition _root;

        /// <summary>
        ///     入力バッファの追加を購読する。
        /// </summary>
        private void Start()
        {
            InputBufferingQueue buffer = _root.GetBufferedInputBuffer;
            buffer.OnBuffered += OnBuffered;
        }

        /// <summary>
        ///     バッファに追加された入力をログへ出す。
        /// </summary>
        /// <param name="input"> 追加された入力です。 </param>
        private void OnBuffered(BufferedInput input)
        {
            Debug.Log($"[INPUT] {input}");
        }
    }
}
