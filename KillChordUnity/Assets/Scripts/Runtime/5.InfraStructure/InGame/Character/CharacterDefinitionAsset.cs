using UnityEngine;
using KillChord.Runtime.InfraStructure.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Utility.Identity;

namespace KillChord.Runtime.InfraStructure.InGame.Character
{
    /// <summary>
    ///     キャラクターの基本的なデータを保持するScriptableObject。
    /// </summary>
    [CreateAssetMenu(fileName = nameof(CharacterDefinitionAsset),
    menuName = "KillChord/Character/CharacterDefinitionAsset")]
    /// <summary>
    ///     キャラクターの能力値などを定義するデータ。
    /// </summary>
    public class CharacterDefinitionAsset : ScriptableObject
    {
        /// <summary> キャラクター定義を一意に識別するIDを取得する。 </summary>
        public CharacterDefinitionId Id => new CharacterDefinitionId(_id.Id);

        /// <summary> キャラクター名を取得する。 </summary>
        public string CharacterName => _characterName;

        /// <summary> エディタのステータス表示に使う攻撃間隔(秒)を取得する。プレイヤーの攻撃硬直には使わない。 </summary>
        public float AttackInterval => _attackInterval;

        /// <summary> 最大HPを取得する。 </summary>
        public float MaxHealth => _maxHealth;

        /// <summary> 攻撃定義の配列を取得する。 </summary>
        public AttackDefinitionAsset[] AttackDefinitionAssets =>
            _attackDifinitions == null ? null : (AttackDefinitionAsset[])_attackDifinitions.Clone();

        /// <summary> キャラクターの攻撃の基本ダメージを取得する。 </summary>
        public int BaseDamage => _baseDamage;

        /// <summary> キャラクターの会心率を取得する。 </summary>
        public float CriticalChance => _criticalChance;

        /// <summary>
        ///     最初に設定された攻撃定義から会心ダメージ倍率を取得する。
        /// </summary>
        /// <param name="fallback"> 攻撃定義が無い場合に返す値。 </param>
        /// <returns> 会心ダメージ倍率。 </returns>
        public float GetPrimaryCriticalDamageMultiplier(float fallback)
        {
            AttackDefinitionAsset primaryAttack = FindPrimaryAttackDefinition();
            return primaryAttack == null ? fallback : primaryAttack.CriticalDamageMultiplier;
        }

        /// <summary>
        ///     最初に設定された攻撃定義から射程を取得する。
        /// </summary>
        /// <param name="fallback"> 攻撃定義が無い場合に返す値。 </param>
        /// <returns> 射程。 </returns>
        public float GetPrimaryAttackRange(float fallback)
        {
            AttackDefinitionAsset primaryAttack = FindPrimaryAttackDefinition();
            return primaryAttack == null ? fallback : primaryAttack.Range;
        }

        [SerializeField, SourceDataCollection("Character"), Tooltip("キャラクター定義を一意に識別するID。")]
        private DataID _id;

        [SerializeField, Tooltip("キャラクターの名前。")]
        private string _characterName;

        [SerializeField, Tooltip("エディタのステータス表示（攻撃速度）に使う攻撃間隔(秒)。プレイヤーの攻撃硬直には使わず、PlayerConfigの拍数で決まる。")]
        private float _attackInterval = 0.5f;

        [SerializeField, Tooltip("キャラクターの最大体力。")]
        private float _maxHealth;

        [SerializeField, Tooltip("キャラクターが使用する攻撃の定義リスト。")]
        private AttackDefinitionAsset[] _attackDifinitions;
        [SerializeField, Tooltip("キャラクターの攻撃の基本ダメージ。")]
        private int _baseDamage;

        [SerializeField, Range(0f, 1f),
        Tooltip("キャラクターの会心率。0〜1で指定する。プロジェクト ドキュメントの％表記とは単位が違うので注意（プロジェクト ドキュメントの「クリティカル率5」は 0.05 を指定）。" +
            "会心ダメージ倍率は武器ごとに攻撃定義側で設定する。")]
        private float _criticalChance;

        /// <summary>
        ///     攻撃定義のうち、最初に設定されているものを探す。
        /// </summary>
        /// <returns> 見つかった攻撃定義。無い場合はnull。 </returns>
        private AttackDefinitionAsset FindPrimaryAttackDefinition()
        {
            if (_attackDifinitions == null)
            {
                return null;
            }

            for (int i = 0; i < _attackDifinitions.Length; i++)
            {
                if (_attackDifinitions[i] != null)
                {
                    return _attackDifinitions[i];
                }
            }

            return null;
        }
    }
}

