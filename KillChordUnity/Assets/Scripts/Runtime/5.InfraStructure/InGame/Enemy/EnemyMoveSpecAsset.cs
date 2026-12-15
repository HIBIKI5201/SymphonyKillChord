using KillChord.Runtime.Utility.Constant;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.InGame.Enemy
{
    /// <summary>
    ///     敵移動のデータを保持するScriptableObject。
    /// </summary>
    [CreateAssetMenu(fileName = nameof(EnemyMoveSpecAsset), menuName = PathConst.CREATE_ASSET_MENU_PATH + "Enemy/" + nameof(EnemyMoveSpecAsset))]
    public class EnemyMoveSpecAsset : ScriptableObject
    {
        /// <summary> 移動速度 </summary>
        public float MoveSpeed => _moveSpeed;
        /// <summary> 最小攻撃距離 </summary>
        public float AttackRangeMin => _attackRangeMin;
        /// <summary> 最大攻撃距離 </summary>
        public float AttackRangeMax => _attackRangeMax;
        /// <summary> 攻撃判定の半径(m)。0なら太さのないレイで判定します。 </summary>
        public float AttackHitRadius => _attackHitRadius;

        [SerializeField, Tooltip("移動速度")] private float _moveSpeed;
        [SerializeField, Tooltip("最小攻撃距離")] private float _attackRangeMin;
        [SerializeField, Tooltip("最大攻撃距離")] private float _attackRangeMax;
        [SerializeField, Min(0f), Tooltip("攻撃判定の半径(m)。0なら太さのないレイで判定する。")]
        private float _attackHitRadius;
    }
}

