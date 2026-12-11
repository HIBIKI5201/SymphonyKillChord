using System;
using UnityEngine;

namespace KillChord.Training.Basics.Starters.Ch06
{
    /// <summary>
    ///     第6章の観察用：複数の購読者へスコア変化を通知する簡易ブロードキャスター。
    /// </summary>
    internal static class TrainingLeakyScoreBroadcaster
    {
        public static event Action<int> OnScoreChanged;

        public static void Broadcast(int score)
        {
            OnScoreChanged?.Invoke(score);
        }
    }

    /// <summary>
    ///     【悪い例】OnEnable で購読するが OnDisable / OnDestroy で解除しない購読者。第6章の観察用コード。
    ///     <para> 破棄後も通知先として残り続け、メモリリークや MissingReferenceException を誘発する。意図的なアンチパターンのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class LeakyEventSubscriber : MonoBehaviour
    {
        private void OnEnable()
        {
            TrainingLeakyScoreBroadcaster.OnScoreChanged += HandleScoreChanged;
        }

        // OnDisable / OnDestroy での `-=` 解除が存在しない（意図的な欠陥）。

        private void HandleScoreChanged(int score)
        {
            Debug.Log($"[{nameof(LeakyEventSubscriber)}] score={score}", this);
        }
    }
}
