using KillChord.Runtime.Domain.OutGame.StageSelect;
using System;
using System.Collections.Generic;

namespace KillChord.Demo
{
    /// <summary>
    ///     体験版設定で許可されたステージ以外のプレイを禁止します。
    /// </summary>
    public sealed class DemoStageLockPolicy : IStageLockPolicy
    {
        /// <summary>
        ///     ポリシーを生成します。
        /// </summary>
        /// <param name="allowedStageIdValues"> プレイを許可するステージIDの数値一覧です。 </param>
        public DemoStageLockPolicy(IReadOnlyList<int> allowedStageIdValues)
        {
            if (allowedStageIdValues == null)
            {
                throw new ArgumentNullException(nameof(allowedStageIdValues));
            }

            _allowedStageIdValues = new HashSet<int>(allowedStageIdValues);
        }

        /// <summary> 許可ステージが1つ以上指定されている場合はtrueです。 </summary>
        public bool HasAllowedStages => _allowedStageIdValues.Count > 0;

        /// <summary>
        ///     指定ステージが体験版の範囲制限によってロックされているか判定します。
        /// </summary>
        /// <param name="stageId"> 判定対象のステージIDです。 </param>
        /// <returns> 許可リストが設定されており、かつ対象外の場合はtrueです。 </returns>
        public bool IsStageLocked(StageId stageId)
        {
            return _allowedStageIdValues.Count > 0
                && !_allowedStageIdValues.Contains(stageId.Value);
        }

        private readonly HashSet<int> _allowedStageIdValues;
    }
}
