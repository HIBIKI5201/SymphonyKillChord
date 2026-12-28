using System;

namespace KillChord.Runtime.Domain.Persistent.Achievement
{
    /// <summary>
    ///     実績を識別するIDを表す値型オブジェクト。
    ///     <para> 値は「ACH_」で始まる文字列で、SteamのAPI名と同じものを使う。 </para>
    /// </summary>
    public readonly struct AchievementId : IEquatable<AchievementId>
    {
        /// <summary>
        ///     実績IDを初期化する。
        /// </summary>
        /// <param name="value"> 実績IDの文字列。空白のみは使えない。 </param>
        /// <exception cref="ArgumentException"> 値が空または空白のみの場合。 </exception>
        public AchievementId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("実績IDに空の値は使用できません。", nameof(value));
            }

            _value = value.Trim();
        }

        /// <summary> 実績IDの文字列。未初期化の場合は空文字。 </summary>
        public string Value => _value ?? string.Empty;

        /// <summary>
        ///     実績IDの等値比較を行う。
        /// </summary>
        /// <param name="other"> 比較対象の実績ID。 </param>
        /// <returns> 等しい場合はtrue。 </returns>
        public bool Equals(AchievementId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        /// <summary>
        ///     実績IDの等値比較を行う。
        /// </summary>
        /// <param name="obj"> 比較対象のオブジェクト。 </param>
        /// <returns> 等しい場合はtrue。 </returns>
        public override bool Equals(object obj)
        {
            return obj is AchievementId other && Equals(other);
        }

        /// <summary>
        ///     実績IDのハッシュコードを取得する。
        /// </summary>
        /// <returns> ハッシュコード。 </returns>
        public override int GetHashCode()
        {
            return StringComparer.Ordinal.GetHashCode(Value);
        }

        /// <summary>
        ///     実績IDの文字列表現を取得する。
        /// </summary>
        /// <returns> 実績IDの文字列。 </returns>
        public override string ToString()
        {
            return Value;
        }

        private readonly string _value;
    }
}
