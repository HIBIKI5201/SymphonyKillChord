using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Utility.Collections;
using System;
using System.Threading;

namespace KillChord.Runtime.Application.InGame.Music
{
    /// <summary>
    ///     音楽との同期およびアクションの実行予約を管理するサービス。
    /// </summary>
    public class MusicSyncService : IMusicSyncService
    {
        /// <summary>
        ///     新しいサービスを生成する。
        /// </summary>
        /// <param name="rhythmDefinition"> リズムの定義。 </param>
        /// <param name="rhythmJudgmentDefinition"> リズム判定の定義。 </param>
        public MusicSyncService(
            RhythmDefinition rhythmDefinition,
            RhythmJudgmentDefinition rhythmJudgmentDefinition)
        {
            _rhythmInputBuffer = new(BUFFER_SIZE);
            _rhythmDefinition = rhythmDefinition;
            _rhythmJudgmentDefinition = rhythmJudgmentDefinition;
            _scheduledActions = new PriorityQueue<ScheduledAction, double>();
        }

        /// <summary> 入力履歴がリズムタイムアウトで破棄されたときに通知します。 </summary>
        public event Action OnRhythmTimedOut;

        /// <summary> ロジックとガイドが共有するリズム判定定義。 </summary>
        public RhythmJudgmentDefinition RhythmJudgmentDefinition => _rhythmJudgmentDefinition;

        /// <summary>
        ///     毎フレームの更新処理を行い、予約されたアクションを実行する。
        /// </summary>
        /// <param name="playTime"> 現在の再生時間。 </param>
        public void Update(double playTime)
        {
            if (double.IsNaN(playTime) || double.IsInfinity(playTime))
            {
                ResetPlayback();
                return;
            }

            // 負の判定オフセットは曲の先頭で0へ留め、予約まで破棄しない。
            double nextPlayTime = Math.Max(0d, playTime);

            if (nextPlayTime + PLAYBACK_REWIND_TOLERANCE_SECONDS < _currentPlayTime)
            {
                ResetPlayback();
            }

            _currentPlayTime = nextPlayTime;

            // 履歴の消去後も音楽時間を基準に周回する。成立フレームでは必ず中心へ戻す。
            if (_gaugeStartPlayTime.HasValue
                && _currentPlayTime - _gaugeStartPlayTime.Value
                    >= _rhythmDefinition.BarLength * _rhythmJudgmentDefinition.TimeoutBarCount)
            {
                TimeOutRhythm();
            }

            while (_scheduledActions.TryPeek(out var actionData, out double executeTime))
            {
                if (actionData.CancellationToken.IsCancellationRequested)
                {
                    _scheduledActions.Dequeue();
                    continue;
                }

                if (executeTime <= _currentPlayTime)
                {
                    _scheduledActions.Dequeue();
                    actionData.Action?.Invoke();
                    continue;
                }

                break;
            }
        }

        /// <summary>
        ///     被弾など拍を判定できない状況になったとき、リズムタイムアウトと同じ扱いで入力履歴を破棄する。
        ///     まだ入力が無い場合は何もしない。
        /// </summary>
        public void ForceRhythmTimeout()
        {
            if (!_gaugeStartPlayTime.HasValue)
            {
                return;
            }

            TimeOutRhythm();
        }

        /// <summary>
        ///     ジャスト回避の報酬として、入力履歴を残したままリズムタイムアウトまでの猶予を戻す。
        ///     ゲージ基準を小節単位で進めるため、拍種の判定の位相は変わらない。履歴が無い場合は何もしない。
        /// </summary>
        public void ExtendRhythmTimeout()
        {
            if (!_gaugeStartPlayTime.HasValue || _rhythmInputBuffer.Count == 0)
            {
                return;
            }

            _gaugeStartPlayTime = MusicTimingCalculator.CalculateRefreshedGaugeStartTime(
                _gaugeStartPlayTime.Value,
                _currentPlayTime,
                _rhythmDefinition.BarLength);
        }

        /// <summary>
        ///     曲のビート同期情報からBPMが分かったときに、リズムの定義を置き換える。
        /// </summary>
        /// <param name="rhythmDefinition"> 新しいリズムの定義。 </param>
        public void SetRhythmDefinition(RhythmDefinition rhythmDefinition)
        {
            // 既定値（BPMが0）の定義では拍の長さが求まらないため、置き換えない。
            if (rhythmDefinition.Bpm <= 0d)
            {
                return;
            }

            _rhythmDefinition = rhythmDefinition;
        }

        /// <summary>
        ///     再生終了・巻き戻し時に履歴、予約とゲージ基準を通知なしで破棄する。
        /// </summary>
        public void ResetPlayback()
        {
            _rhythmInputBuffer.Clear();
            _scheduledActions.Clear();
            _gaugeStartPlayTime = null;
            _currentPlayTime = 0d;
        }

        /// <summary>
        ///     ゲージ基準を現在時刻へ戻し、履歴があれば破棄してタイムアウトを通知する。
        /// </summary>
        private void TimeOutRhythm()
        {
            _gaugeStartPlayTime = _currentPlayTime;
            if (_rhythmInputBuffer.Count > 0)
            {
                _rhythmInputBuffer.Clear();
                OnRhythmTimedOut?.Invoke();
            }
        }

        /// <summary>
        ///     履歴の長さを取得する。
        /// </summary>
        /// <returns> 履歴の数。 </returns>
        public int GetHistoryLength()
        {
            return _rhythmInputBuffer.Count;
        }

        /// <summary>
        ///     現在の入力タイミングにおける拍種とジャスト成否を、副作用なく取得する。
        /// </summary>
        /// <param name="isJustHit"> ジャスト範囲内の場合はtrue。 </param>
        /// <returns> 拍の種類。 </returns>
        public BeatType GetCurrentBeatType(out bool isJustHit)
        {
            isJustHit = false;
            if (!_gaugeStartPlayTime.HasValue
                || _currentPlayTime < _rhythmDefinition.BeatOffsetSeconds)
            {
                return BeatType.One;
            }

            // 小節末尾へクランプすると1拍のジャストが永続するため、実際の経過を使う。
            if (_rhythmJudgmentDefinition.TryResolveJustBeatType(GetBarProgressUnclamped(), out BeatType beatType))
            {
                isJustHit = true;
                return beatType;
            }

            return _rhythmJudgmentDefinition.TryResolveBeatType(GetBarProgress(), out beatType)
                ? beatType
                : BeatType.One;
        }

        /// <summary>
        ///     拍の種類の履歴を取得する。
        /// </summary>
        /// <returns> 拍の種類の読み取り専用スパン。 </returns>
        public ReadOnlySpan<BeatType> GetBeatTypeHistory()
        {
            return _rhythmInputBuffer.GetHistoryBeatType();
        }

        /// <summary>
        ///     拍のタイミングの履歴を取得する。
        /// </summary>
        /// <returns> タイミングの読み取り専用スパン。 </returns>
        public ReadOnlySpan<float> GetBeatTypeTiming()
        {
            return _rhythmInputBuffer.GetHistoryTiming();
        }

        /// <summary>
        ///     アクションの履歴を取得する。
        /// </summary>
        /// <returns> アクション種類の読み取り専用スパン。 </returns>
        public ReadOnlySpan<BattleActionType> GetActionHistory()
        {
            return _rhythmInputBuffer.GetHistoryActionType();
        }

        /// <summary>
        ///     将来の特定のタイミングで実行するアクションを予約する。
        /// </summary>
        /// <param name="accurateBeat"> 現在の正確な拍。 </param>
        /// <param name="timing"> 実行するタイミング指定。 </param>
        /// <param name="action"> 実行するアクション。 </param>
        /// <param name="ct"> キャンセルトークン。 </param>
        /// <returns> 実行される音源再生時間（秒）。 </returns>
        public double RegisterAction(
            double accurateBeat,
            ExecuteRequestTiming timing,
            Action action,
            CancellationToken ct)
        {
            double executeTime = MusicTimingCalculator.CalculateExecutionTime(_rhythmDefinition, timing, accurateBeat);
            _scheduledActions.Enqueue(new ScheduledAction(action, ct), executeTime);
            return executeTime;
        }

        /// <summary>
        ///     バトルアクションの履歴を登録する。
        ///     記録時刻とゲージの基準は、曲の8拍子・6拍子のタイミングのうち最も近いものへクオンタイズする。
        /// </summary>
        /// <param name="actionType"> アクションの種類。 </param>
        /// <param name="beatType"> 拍の種類。 </param>
        public void RegisterBattleActionHistory(BattleActionType actionType, BeatType beatType)
        {
            // 押した時刻のままだとJust幅の中のずれが次の基準へ積み重なるため、曲の拍へ揃える。
            double quantizedPlayTime = MusicTimingCalculator.QuantizePlayTime(_rhythmDefinition, _currentPlayTime);
            _rhythmInputBuffer.Enqueue(beatType, (float)quantizedPlayTime, actionType);
            _gaugeStartPlayTime = quantizedPlayTime;
        }

        /// <summary>
        ///     入力または無入力周回の基準から、1小節までの進捗を取得する。
        /// </summary>
        /// <returns> 0〜1の進捗。 </returns>
        public float GetBarProgress()
        {
            return Math.Min(1f, GetBarProgressUnclamped());
        }

        /// <summary>
        ///     入力または無入力周回の基準からの経過を小節数として取得する。
        ///     ゲージのタイムアウト位置まで表示するため、1小節で打ち切らない。
        /// </summary>
        /// <returns> 0以上の進捗。1で1小節経過。 </returns>
        public float GetBarProgressUnclamped()
        {
            if (!_gaugeStartPlayTime.HasValue)
            {
                return 0f;
            }

            double elapsedSeconds = _currentPlayTime - _gaugeStartPlayTime.Value;
            double elapsedBarCount = _rhythmDefinition.CalculateElapsedBarCount(elapsedSeconds);

            // 再生位置の巻き戻し等で負値になった場合は小節頭として扱う。
            return elapsedBarCount > 0d ? (float)elapsedBarCount : 0f;
        }

        private const int BUFFER_SIZE = 64;
        private const double PLAYBACK_REWIND_TOLERANCE_SECONDS = 0.01d;
        private readonly RhythmInputBuffer _rhythmInputBuffer;
        private RhythmDefinition _rhythmDefinition;
        private readonly RhythmJudgmentDefinition _rhythmJudgmentDefinition;
        private readonly PriorityQueue<ScheduledAction, double> _scheduledActions = new();
        private double _currentPlayTime;
        private double? _gaugeStartPlayTime;

    }
}
