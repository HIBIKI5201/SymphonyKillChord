using UnityEngine;
using UnityEngine.AI;

namespace KillChord.Runtime.View.InGame.Enemy
{
    /// <summary>
    ///     敵・ボスのNavMeshAgentの配置・有効化・停止制御をまとめたビュー。
    /// </summary>
    public sealed class EnemyNavMeshView
    {
        /// <summary>
        ///     操作対象のNavMeshAgentを受け取って初期化する。
        /// </summary>
        /// <param name="navMeshAgent"> 操作対象のNavMeshAgentです。未設定の場合は各操作を何もしません。 </param>
        public EnemyNavMeshView(NavMeshAgent navMeshAgent)
        {
            _navMeshAgent = navMeshAgent;
        }

        /// <summary>
        ///     指定位置へTransformを移動してからNavMeshAgentを有効化し、NavMesh上への接地を試みる。
        ///     NavMeshAgentは有効化した瞬間のTransform位置でNavMeshへの接地を試みるため、
        ///     有効化より先にTransformを移す順序を崩さないこと。
        /// </summary>
        /// <param name="transform"> 位置を移動する対象のTransformです。 </param>
        /// <param name="position"> 配置先のNavMesh上の位置です。 </param>
        /// <returns> NavMesh上へ配置できた場合はtrue。 </returns>
        public bool EnableAt(Transform transform, Vector3 position)
        {
            if (_navMeshAgent == null)
            {
                return false;
            }

            transform.position = position;
            _navMeshAgent.enabled = true;

            if (_navMeshAgent.isOnNavMesh)
            {
                return true;
            }

            return _navMeshAgent.Warp(position);
        }

        /// <summary>
        ///     NavMeshAgentを有効化し、指定位置へWarpする。
        /// </summary>
        /// <param name="position"> Warp先の位置です。 </param>
        public void EnableAndWarp(Vector3 position)
        {
            if (_navMeshAgent == null)
            {
                return;
            }

            _navMeshAgent.enabled = true;
            _navMeshAgent.Warp(position);
        }

        /// <summary>
        ///     NavMeshAgentを無効化する。
        /// </summary>
        public void Disable()
        {
            if (_navMeshAgent == null)
            {
                return;
            }

            _navMeshAgent.enabled = false;
        }

        /// <summary>
        ///     有効かつNavMesh上にいる場合のみ移動を再開する。
        ///     ボスはゲーム開始時、NavMesh上へ配置される前に再開を指示されるため、接地前は何もしない。
        /// </summary>
        public void Resume()
        {
            if (_navMeshAgent == null || !_navMeshAgent.enabled || !_navMeshAgent.isOnNavMesh)
            {
                return;
            }

            _navMeshAgent.isStopped = false;
        }

        /// <summary>
        ///     有効かつNavMesh上にいる場合のみ移動を停止し、経路と速度、回転追従をリセットする。
        /// </summary>
        public void Stop()
        {
            if (_navMeshAgent == null || !_navMeshAgent.enabled || !_navMeshAgent.isOnNavMesh)
            {
                return;
            }

            _navMeshAgent.isStopped = true;
            _navMeshAgent.ResetPath();
            _navMeshAgent.velocity = Vector3.zero;
            _navMeshAgent.updateRotation = false;
        }

        /// <summary>
        ///     有効な場合、NavMesh上にいれば移動を停止・リセットしてから無効化する。
        /// </summary>
        public void StopAndDisable()
        {
            if (_navMeshAgent == null || !_navMeshAgent.enabled)
            {
                return;
            }

            if (_navMeshAgent.isOnNavMesh)
            {
                _navMeshAgent.isStopped = true;
                _navMeshAgent.ResetPath();
                _navMeshAgent.velocity = Vector3.zero;
            }

            _navMeshAgent.enabled = false;
        }

        private readonly NavMeshAgent _navMeshAgent;
    }
}
