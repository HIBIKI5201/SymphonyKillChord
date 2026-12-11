using System.Linq;
using UnityEngine;

namespace KillChord.Training.Basics.Starters.Ch07
{
    /// <summary>
    ///     【悪い例】毎フレーム Physics.OverlapSphere の配列生成・LINQ・クラス生成・文字列生成で GC Alloc が発生する。第7章の観察用コード。
    ///     <para> 意図的なアンチパターンのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class BadAllocScanner : MonoBehaviour
    {
        [SerializeField]
        private float _radius = 5f;

        [SerializeField]
        private float _minDistance = 1f;

        private sealed class HitSummary
        {
            public int Count;
            public string Label;
        }

        private void Update()
        {
            Vector3 origin = transform.position;

            // NG1: 毎フレーム新しい Collider[] がヒープ確保される。
            Collider[] hits = Physics.OverlapSphere(origin, _radius);

            // NG2: LINQ (.Where) とクロージャキャプチャでヒープ確保される。
            int validCount = hits
                .Where(c => Vector3.Distance(origin, c.transform.position) >= _minDistance)
                .Count();

            // NG3: 毎フレーム参照型クラスを new し、文字列補間も生成する。
            var summary = new HitSummary
            {
                Count = validCount,
                Label = $"Hits: {validCount}",
            };

            if (summary.Count < 0)
            {
                Debug.Log(summary.Label);
            }
        }
    }
}
