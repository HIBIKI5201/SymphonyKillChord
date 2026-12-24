#if UNITY_EDITOR
using SymphonyFramework.PartituraModule;
using UnityEngine;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     戦闘の状態を画面の左上に出す、エディタ専用の確認用表示。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(BattleDebugger))]
    public sealed class BattleDebugger : MonoBehaviour
    {
        private const float WIDTH = 260f;
        private const float HEIGHT = 90f;
        private const float MARGIN = 10f;

        private void OnGUI()
        {
            // 確認用の表示なので、戦闘の処理が無いときは何も出さない。
            if (!Partitura.TryGet(out BattleModuleContainer container))
            {
                return;
            }

            GUILayout.BeginArea(new Rect(MARGIN, MARGIN, WIDTH, HEIGHT), GUI.skin.box);
            GUILayout.Label($"Running: {container.QueryService.IsRunning}");
            GUILayout.Label($"Army: {container.QueryService.ArmyPoint:F2} / {container.QueryService.ArmyPointMax:F0}");
            GUILayout.Label($"Characters: {container.QueryService.CharacterCount}");
            GUILayout.EndArea();
        }
    }
}
#endif
