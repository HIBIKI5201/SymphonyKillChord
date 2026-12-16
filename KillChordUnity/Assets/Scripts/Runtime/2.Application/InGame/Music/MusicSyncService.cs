using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Utility.Collections;
using KillChord.Runtime.Utility.Constant;
using KillChord.Runtime.Utility.Diagnostics;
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

            double previousGaugeStart = _gaugeStartPlayTime.Value;
            _gaugeStartPlayTime = MusicTimingCalculator.CalculateRefreshedGaugeStartTime(
                previousGaugeStart,
                _currentPlayTime,
                _rhythmDefinition.BarLength);

            // 揃えた位置も同じ小節数だけ進め、ゲージの始まりとの関係を保つ。
            _lastQuantizedPlayTime += _gaugeStartPlayTime.Value - previousGaugeStart;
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
            _lastQuantizedPlayTime = null;
            _currentPlayTime = 0d;
        }

        /// <summary>
        ///     ゲージ基準を現在時刻へ戻し、履歴があれば破棄してタイムアウトを通知する。
        /// </summary>
        private void TimeOutRhythm()
        {
            _gaugeStartPlayTime = _currentPlayTime;
            _lastQuantizedPlayTime = null;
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
            return GetBeatTypeAt(_currentPlayTime, out isJustHit);
        }

        /// <summary>
        ///     指定した再生時間に押したときの拍種とジャスト成否を、副作用なく取得する。
        /// </summary>
        /// <param name="playTime"> 押した時点の再生時間（秒）。 </param>
        /// <param name="isJustHit"> ジャスト範囲内の場合はtrue。 </param>
        /// <returns> 拍の種類。 </returns>
        public BeatType GetBeatTypeAt(double playTime, out bool isJustHit)
        {
            isJustHit = false;
            if (!_gaugeStartPlayTime.HasValue
                || playTime < _rhythmDefinition.BeatOffsetSeconds)
            {
                return BeatType.One;
            }

            // 小節末尾へクランプすると1拍のジャストが永続するため、実際の経過を使う。
            float barProgress = CalculateBarProgress(playTime);
            if (_rhythmJudgmentDefinition.TryResolveJustBeatType(barProgress, out BeatType beatType))
            {
                isJustHit = true;
                return beatType;
            }

            return _rhythmJudgmentDefinition.TryResolveBeatType(Math.Min(1f, barProgress), out beatType)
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
        ///     記録時刻はクオンタイズした位置にする。ゲージの基準は、その位置から押した時刻へ半分だけ寄せる。
        /// </summary>
        /// <param name="actionType"> アクションの種類。 </param>
        /// <param name="beatType"> 拍の種類。 </param>
        /// <param name="playTime"> 押した時点の再生時間（秒）。 </param>
        public void RegisterBattleActionHistory(BattleActionType actionType, BeatType beatType, double playTime)
        {
            float barProgress = CalculateBarProgress(playTime);

            // 押した時刻のままだとずれが次の基準へ積み重なるため、揃えた位置を別に覚えて毎回そこから求める。
            double quantizedPlayTime = QuantizeInput(playTime, barProgress, out bool isJustPosition);
            double errorSeconds = playTime - quantizedPlayTime;
            double gaugeStartPlayTime = quantizedPlayTime + MusicTimingCalculator.CalculateCarriedErrorSeconds(
                errorSeconds,
                _rhythmJudgmentDefinition.JustHalfWidthBarCount * _rhythmDefinition.BarLength);

            _rhythmInputBuffer.Enqueue(beatType, (float)quantizedPlayTime, actionType);
            _lastQuantizedPlayTime = quantizedPlayTime;
            _gaugeStartPlayTime = gaugeStartPlayTime;

            DevLog.Log(
                $"[RhythmInput] {actionType} 拍種={beatType} 判定={(isJustPosition ? "Just" : "Just以外")} "
                + $"押した時刻={playTime:F3}s({ToBeatCount(playTime):F3}拍) "
                + $"クオンタイズ={quantizedPlayTime:F3}s({ToBeatCount(quantizedPlayTime):F3}拍・{(isJustPosition ? "Justの位置" : "最寄りの8分割/6分割")}) "
                + $"ずれ={ToMilliseconds(errorSeconds):+0.0;-0.0;0.0}ms ゲージ進捗={barProgress:F4}小節 "
                + $"次のゲージの始まり={gaugeStartPlayTime:F3}s(引き継ぎ={ToMilliseconds(gaugeStartPlayTime - quantizedPlayTime):+0.0;-0.0;0.0}ms) "
                + $"入力時刻の補正={ToMilliseconds(playTime - _currentPlayTime):+0.0;-0.0;0.0}ms");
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
            return CalculateBarProgress(_currentPlayTime);
        }

        private const int BUFFER_SIZE = 64;
        private const double PLAYBACK_REWIND_TOLERANCE_SECONDS = 0.01d;
        private readonly RhythmInputBuffer _rhythmInputBuffer;
        private RhythmDefinition _rhythmDefinition;
        private readonly RhythmJudgmentDefinition _rhythmJudgmentDefinition;
        private readonly PriorityQueue<ScheduledAction, double> _scheduledActions = new();
        private double _currentPlayTime;
        /// <summary> 判定とゲージの基準の時刻（秒）。揃えた位置から、押した時刻へ半分だけ寄せてある。 </summary>
        private double? _gaugeStartPlayTime;
        /// <summary> 直前の入力をクオンタイズした位置（秒）。入力が無いとき、タイムアウトの後はnull。 </summary>
        private double? _lastQuantizedPlayTime;

        /// <summary>
        ///     押した時刻を拍の位置へ揃える。
        ///     ジャストなら、直前に揃えた位置からその拍種の長さだけ進めた位置にし、近くの別の分割へ吸われないようにする。
        ///     それ以外は、曲の8分割・6分割のうち最も近い位置にする。
        /// </summary>
        /// <param name="playTime"> 押した時点の再生時間（秒）。 </param>
        /// <param name="barProgress"> 押した時点のゲージの進捗（小節数）。 </param>
        /// <param name="isJustPosition"> ジャストの位置へ揃えた場合はtrue。 </param>
        /// <returns> 揃えた位置（秒）。 </returns>
        private double QuantizeInput(double playTime, float barProgress, out bool isJustPosition)
        {
            isJustPosition = _rhythmJudgmentDefinition.TryResolveJustCenter(barProgress, out double justBarProgress)
                && _lastQuantizedPlayTime.HasValue;
            return isJustPosition
                ? _lastQuantizedPlayTime.Value + justBarProgress * _rhythmDefinition.BarLength
                : MusicTimingCalculator.QuantizePlayTime(_rhythmDefinition, playTime);
        }

        /// <summary>
        ///     ゲージの基準から指定した再生時間までの経過を、小節数で求める。
        /// </summary>
        /// <param name="playTime"> 再生時間（秒）。 </param>
        /// <returns> 0以上の小節数。基準が無いときは0。 </returns>
        private float CalculateBarProgress(double playTime)
        {
            if (!_gaugeStartPlayTime.HasValue)
            {
                return 0f;
            }

            double elapsedBarCount = _rhythmDefinition.CalculateElapsedBarCount(playTime - _gaugeStartPlayTime.Value);

            // 再生位置の巻き戻し等で負値になった場合は小節頭として扱う。
            return elapsedBarCount > 0d ? (float)elapsedBarCount : 0f;
        }

        /// <summary>
        ///     ログ用に、再生時間を曲の頭からの通しの拍数へ換算する。
        /// </summary>
        /// <param name="playTime"> 再生時間（秒）。 </param>
        /// <returns> 通しの拍数。 </returns>
        private double ToBeatCount(double playTime)
        {
            return _rhythmDefinition.CalculateElapsedBarCount(playTime - _rhythmDefinition.BeatOffsetSeconds)
                * MusicConstants.STANDARD_BEATS_PER_BAR;
        }

        /// <summary>
        ///     ログ用に、秒をミリ秒へ換算する。
        /// </summary>
        /// <param name="seconds"> 秒数。 </param>
        /// <returns> ミリ秒数。 </returns>
        private static double ToMilliseconds(double seconds)
        {
            return seconds * 1000d;
        }
    }
}
