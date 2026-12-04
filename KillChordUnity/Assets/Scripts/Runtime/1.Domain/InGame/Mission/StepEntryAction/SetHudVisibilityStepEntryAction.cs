namespace KillChord.Runtime.Domain.InGame.Mission.StepEntryAction
{
    /// <summary>
    ///     インゲームのUIを個別に出す・隠すことを表します。チュートリアルで、説明する前のUIを隠すために使います。
    /// </summary>
    public sealed class SetHudVisibilityStepEntryAction : IMissionStepEntryAction
    {
        /// <summary>
        ///     切り替えるUIと、出すか隠すかを指定して生成します。
        /// </summary>
        /// <param name="elements"> 切り替えるUIです。複数を組み合わせて指定できます。 </param>
        /// <param name="isVisible"> 出す場合はtrue、隠す場合はfalse。 </param>
        public SetHudVisibilityStepEntryAction(MissionHudElement elements, bool isVisible)
        {
            Elements = elements;
            IsVisible = isVisible;
        }

        /// <summary> 切り替えるUIです。 </summary>
        public MissionHudElement Elements { get; }

        /// <summary> 出す場合はtrue、隠す場合はfalse。 </summary>
        public bool IsVisible { get; }
    }
}
