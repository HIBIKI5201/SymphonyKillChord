using System;

namespace KillChord.Runtime.Domain.InGame.Mission.StepEntryAction
{
    /// <summary>
    ///     目標ステップで個別に出し入れできるインゲームのUIです。複数を組み合わせて指定できます。
    /// </summary>
    [Flags]
    public enum MissionHudElement
    {
        /// <summary> どのUIも指定しない。 </summary>
        None = 0,
        /// <summary> リズムゲージ（リング型の案を含む）。 </summary>
        RhythmGauge = 1 << 0,
        /// <summary> スキルのコマンドの一覧。 </summary>
        SkillList = 1 << 1,
        /// <summary> スキルの入力の進み具合（アイコンとクールダウンのゲージ）。 </summary>
        SkillInputProgress = 1 << 2,
    }
}
