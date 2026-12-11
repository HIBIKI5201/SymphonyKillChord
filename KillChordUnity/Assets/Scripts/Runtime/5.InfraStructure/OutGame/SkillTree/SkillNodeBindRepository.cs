using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.InfraStructure.Repository;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using KillChord.Runtime.Domain.OutGame.SkillTree.ValueObject;

namespace KillChord.Runtime.InfraStructure.OutGame.SkillTree
{
    /// <summary>
    ///     スキルノードに対応するデータを纏めたリポジトリー。
    /// </summary>
    [CreateAssetMenu(fileName = "SkillNodeBindRepository", menuName = "SymphonyDev/SkillTree/SkillNodeBindRepository")]
    public class SkillNodeBindRepository : ScriptableObjectRepositoryBase<SkillNodeId, SkillNodeBindData, SkillNodeBindData>
    {
        /// <summary> スキルノードの対応データ一覧。 </summary>
        public IReadOnlyList<SkillNodeBindData> SkillNodeBinds => _skillNodeBinds;

        /// <summary>
        ///     スキルノードのIDで対応するスキルノードデータを取得する。
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public SkillNodeBindData FindById(SkillNodeId id)
        {
            return TryFind(id, out SkillNodeBindData bind) ? bind : null;
        }

        /// <summary>
        ///     名前が一致するスキルノードの対応データを取得する。見つからない場合は null を返す。
        ///     呼び出し元はUIの要素名しか持たないため、名前の辞書を作って引く。
        /// </summary>
        public SkillNodeBindData FindByName(string name)
        {
            if (name == null)
            {
                return null;
            }

            EnsureNameMap();
            return _nameMap.TryGetValue(name, out SkillNodeBindData bind) ? bind : null;
        }

        /// <inheritdoc/>
        protected override IReadOnlyList<SkillNodeBindData> GetEntries() => _skillNodeBinds;

        /// <inheritdoc/>
        protected override void OnCacheInvalidated()
        {
            _nameMap = null;
        }

        [SerializeField, FormerlySerializedAs("SkillNodeBinds"), Tooltip("スキルノードの対応データ一覧。")]
        private SkillNodeBindData[] _skillNodeBinds;

        private Dictionary<string, SkillNodeBindData> _nameMap;

        /// <summary>
        ///     名前からスキルノードの対応データを引く辞書を作る。名前が重複する場合は先頭を使う。
        /// </summary>
        private void EnsureNameMap()
        {
            if (_nameMap != null)
            {
                return;
            }

            _nameMap = new Dictionary<string, SkillNodeBindData>();
            if (_skillNodeBinds == null)
            {
                return;
            }

            for (int i = 0; i < _skillNodeBinds.Length; i++)
            {
                SkillNodeBindData bind = _skillNodeBinds[i];
                if (bind == null || bind.NodeName == null || _nameMap.ContainsKey(bind.NodeName))
                {
                    continue;
                }

                _nameMap.Add(bind.NodeName, bind);
            }
        }

        /// <inheritdoc/>
        protected override bool TryBuild(SkillNodeBindData entry, out SkillNodeId id, out SkillNodeBindData value)
        {
            value = entry;
            id = entry.SkillNodeId;
            return true;
        }
    }
}
