using KillChord.Runtime.Application.InGame.Player;
using KillChord.Runtime.Domain.Persistent.Input;
using System;
using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Player
{
    /// <summary>
    ///     アプリケーション層へプレイヤー操作を委譲するコントローラークラス。
    /// </summary>
    public class PlayerController : IPlayerController
    {
        /// <summary> プレイヤーが移動した時に発火します。 </summary>
        public event Action OnMoved;

        /// <summary>
        ///     移動入力で進んだ水平の距離（m）を通知します。移動入力がある間、更新のたびに発火します。
        ///     壁に当たって進めなかった分も、速度から求めた距離として数えます。
        /// </summary>
        public event Action<float> OnMovedDistance;

        /// <summary> 回避に成功した時に発火します（敵の攻撃を避けられたかどうかは問いません）。 </summary>
        public event Action OnDodgeSucceeded;

        private readonly IPlayerApplication _playerApplication;
        private readonly InputBufferingQueue _inputBufferingQueue;
        private const float MOVE_INPUT_THRESHOLD = 0.15f;
        /// <summary> 1回の更新で距離に数える時間の上限（秒）。一時停止明けなどで距離が跳ねないようにする。 </summary>
        private const float MAX_DISTANCE_DELTA_TIME = 0.1f;
        /// <summary> 前回の更新の時刻。 </summary>
        private float _lastUpdateTime;
        /// <summary> 前回の更新の時刻を持っている場合はtrue。 </summary>
        private bool _hasLastUpdateTime;

        /// <summary> プレイヤーコントローラーを初期化する。 </summary>
        public PlayerController(IPlayerApplication playerApplication, InputBufferingQueue inputBufferingQueue)
        {
            _playerApplication = playerApplication;
            _inputBufferingQueue = inputBufferingQueue;
        }

        /// <summary> 回避開始を試行する。 </summary>
        public bool TryDodge(Vector2 input, float time)
        {
            bool succeeded = _playerApplication.TryDodge(input, time);

            if (succeeded)
            {
                OnDodgeSucceeded?.Invoke();
            }

            return succeeded;
        }

        /// <summary> 向きと速度を更新する。 </summary>
        public void Update(ref Quaternion rotation, Vector2 input, float time, out Vector3 velocity)
        {
            _playerApplication.Update(ref rotation, input, time, out velocity);
            bool isMoving = input.sqrMagnitude >= MOVE_INPUT_THRESHOLD * MOVE_INPUT_THRESHOLD;
            if (isMoving)
            {
                OnMoved?.Invoke();
                NotifyMovedDistance(velocity, time);
            }

            _lastUpdateTime = time;
            _hasLastUpdateTime = true;
        }

        /// <summary> 回避中かどうかを取得する。 </summary>
        public bool IsDodging => _playerApplication.IsDodging;

        /// <summary>
        ///     前回の更新から今回までに、水平の速度で進んだ距離を通知する。
        /// </summary>
        /// <param name="velocity"> 今回の速度です。 </param>
        /// <param name="time"> 今回の時刻です。 </param>
        private void NotifyMovedDistance(Vector3 velocity, float time)
        {
            if (!_hasLastUpdateTime)
            {
                return;
            }

            float deltaTime = Mathf.Clamp(time - _lastUpdateTime, 0f, MAX_DISTANCE_DELTA_TIME);
            float distance = new Vector2(velocity.x, velocity.z).magnitude * deltaTime;
            if (distance > 0f)
            {
                OnMovedDistance?.Invoke(distance);
            }
        }
    }
}
