using System;

namespace KillChord.Runtime.Domain.InGame.Enemy
{
    /// <summary>
    ///     敵の種別を表すタグ。1体の敵が複数のタグを持てる。
    ///     処理の分岐（EnemyType）やプレハブの分岐ではなく、ミッション・演出・データ集計などで敵の種別を判別するために使う。
    /// </summary>
    [Flags]
    public enum EnemyTag
    {
        /// <summary> タグなし。 </summary>
        None = 0,
        /// <summary> 歩兵。 </summary>
        Infantry = 1 << 0,
        /// <summary> 砲兵。 </summary>
        Artillery = 1 << 1,
        /// <summary> ボス。 </summary>
        Boss = 1 << 2,
    }
}
