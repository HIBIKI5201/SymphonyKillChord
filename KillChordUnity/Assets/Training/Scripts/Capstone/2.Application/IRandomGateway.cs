namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     乱数を取得する契約。テストでは決まった値を返す実装に差し替える。
    /// </summary>
    public interface IRandomGateway
    {
        /// <summary>
        ///     0以上1未満の乱数を返す。
        /// </summary>
        /// <returns> 乱数。 </returns>
        public float GetValue();
    }
}
