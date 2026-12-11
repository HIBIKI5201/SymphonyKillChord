using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     インゲームのUIを個別に出す・隠す目標ステップ進入時アクションを実行するクラスです。
    /// </summary>
    public sealed class SetHudVisibilityStepEntryActionExecutor : IMissionStepEntryActionExecutor
    {
        /// <summary>
        ///     UIの出し入れの状態を指定して生成する。
        /// </summary>
        /// <param name="visibilityState"> UIの出し入れの状態です。 </param>
        public SetHudVisibilityStepEntryActionExecutor(MissionHudVisibilityState visibilityState)
        {
            _visibilityState = visibilityState ?? throw new ArgumentNullException(nameof(visibilityState));
        }

        /// <inheritdoc />
        public Type EntryActionType => typeof(SetHudVisibilityStepEntryAction);

        /// <inheritdoc />
        public void Execute(IMissionStepEntryAction entryAction)
        {
            if (entryAction is not SetHudVisibilityStepEntryAction visibilityAction)
            {
                throw new ArgumentException(
                    $"{nameof(entryAction)}の型が{nameof(SetHudVisibilityStepEntryAction)}ではない。",
                    nameof(entryAction));
            }

            _visibilityState.SetVisible(visibilityAction.Elements, visibilityAction.IsVisible);
        }

        private readonly MissionHudVisibilityState _visibilityState;
    }
}
