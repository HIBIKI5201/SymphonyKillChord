using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.InGame.Mission
{
    /// <summary>
    ///     インゲームのUIを個別に出す・隠す目標ステップ進入時アクションのアセットです。
    /// </summary>
    [Serializable]
    public sealed class SetHudVisibilityStepEntryActionAsset : MissionStepEntryActionAssetBase
    {
        /// <inheritdoc />
        public override IMissionStepEntryAction Create()
        {
            return new SetHudVisibilityStepEntryAction(_elements, _isVisible);
        }

        /// <inheritdoc />
        protected override string BuildSummary()
        {
            return $"{_elements}を{(_isVisible ? "出す" : "隠す")}";
        }

        [SerializeField, Tooltip("切り替えるUI。複数を選べる")]
        private MissionHudElement _elements;
        [SerializeField, Tooltip("出す場合はtrue、隠す場合はfalse")]
        private bool _isVisible;
    }
}
