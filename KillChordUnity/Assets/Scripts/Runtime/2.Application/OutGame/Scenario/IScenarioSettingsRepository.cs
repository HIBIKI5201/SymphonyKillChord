using System;

namespace KillChord.Runtime.Application.OutGame.Scenario
{
    /// <summary>
    /// IScenarioSettings の参照情報を取得するリポジトリ。
    /// </summary>
    public interface IScenarioSettingsRepository
    {
        /// <summary> 通常速度で1文字を表示する間隔です。 </summary>
        TimeSpan NormalTextCharInterval { get; }

        /// <summary> 早送り中に1文字を表示する間隔です。 </summary>
        TimeSpan FastForwardTextCharInterval { get; }

        /// <summary> オート再生で次のテキストへ進むまでの待ち時間です。 </summary>
        TimeSpan AutoAdvanceDelay { get; }

        /// <summary> 一時停止中に再開を確認する間隔です。 </summary>
        TimeSpan PausePollInterval { get; }

        /// <summary> 再生完了から閉じるまでの待ち時間です。 </summary>
        TimeSpan CloseDelayAfterComplete { get; }

        /// <summary> スキップしたときにすぐ閉じるかどうかです。 </summary>
        bool IsClosedImmediatelyOnSkip { get; }

        /// <summary> 最後のテキストで入力を待つかどうかです。 </summary>
        bool IsInputAwaitedOnLastText { get; }
    }
}