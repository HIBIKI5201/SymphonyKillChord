using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     モジュールの初期化を行うクラスの基底。TowerDefenseBootstrap が Order の順に呼ぶ。
    /// </summary>
    public abstract class BattleInitializerBase : MonoBehaviour
    {
        /// <summary> 初期化の順番。小さいほど先に初期化し、終了は逆の順に行う。 </summary>
        public abstract int Order { get; }

        /// <summary>
        ///     生成・注入・初期化を行う。
        /// </summary>
        /// <param name="cancellationToken"> シーンが終わったときに中断するためのトークン。 </param>
        /// <returns> 初期化できたならtrue。 </returns>
        public abstract UniTask<bool> InitializeAsync(CancellationToken cancellationToken);

        /// <summary>
        ///     生成したものを片付ける。初期化が途中で終わっていても安全に呼べるようにする。
        /// </summary>
        public abstract void Shutdown();
    }
}
