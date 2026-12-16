using System;

namespace KillChord.Runtime.Domain.InGame.Battle
{
    /// <summary>
    ///     回避で攻撃範囲を出てから、その攻撃が来るまでをジャスト回避と認める猶予時間（秒）を表す値オブジェクト。
    /// </summary>
    public readonly struct JustDodgeGraceTime
    {
        /// <summary>
        ///     猶予時間を指定して生成する。負の値や有限でない値は例外を投げる。
        /// </summary>
        /// <param name="value"> 猶予時間（秒）。0の場合は、範囲の外へ出た回避をジャスト回避にしない。 </param>
        public JustDodgeGraceTime(float value)
        {
            if (!float.IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "猶予時間には0以上の有限の値を指定する。");
            }

            Value = value;
        }

        /// <summary> 猶予時間（秒）。 </summary>
        public float Value { get; }
    }
}
