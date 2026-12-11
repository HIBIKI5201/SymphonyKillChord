using TMPro;
using Unity.Profiling;
using UnityEngine;

namespace KillChord.Training.Basics.Diagnostics
{
    /// <summary>
    ///     第7章の演習で使う、ランタイム上の GC Alloc と FPS を表示する計測用 HUD コンポーネント。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Basics/Diagnostics/ProfilerOverlayView")]
    public sealed class ProfilerOverlayView : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("GC Alloc・FPS を表示するテキストです。")]
        private TextMeshProUGUI _overlayText;

        [SerializeField]
        [Tooltip("表示を更新する間隔（秒）です。")]
        private float _refreshInterval = 0.5f;

        private ProfilerRecorder _gcAllocRecorder;
        private float _elapsedSinceRefresh;
        private int _frameCountSinceRefresh;

        private void OnEnable()
        {
            _gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _elapsedSinceRefresh = 0f;
            _frameCountSinceRefresh = 0;
        }

        private void OnDisable()
        {
            _gcAllocRecorder.Dispose();
        }

        private void Update()
        {
            _elapsedSinceRefresh += Time.unscaledDeltaTime;
            _frameCountSinceRefresh++;

            if (_elapsedSinceRefresh < _refreshInterval)
            {
                return;
            }

            RefreshOverlayText();
            _elapsedSinceRefresh = 0f;
            _frameCountSinceRefresh = 0;
        }

        private void RefreshOverlayText()
        {
            if (_overlayText == null)
            {
                return;
            }

            float fps = _frameCountSinceRefresh / Mathf.Max(_elapsedSinceRefresh, 0.0001f);
            long gcAllocBytes = _gcAllocRecorder.Valid ? _gcAllocRecorder.LastValue : 0L;
            _overlayText.text = $"FPS: {fps:F1}\nGC Alloc: {gcAllocBytes} B";
        }
    }
}
