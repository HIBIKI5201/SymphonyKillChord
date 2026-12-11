using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using KillChord.Runtime.View.InGame.Mission;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Mission
{
    /// <summary>
    ///     目標ステップで個別に隠すUIの根元へViewを付け、ミッションの状態と結合する。
    /// </summary>
    internal static class MissionHudVisibilityBinding
    {
        /// <summary>
        ///     UIの根元へViewを付け、ミッションの状態を反映するViewModelを作る。
        ///     ミッションが無いシーンでは何もしない。
        /// </summary>
        /// <param name="root"> 出し入れするUIの根元です。 </param>
        /// <param name="element"> 根元が表すUIです。 </param>
        /// <returns> 作ったViewModel。結合しなかった場合はnull。 </returns>
        public static HudElementVisibilityViewModel BindOrNull(Transform root, MissionHudElement element)
        {
            MissionModuleContainer missionModuleContainer = ServiceLookup.GetOrNull<MissionModuleContainer>();
            if (root == null || missionModuleContainer?.HudVisibilityState == null)
            {
                return null;
            }

            if (!root.TryGetComponent(out HudElementVisibilityView view))
            {
                view = root.gameObject.AddComponent<HudElementVisibilityView>();
            }

            return new HudElementVisibilityViewModel(
                view, new MissionHudElementVisibility(missionModuleContainer.HudVisibilityState, element));
        }
    }
}
