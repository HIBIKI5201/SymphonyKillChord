using UnityEngine;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     ミニオンの見た目の設定。ゲームの強さに関わる値は入れない。
    /// </summary>
    [CreateAssetMenu(
        fileName = nameof(CharacterVisualConfig),
        menuName = "KillChord/Training/Capstone/" + nameof(CharacterVisualConfig))]
    public sealed class CharacterVisualConfig : ScriptableObject
    {
        /// <summary> 歩兵のマテリアル。 </summary>
        public Material FighterMaterial => _fighterMaterial;

        /// <summary> 移動を始めるときと止まるときの速さの変わり方。 </summary>
        public float Acceleration => _acceleration;

        [SerializeField, Tooltip("歩兵のマテリアル。仕様では赤色にする。")]
        private Material _fighterMaterial;

        [SerializeField, Min(1f), Tooltip("移動の加速度。大きいほどすぐに動き出し、すぐに止まる。")]
        private float _acceleration = 40f;
    }
}
