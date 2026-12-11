using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.Utility.Identity;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using KillChord.Runtime.Domain.OutGame.SkillTree.ValueObject;

namespace KillChord.Runtime.InfraStructure.OutGame.SkillTree
{
    /// <summary>
    ///     スキルノードと、対応するUI Toolkit側の要素名、
    ///     来ている方向の接続線要素名、行く方向の接続線要素名の紐づきを格納する。
    /// </summary>
    [CreateAssetMenu(fileName = "SkillNodeBindData", menuName = "SymphonyDev/SkillTree/SkillNodeBindData")]
    public class SkillNodeBindData : ScriptableObject
    {
        /// <summary> 対応するスキルノードのIDを取得する。 </summary>
        public SkillNodeId SkillNodeId => new SkillNodeId(_skillNodeId.Id);

        /// <summary> UI Toolkit上の要素名。 </summary>
        public string NodeName => _nodeName;

        /// <summary> 来ている方向の接続線の要素名。 </summary>
        public IReadOnlyList<string> FromConnNames => _fromConnNames;

        /// <summary> 次に行ける接続線の要素名。 </summary>
        public IReadOnlyList<string> ToConnNames => _toConnNames;

        [SerializeField, FormerlySerializedAs("NodeName"), Tooltip("UI Toolkit上の要素名。")]
        private string _nodeName;
        [SerializeField, FormerlySerializedAs("FromConnNames"), Tooltip("来ている方向の接続線の要素名。")]
        private string[] _fromConnNames;
        [SerializeField, FormerlySerializedAs("ToConnNames"), Tooltip("次に行ける接続線の要素名。")]
        private string[] _toConnNames;

        [SerializeField, Tooltip("対応するスキルノードのID。")]
        [SourceDataCollection("SkillNode")]
        private DataID _skillNodeId;
    }
}