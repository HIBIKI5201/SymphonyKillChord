using System;
using System.Linq;
using Cysharp.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace KillChord.Training.Basics.Starters.Ch07
{
    /// <summary>
    ///     第7章の計測ランナー：Physics / 文字列結合 / LINQ の Before（GC Alloc あり）と
    ///     After（NonAlloc）を同一コンポーネントで切り替えて Profiler 計測できるようにする。
    ///     <para> 計測専用コンポーネントのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class GcSpikeBenchmarkRunner : MonoBehaviour
    {
        private const int MaxHits = 32;
        private const int SampleCount = 60;

        [SerializeField]
        private float _radius = 5f;

        [SerializeField]
        private float _minDistance = 1f;

        private readonly Collider[] _hitBuffer = new Collider[MaxHits];

        [ContextMenu("Benchmark: Physics Before (OverlapSphere + LINQ)")]
        private void BenchmarkPhysicsBefore()
        {
            RunAndLog("Physics Before", RunPhysicsBeforeOnce);
        }

        [ContextMenu("Benchmark: Physics After (OverlapSphereNonAlloc + for)")]
        private void BenchmarkPhysicsAfter()
        {
            RunAndLog("Physics After", RunPhysicsAfterOnce);
        }

        [ContextMenu("Benchmark: String Before ($\"...\")")]
        private void BenchmarkStringBefore()
        {
            RunAndLog("String Before", () => _ = $"Hits: {SampleCount}");
        }

        [ContextMenu("Benchmark: String After (ZString)")]
        private void BenchmarkStringAfter()
        {
            RunAndLog("String After", () => _ = ZString.Format("Hits: {0}", SampleCount));
        }

        [ContextMenu("Benchmark: LINQ Before (.Where().Count())")]
        private void BenchmarkLinqBefore()
        {
            int[] source = { 1, 2, 3, 4, 5, 6, 7, 8 };
            RunAndLog("LINQ Before", () => _ = source.Where(v => v > _minDistance).Count());
        }

        [ContextMenu("Benchmark: LINQ After (for loop)")]
        private void BenchmarkLinqAfter()
        {
            int[] source = { 1, 2, 3, 4, 5, 6, 7, 8 };
            RunAndLog("LINQ After", () => _ = CountGreaterThan(source, _minDistance));
        }

        private void RunPhysicsBeforeOnce()
        {
            Vector3 origin = transform.position;
            Collider[] hits = Physics.OverlapSphere(origin, _radius);
            _ = hits.Where(c => Vector3.Distance(origin, c.transform.position) >= _minDistance).Count();
        }

        private void RunPhysicsAfterOnce()
        {
            Vector3 origin = transform.position;
            int hitCount = Physics.OverlapSphereNonAlloc(origin, _radius, _hitBuffer);
            ReadOnlySpan<Collider> hits = _hitBuffer.AsSpan(0, hitCount);

            int count = 0;
            float minDistanceSqr = _minDistance * _minDistance;
            for (int i = 0; i < hits.Length; i++)
            {
                Vector3 diff = hits[i].transform.position - origin;
                if (diff.sqrMagnitude >= minDistanceSqr)
                {
                    count++;
                }
            }

            _ = count;
        }

        private static int CountGreaterThan(int[] source, float threshold)
        {
            int count = 0;
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] > threshold)
                {
                    count++;
                }
            }

            return count;
        }

        private static void RunAndLog(string label, Action sampleAction)
        {
            long allocBefore = Profiler.GetTotalAllocatedMemoryLong();

            for (int i = 0; i < SampleCount; i++)
            {
                sampleAction();
            }

            long allocAfter = Profiler.GetTotalAllocatedMemoryLong();
            float averageBytes = (allocAfter - allocBefore) / (float)SampleCount;
            Debug.Log($"[{nameof(GcSpikeBenchmarkRunner)}] {label}: 平均 {averageBytes:F1} B/回（{SampleCount}回計測）");
        }
    }
}
