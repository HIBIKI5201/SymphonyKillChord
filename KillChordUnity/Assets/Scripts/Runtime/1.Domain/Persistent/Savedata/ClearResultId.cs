using System;

namespace KillChord.Runtime.Domain.Persistent.Savedata
{
    /// <summary>
    ///     1回のステージクリア結果を識別する値型オブジェクト。
    ///     <para>
    ///         同じクリア結果の保存が再送・同時呼び出しされても、報酬と進行を一度だけ反映するために使う。
    ///         ステージの再生（戦闘1回・シナリオ1回）ごとに新しく発行する。
    ///     </para>
    /// </summary>
    public readonly struct ClearResultId : IEquatable<ClearResultId>
    {
        /// <summary>
        ///     クリア結果IDを初期化する。
        /// </summary>
        /// <param name="value"> クリア結果IDの文字列。空白のみは使えない。 </param>
        /// <exception cref="ArgumentException"> 値が空または空白のみの場合。 </exception>
        public ClearResultId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("クリア結果IDに空の値は使用できません。", nameof(value));
            }

            _value = value;
        }

        /// <summary> クリア結果IDの文字列。未初期化の場合は空文字。 </summary>
        public string Value => _value ?? string.Empty;

        /// <summary> 未初期化（default）の場合はtrue。 </summary>
        public bool IsEmpty => string.IsNullOrEmpty(_value);

        /// <summary>
        ///     新しいクリア結果IDを発行する。
        /// </summary>
        /// <returns> 重複しないクリア結果ID。 </returns>
        public static ClearResultId Create()
        {
            return new ClearResultId(Guid.NewGuid().ToString("N"));
        }

        /// <summary>
        ///     クリア結果IDの等値比較を行う。
        /// </summary>
        /// <param name="other"> 比較対象のクリア結果ID。 </param>
        /// <returns> 等しい場合はtrue。 </returns>
        public bool Equals(ClearResultId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        /// <summary>
        ///     クリア結果IDの等値比較を行う。
        /// </summary>
        /// <param name="obj"> 比較対象のオブジェクト。 </param>
        /// <returns> 等しい場合はtrue。 </returns>
        public override bool Equals(object obj)
        {
            return obj is ClearResultId other && Equals(other);
        }

        /// <summary>
        ///     クリア結果IDのハッシュコードを取得する。
        /// </summary>
        /// <returns> ハッシュコード。 </returns>
        public override int GetHashCode()
        {
            return StringComparer.Ordinal.GetHashCode(Value);
        }

        /// <summary>
        ///     クリア結果IDの文字列表現を取得する。
        /// </summary>
        /// <returns> クリア結果IDの文字列。 </returns>
        public override string ToString()
        {
            return Value;
        }

        private readonly string _value;
    }
}
