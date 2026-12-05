using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.InGame.Mission
{
    /// <summary>
    ///     時計型のリズムUIとリズムゲージを切り替える目標ステップ進入時アクションのアセットです。
    /// </summary>
    [Serializable]
    public sealed class SetRhythmClockStepEntryActionAsset : MissionStepEntryActionAssetBase
    {
        /// <inheritdoc />
        public override IMissionStepEntryAction Create()
        {
            return new SetRhythmClockStepEntryAction(_isClockVisible);
        }

        /// <inheritdoc />
        protected override string BuildSummary()
        {
            return _isClockVisible ? "時計型のリズムUIを出す" : "リズムゲージに戻す";
        }

        [SerializeField, Tooltip("時計型のリズムUIを出してリズムゲージを隠す場合はtrue")]
        private bool _isClockVisible = true;
    }
}
