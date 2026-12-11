using UnityEngine;

namespace KillChord.Training.Basics.Configs
{
    /// <summary>
    ///     第4章 DI 演習で使う回転速度の初期値設定。外部へは読み取り専用プロパティのみ公開する（CG-070）。
    /// </summary>
    [CreateAssetMenu(fileName = "TrainingRotatorConfig", menuName = "KillChord/Training/Basics/TrainingRotatorConfig")]
    public sealed class TrainingRotatorConfig : ScriptableObject
    {
        [SerializeField]
        [Tooltip("TrainingCube_A の初期回転速度（度/秒）。")]
        private float _rotationSpeedA = 90f;

        [SerializeField]
        [Tooltip("TrainingCube_B の初期回転速度（度/秒）。")]
        private float _rotationSpeedB = -180f;

        public float RotationSpeedA => _rotationSpeedA;
        public float RotationSpeedB => _rotationSpeedB;
    }
}
