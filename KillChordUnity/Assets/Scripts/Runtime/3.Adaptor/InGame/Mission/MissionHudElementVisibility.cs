using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     目標ステップで個別に隠すUIのうち、1つのUIを出しているかを伝えるクラスです。
    /// </summary>
    public sealed class MissionHudElementVisibility
    {
        /// <summary>
        ///     状態と対象のUIを指定して生成します。
        /// </summary>
        /// <param name="visibilityState"> 目標ステップで隠したUIの状態です。 </param>
        /// <param name="element"> 対象のUIです。 </param>
        public MissionHudElementVisibility(MissionHudVisibilityState visibilityState, MissionHudElement element)
        {
            _visibilityState = visibilityState ?? throw new ArgumentNullException(nameof(visibilityState));
            _element = element;
        }

        /// <summary> 出し入れが変わったときに通知します。 </summary>
        public event Action OnVisibilityChanged
        {
            add => _visibilityState.OnVisibilityChanged += value;
            remove => _visibilityState.OnVisibilityChanged -= value;
        }

        /// <summary> 対象のUIを出している場合はtrue。 </summary>
        public bool IsVisible => _visibilityState.IsVisible(_element);

        private readonly MissionHudVisibilityState _visibilityState;
        private readonly MissionHudElement _element;
    }
}
