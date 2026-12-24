using KillChord.Training.Capstone.Application;
using UnityEngine;

namespace KillChord.Training.Capstone.Infrastructure
{
    /// <summary>
    ///     Unity の経過時間を使う実装。
    /// </summary>
    public sealed class UnityTimeGateway : IBattleTimeGateway
    {
        /// <inheritdoc />
        public float DeltaTime => Time.deltaTime;
    }
}
