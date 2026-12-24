using KillChord.Training.Capstone.Application;
using UnityEngine;

namespace KillChord.Training.Capstone.Infrastructure
{
    /// <summary>
    ///     Unity の乱数を使う実装。
    /// </summary>
    public sealed class UnityRandomGateway : IRandomGateway
    {
        /// <inheritdoc />
        public float GetValue()
        {
            // Random.value は1を含むため、1未満に収める。
            return Mathf.Min(Random.value, MAX_VALUE);
        }

        private const float MAX_VALUE = 0.999999f;
    }
}
