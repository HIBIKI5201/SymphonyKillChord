using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Music
{
    /// <summary>
    ///     メトロノーム型のリズムUIで課題を出している間、攻撃の拍子とジャスト成否を振り子の位置で決めるクラスです。
    ///     <para>
    ///         ジャストの音・振動・コンボ・成否の表示は、すべて攻撃の判定を使います。
    ///         画面の振り子と同じ基準で攻撃そのものを判定し、見た目と結果がずれないようにします。
    ///     </para>
    /// </summary>
    public sealed class RhythmClockAttackJudge : IAttackRhythmJudge
    {
        /// <summary>
        ///     リズムUIの状態と、今の課題の拍子を取る処理を指定して生成します。
        /// </summary>
        /// <param name="clockState"> メトロノーム型のリズムUIの状態です。 </param>
        /// <param name="targetBeatCountProvider"> 今の課題の拍子を返す処理です。課題がない場合はnullを返します。 </param>
        public RhythmClockAttackJudge(RhythmClockState clockState, Func<int?> targetBeatCountProvider)
        {
            _clockState = clockState ?? throw new ArgumentNullException(nameof(clockState));
            _targetBeatCountProvider = targetBeatCountProvider
                ?? throw new ArgumentNullException(nameof(targetBeatCountProvider));
        }

        /// <inheritdoc />
        public BeatType Judge(BeatType beatType, bool isJustHit, out bool isJudgedJustHit)
        {
            isJudgedJustHit = isJustHit;
            if (!_clockState.IsClockMode)
            {
                return beatType;
            }

            int? targetBeatCount = _targetBeatCountProvider.Invoke();
            if (!targetBeatCount.HasValue)
            {
                return beatType;
            }

            // 振り子が成功範囲の外なら、間隔ではジャストでも外れとして扱う。攻撃の種類は間隔の拍子のままにする。
            if (!_clockState.IsOnMark(targetBeatCount.Value))
            {
                isJudgedJustHit = false;
                return beatType;
            }

            // 成功範囲の中では課題の拍子の攻撃にし、さらに狭いジャスト範囲に入ったときだけジャストにする。
            isJudgedJustHit = _clockState.IsJust(targetBeatCount.Value);
            return (BeatType)targetBeatCount.Value;
        }

        private readonly RhythmClockState _clockState;
        private readonly Func<int?> _targetBeatCountProvider;
    }
}
