using KillChord.Runtime.InfraStructure.Player;
using UnityEditor;

namespace KillChord.Editor.Skill
{
    /// <summary>
    ///     SkillTemplateAssetの既定項目を表示し、入力内容を検証するカスタムエディタ。
    /// </summary>
    [CustomEditor(typeof(SkillTemplateAsset))]
    [CanEditMultipleObjects]
    internal sealed class SkillTemplateAssetEditor : UnityEditor.Editor
    {
        /// <summary>
        ///     既定のInspectorを描画し、入力が変わったときに検証する。
        /// </summary>
        public override void OnInspectorGUI()
        {
            // 入力が変わったときだけ検証し、毎フレームのログ出力を避ける。
            if (DrawDefaultInspector())
            {
                ValidateTargets();
            }
        }

        /// <summary>
        ///     選択時に入力内容を検証する。
        /// </summary>
        private void OnEnable()
        {
            ValidateTargets();
        }

        /// <summary>
        ///     選択中の全てのSkillTemplateAssetを検証する。
        /// </summary>
        private void ValidateTargets()
        {
            for (int i = 0; i < targets.Length; i++)
            {
                SkillTemplateAssetValidator.Validate(targets[i] as SkillTemplateAsset);
            }
        }
    }
}
