using KillChord.Runtime.Utility.Constant;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.InGame.Enemy.Boss
{
    /// <summary>
    ///     ボスの攻撃定義の集合。
    /// </summary>
    [CreateAssetMenu(fileName = "BossAttackEntryRepository", menuName = PathConst.CREATE_ASSET_MENU_PATH + "Enemy/" + nameof(BossAttackEntryRepository))]
    public class BossAttackEntryRepository : ScriptableObject
    {
        /// <summary> ボスの攻撃の一覧。 </summary>
        public BossAttackEntryAsset[] AttackEntries => _attackEntries;
        [SerializeField, Tooltip("ボスの攻撃の一覧。")] private BossAttackEntryAsset[] _attackEntries;

#if UNITY_EDITOR
        /// <summary>
        ///     未設定の攻撃が含まれていないかを確認する。
        /// </summary>
        private void OnValidate()
        {
            if (_attackEntries == null) return;
            for (int i = 0; i < _attackEntries.Length; i++)
            {
                if (_attackEntries[i] == null)
                    Debug.LogWarning($"[{nameof(BossAttackEntryRepository)}] [{name}] _attackEntries[{i}] が未設定です。");
            }
        }
#endif
    }
}

