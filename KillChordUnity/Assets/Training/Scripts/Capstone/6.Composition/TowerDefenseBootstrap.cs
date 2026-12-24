using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     タワーディフェンスのシーンの起動口。Initializer の実行順と終了処理を管理する。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(TowerDefenseBootstrap))]
    public sealed class TowerDefenseBootstrap : MonoBehaviour
    {
        /// <summary> すべての Initializer の初期化が終わったか。 </summary>
        public bool IsReady => _isReady;

        [SerializeField, Tooltip("シーンの Initializer。実行順は各 Initializer の Order で決まる。")]
        private BattleInitializerBase[] _initializers;

        private readonly Stack<BattleInitializerBase> _started = new();
        private bool _isReady;

        private void Start()
        {
            RunAsync(destroyCancellationToken).Forget();
        }

        private void OnDestroy()
        {
            _isReady = false;

            // 後から初期化したものほど先に片付ける。1つが失敗しても残りは続ける。
            while (_started.Count > 0)
            {
                BattleInitializerBase initializer = _started.Pop();
                try
                {
                    initializer.Shutdown();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        /// <summary>
        ///     Order の小さい順に初期化する。1つでも失敗したら、残りは実行しない。
        /// </summary>
        /// <param name="cancellationToken"> シーンが終わったときに中断するためのトークン。 </param>
        /// <returns> 完了を待つ UniTask。 </returns>
        private async UniTask RunAsync(CancellationToken cancellationToken)
        {
            BattleInitializerBase[] ordered = (BattleInitializerBase[])_initializers.Clone();
            Array.Sort(ordered, (left, right) => left.Order.CompareTo(right.Order));

            foreach (BattleInitializerBase initializer in ordered)
            {
                _started.Push(initializer);
                if (!await initializer.InitializeAsync(cancellationToken))
                {
                    Debug.LogError(
                        $"[{nameof(TowerDefenseBootstrap)}] {initializer.GetType().Name} の初期化に失敗しました。",
                        this);
                    return;
                }
            }

            _isReady = true;
        }
    }
}
