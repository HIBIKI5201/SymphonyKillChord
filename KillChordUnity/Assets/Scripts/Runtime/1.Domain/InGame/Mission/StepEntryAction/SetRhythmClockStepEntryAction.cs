namespace KillChord.Runtime.Domain.InGame.Mission.StepEntryAction
{
    /// <summary>
    ///     リズムゲージの代わりに、時計型のリズムUIを出すかを表します。チュートリアルで使います。
    /// </summary>
    public sealed class SetRhythmClockStepEntryAction : IMissionStepEntryAction
    {
        /// <summary>
        ///     時計型のリズムUIを出すかを指定して生成します。
        /// </summary>
        /// <param name="isClockVisible"> 時計型のUIを出してリズムゲージを隠す場合はtrue。 </param>
        public SetRhythmClockStepEntryAction(bool isClockVisible)
        {
            IsClockVisible = isClockVisible;
        }

        /// <summary> 時計型のUIを出してリズムゲージを隠す場合はtrue。 </summary>
        public bool IsClockVisible { get; }
    }
}
