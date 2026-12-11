using KillChord.Runtime.InfraStructure.OutGame.StageSelect;
using UnityEditor;
using UnityEngine;

namespace KillChord.Editor.Inspectors.SourceData
{
    /// <summary>
    ///     StageTreeAssetの既定項目とステージグラフをInspectorへ表示する。
    /// </summary>
    [CustomEditor(typeof(StageTreeAsset))]
    [CanEditMultipleObjects]
    internal sealed class StageTreeAssetEditor : UnityEditor.Editor
    {
        /// <summary>
        ///     StageTreeAssetのInspectorを描画する。
        ///     グラフプレビューはtarget/SerializedObjectの単数系idiomに依存するため、単一選択時のみ描画する。
        /// </summary>
        public override void OnInspectorGUI()
        {
            // 入力が変わったときだけ検証し、毎フレームのログ出力を避ける。
            if (DrawDefaultInspector())
            {
                ValidateTargets();
            }

            if (targets.Length != 1)
            {
                return;
            }

            EditorGUILayout.Space();
            StageTreeGraphView.Draw((StageTreeAsset)target, ref _panOffset);
        }

        /// <summary>
        ///     選択時に入力内容を検証する。
        /// </summary>
        private void OnEnable()
        {
            ValidateTargets();
        }

        /// <summary>
        ///     選択中の全てのStageTreeAssetを検証する。
        /// </summary>
        private void ValidateTargets()
        {
            for (int i = 0; i < targets.Length; i++)
            {
                StageTreeAssetValidator.Validate(targets[i] as StageTreeAsset);
            }
        }

        /// <summary> グラフのPanオフセットです。ツリー全体表示のため既定は原点(0,0)のままにします。 </summary>
        private Vector2 _panOffset = StageTreeGraphView.UNINITIALIZED_PAN_OFFSET;
    }
}
