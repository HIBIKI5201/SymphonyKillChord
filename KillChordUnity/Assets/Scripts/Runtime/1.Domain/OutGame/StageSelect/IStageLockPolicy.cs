namespace KillChord.Runtime.Domain.OutGame.StageSelect
{
    /// <summary>
    ///     ステージ選択・進行において体験版などでプレイを制限するステージを判定します。
    /// </summary>
    public interface IStageLockPolicy
    {
        /// <summary>
        ///     指定ステージが体験版などの範囲制限によってロックされているか判定します。
        /// </summary>
        /// <param name="stageId"> 判定対象のステージIDです。 </param>
        /// <returns> プレイを禁止する場合はtrueです。 </returns>
        bool IsStageLocked(StageId stageId);
    }
}
