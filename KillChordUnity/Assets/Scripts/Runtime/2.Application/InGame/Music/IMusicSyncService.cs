using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using System;
using System.Threading;

namespace KillChord.Runtime.Application.InGame.Music
{
    /// <summary>
    ///     音楽同期およびアクション予約を管理するサービスのインターフェース。
    /// </summary>
    public interface IMusicSyncService
    {
        /// <summary> 入力履歴がリズムタイムアウトで破棄されたときに通知します。 </summary>
        event Action OnRhythmTimedOut;

        /// <summary> ロジックとガイドが共有するリズム判定定義。 </summary>
        RhythmJudgmentDefinition RhythmJudgmentDefinition { get; }

        /// <summary>
        ///     更新処理を行い、予約されたアクションを実行する。
        /// </summary>
        /// <param name="playTime"> 再生時間。 </param>
        void Update(double playTime);

        /// <summary>
        ///     再生終了・巻き戻し時に履歴、予約とゲージ基準を通知なしで破棄する。
        /// </summary>
        void ResetPlayback();

        /// <summary>
        ///     曲のビート同期情報からBPMが分かったときに、リズムの定義を置き換える。
        /// </summary>
        /// <param name="rhythmDefinition"> 新しいリズムの定義。 </param>
        void SetRhythmDefinition(RhythmDefinition rhythmDefinition);

        /// <summary>
        ///     ジャスト回避の報酬として、入力履歴を残したままリズムタイムアウトまでの猶予を戻す。
        /// </summary>
        void ExtendRhythmTimeout();

        /// <summary>
        ///     履歴の長さを取得する。
        /// </summary>
        /// <returns> 履歴の数。 </returns>
        int GetHistoryLength();

        /// <summary>
        ///     直前のアクション入力から次の小節までの進捗を取得する。
        /// </summary>
        /// <returns> 0〜1の進捗。 </returns>
        float GetBarProgress();

        /// <summary>
        ///     直前のアクション入力からの経過を小節長で正規化した進捗を、上限なしで取得する。
        ///     1小節を超えた超過分を表示に使いたい場合に使用する。
        /// </summary>
        /// <returns> 0以上の進捗。1で1小節経過。 </returns>
        float GetBarProgressUnclamped();

        /// <summary>
        ///     拍の種類履歴を取得する。
        /// </summary>
        /// <returns> 拍の種類スパン。 </returns>
        ReadOnlySpan<BeatType> GetBeatTypeHistory();

        /// <summary>
        ///     音源再生時間を基準とした拍のタイミング履歴を取得する。
        /// </summary>
        /// <returns> タイミングスパン。 </returns>
        ReadOnlySpan<float> GetBeatTypeTiming();

        /// <summary>
        ///     アクション履歴を取得する。
        /// </summary>
        /// <returns> アクション種類スパン。 </returns>
        ReadOnlySpan<BattleActionType> GetActionHistory();

        /// <summary>
        ///     将来実行するアクションを予約する。
        /// </summary>
        /// <param name="accurateBeat"> 正確な拍。 </param>
        /// <param name="timing"> 実行タイミング。 </param>
        /// <param name="action"> 実行アクション。 </param>
        /// <param name="ct"> キャンセルトークン。 </param>
        /// <returns> 実行される音源再生時間（秒）。 </returns>
        double RegisterAction(
            double accurateBeat,
            ExecuteRequestTiming timing,
            Action action,
            CancellationToken ct);

        /// <summary>
        ///     被弾など拍を判定できない状況になったとき、リズムタイムアウトと同じ扱いで入力履歴を破棄する。
        /// </summary>
        void ForceRhythmTimeout();

        /// <summary>
        ///     現在の拍種とジャスト成否を、副作用なく取得する。
        /// </summary>
        /// <param name="isJustHit"> ジャスト範囲内の場合はtrue。 </param>
        /// <returns> 拍の種類。 </returns>
        BeatType GetCurrentBeatType(out bool isJustHit);

        /// <summary>
        ///     指定した再生時間に押したときの拍種とジャスト成否を、副作用なく取得する。
        /// </summary>
        /// <param name="playTime"> 押した時点の再生時間（秒）。 </param>
        /// <param name="isJustHit"> ジャスト範囲内の場合はtrue。 </param>
        /// <returns> 拍の種類。 </returns>
        BeatType GetBeatTypeAt(double playTime, out bool isJustHit);

        /// <summary>
        ///     アクション履歴を登録する。
        /// </summary>
        /// <param name="actionType"> アクションの種類。 </param>
        /// <param name="beatType"> 拍の種類。 </param>
        /// <param name="playTime"> 押した時点の再生時間（秒）。 </param>
        void RegisterBattleActionHistory(BattleActionType actionType, BeatType beatType, double playTime);
    }
}
