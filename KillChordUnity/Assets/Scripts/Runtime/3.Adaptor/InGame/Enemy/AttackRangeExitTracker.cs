namespace KillChord.Runtime.Adaptor.InGame.Enemy
{
    /// <summary>
    ///     1つの攻撃について、対象が攻撃範囲を出た時刻を記録する。
    /// </summary>
    public sealed class AttackRangeExitTracker
    {
        /// <summary>
        ///     対象が今攻撃範囲にいるかを記録する。
        /// </summary>
        /// <param name="isInRange"> 攻撃範囲にいる場合はtrue。 </param>
        /// <param name="time"> 現在の時刻（秒）。 </param>
        public void Record(bool isInRange, float time)
        {
            if (isInRange)
            {
                _isInRange = true;
                _exitTime = null;
                return;
            }

            if (_isInRange)
            {
                _isInRange = false;
                _exitTime = time;
            }
        }

        /// <summary>
        ///     外れた攻撃について、対象が攻撃範囲を出た時刻を取得する。
        /// </summary>
        /// <param name="time"> 現在の時刻（秒）。最後の記録で範囲にいた場合は、今出たものとして扱う。 </param>
        /// <returns> 範囲を出た時刻（秒）。一度も範囲に入っていなければnull。 </returns>
        public float? GetExitTime(float time)
        {
            return _isInRange ? time : _exitTime;
        }

        /// <summary>
        ///     次の攻撃のために記録を消す。
        /// </summary>
        public void Reset()
        {
            _isInRange = false;
            _exitTime = null;
        }

        private bool _isInRange;
        private float? _exitTime;
    }
}
