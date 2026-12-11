using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace KillChord.Training.Basics.Starters.Ch05
{
    /// <summary>
    ///     第5章の比較実験用コード：Task / ValueTask / Awaitable / UniTask の所要時間と GC Alloc をログ比較する。
    ///     <para> 比較実験専用のため [AddComponentMenu] を付けない（Starters 配下のため隔離テストでも対象外）。 </para>
    /// </summary>
    public class AwaiterComparisonLab : MonoBehaviour
    {
        [ContextMenu("Run Task Comparison")]
        private void RunTaskComparison()
        {
            _ = MeasureTaskAsync();
        }

        [ContextMenu("Run ValueTask Comparison")]
        private void RunValueTaskComparison()
        {
            _ = MeasureValueTaskAsync();
        }

        [ContextMenu("Run Awaitable Comparison")]
        private void RunAwaitableComparison()
        {
            _ = MeasureAwaitableAsync();
        }

        [ContextMenu("Run UniTask Comparison")]
        private void RunUniTaskComparison()
        {
            _ = MeasureUniTaskAsync();
        }

        private async Task MeasureTaskAsync()
        {
            long allocBefore = Profiler.GetTotalAllocatedMemoryLong();
            Stopwatch stopwatch = Stopwatch.StartNew();

            await Task.Delay(1, destroyCancellationToken);

            LogResult(nameof(Task), stopwatch, allocBefore);
        }

        private async Task MeasureValueTaskAsync()
        {
            long allocBefore = Profiler.GetTotalAllocatedMemoryLong();
            Stopwatch stopwatch = Stopwatch.StartNew();

            await CreateImmediateValueTask();

            LogResult(nameof(ValueTask), stopwatch, allocBefore);
        }

        private async Awaitable MeasureAwaitableAsync()
        {
            long allocBefore = Profiler.GetTotalAllocatedMemoryLong();
            Stopwatch stopwatch = Stopwatch.StartNew();

            await Awaitable.NextFrameAsync(destroyCancellationToken);

            LogResult(nameof(Awaitable), stopwatch, allocBefore);
        }

        private async UniTaskVoid MeasureUniTaskAsync()
        {
            long allocBefore = Profiler.GetTotalAllocatedMemoryLong();
            Stopwatch stopwatch = Stopwatch.StartNew();

            await UniTask.Yield(PlayerLoopTiming.Update, destroyCancellationToken);

            LogResult(nameof(UniTask), stopwatch, allocBefore);
        }

        private static ValueTask<bool> CreateImmediateValueTask()
        {
            return new ValueTask<bool>(true);
        }

        private static void LogResult(string label, Stopwatch stopwatch, long allocBefore)
        {
            stopwatch.Stop();
            long allocAfter = Profiler.GetTotalAllocatedMemoryLong();
            Debug.Log($"[{nameof(AwaiterComparisonLab)}] {label}: {stopwatch.Elapsed.TotalMilliseconds:F3}ms, AllocDelta={allocAfter - allocBefore}B");
        }
    }
}
