using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.InGame.Mission;

namespace KillChord.DebugWorld.Battle
{
    /// <summary>
    ///     裏世界から出撃した戦闘で、遊ぶミッションを差し替えてセーブを止めるクラスです。
    ///     <para> 敵Waveはステージのものをそのまま使います。 </para>
    /// </summary>
    public sealed class DebugMissionOverrides : IMissionDefinitionOverride, ISaveSuppression
    {
        /// <summary>
        ///     代わりに遊ぶミッションのIDを指定して生成します。
        /// </summary>
        /// <param name="missionId"> 代わりに遊ぶミッションのIDです。 </param>
        public DebugMissionOverrides(MissionId missionId)
        {
            MissionId = missionId;
        }

        /// <inheritdoc />
        public MissionId MissionId { get; }

        /// <summary> 裏世界の戦闘は常にセーブを止めます。 </summary>
        public bool IsSaveSuppressed => true;
    }
}
