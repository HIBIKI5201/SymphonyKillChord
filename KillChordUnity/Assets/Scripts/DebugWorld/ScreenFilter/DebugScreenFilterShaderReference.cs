using UnityEngine;

namespace KillChord.DebugWorld.ScreenFilter
{
    /// <summary>
    ///     画面の確認用シェーダーを、開発ビルドにだけ含めるための参照です。
    ///     <para> 開発ビルドだけに入る裏世界のハブシーンへ置きます。製品版のビルドにはこのシーンが無いため、シェーダーも入りません。 </para>
    /// </summary>
    [AddComponentMenu("KillChord/Debug/ScreenFilter/DebugScreenFilterShaderReference")]
    public sealed class DebugScreenFilterShaderReference : MonoBehaviour
    {
        /// <summary> 画面の確認用シェーダーです。 </summary>
        public Shader Shader => _shader;

        [SerializeField, Tooltip("画面全体の明るさと彩度を変えるシェーダー（DebugScreenFilter）です。")]
        private Shader _shader;
    }
}
