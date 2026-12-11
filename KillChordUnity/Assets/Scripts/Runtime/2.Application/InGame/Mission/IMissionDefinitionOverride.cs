using KillChord.Runtime.Domain.InGame.Mission;

namespace KillChord.Runtime.Application.InGame.Mission
{
    /// <summary>
    ///     選ばれたミッションの代わりに遊ぶミッションを指定します。
    ///     <para> 開発用の画面から、通常の経路では選べないミッションを試すときに登録します。 </para>
    /// </summary>
    public interface IMissionDefinitionOverride
    {
        /// <summary> 代わりに遊ぶミッションのIDです。 </summary>
        MissionId MissionId { get; }
    }
}
