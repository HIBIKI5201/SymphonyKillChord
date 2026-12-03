using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     時計型のリズムUIとリズムゲージを切り替える目標ステップ進入時アクションを実行するクラスです。
    /// </summary>
    public sealed class SetRhythmClockStepEntryActionExecutor : IMissionStepEntryActionExecutor
    {
        /// <summary>
        ///     時計型のリズムUIの状態を指定して生成する。
        /// </summary>
        /// <param name="clockState"> 時計型のリズムUIの状態です。 </param>
        public SetRhythmClockStepEntryActionExecutor(RhythmClockState clockState)
        {
            _clockState = clockState ?? throw new ArgumentNullException(nameof(clockState));
        }

        /// <inheritdoc />
        public Type EntryActionType => typeof(SetRhythmClockStepEntryAction);

        /// <inheritdoc />
        public void Execute(IMissionStepEntryAction entryAction)
        {
            if (entryAction is not SetRhythmClockStepEntryAction clockAction)
            {
                throw new ArgumentException(
                    $"{nameof(entryAction)}の型が{nameof(SetRhythmClockStepEntryAction)}ではない。",
                    nameof(entryAction));
            }

            _clockState.SetClockMode(clockAction.IsClockVisible);
        }

        private readonly RhythmClockState _clockState;
    }
}
