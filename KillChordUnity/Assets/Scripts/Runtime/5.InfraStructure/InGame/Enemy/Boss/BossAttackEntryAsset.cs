using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Utility.Constant;
using System.Collections.Generic;
using UnityEngine;
using KillChord.Runtime.Domain.InGame.Enemy.Boss;

namespace KillChord.Runtime.InfraStructure.InGame.Enemy.Boss
{
    /// <summary>
    ///     ボスの攻撃を定義するクラス。
    /// </summary>
    [CreateAssetMenu(fileName = "BossAttackEntryAsset", menuName = PathConst.CREATE_ASSET_MENU_PATH + "Enemy/" + nameof(BossAttackEntryAsset))]
    public class BossAttackEntryAsset : ScriptableObject
    {
        /// <summary> ボスの攻撃の種類。 </summary>
        public BossAttackKind Kind => _kind;
        /// <summary> 攻撃の番号。 </summary>
        public int AttackIndex => _attackIndex;
        /// <summary> 攻撃のタイミングを決める音楽同期の設定。 </summary>
        public EnemyMusicSpecAsset MusicData => _musicData;
        /// <summary>
        ///     砲撃（Artillery）のとき、1回の攻撃で撃つ砲弾ごとの着弾タイミング。空の場合は砲弾プレハブの既定タイミングで1発撃つ。
        /// </summary>
        public IReadOnlyList<EnemyMusicSpecAsset> ShellDetonateMusicSpecs =>
            _shellDetonateMusicSpecs ?? System.Array.Empty<EnemyMusicSpecAsset>();

        [SerializeField, Tooltip("ボスの攻撃種別")] private BossAttackKind _kind;
        [SerializeField, Tooltip("攻撃定義インデックス")] private int _attackIndex;
        [SerializeField, Tooltip("攻撃の音楽同期情報")] private EnemyMusicSpecAsset _musicData;
        [SerializeField, Tooltip("砲撃のとき砲弾ごとの着弾タイミング。要素数が発射数。空の場合は砲弾プレハブの既定タイミングで1発")]
        private EnemyMusicSpecAsset[] _shellDetonateMusicSpecs;
    }
}

