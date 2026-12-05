using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KillChord.Develop.Performance
{
    /// <summary>
    ///     Developmentビルド上で実機のフレーム時間分布（avg/p50/p95/p99/max）・GC・メモリを記録し、
    ///     集計ツールと互換性のあるJSONファイルへ保存します。Masterビルドには含まれません。
    /// </summary>
    [AddComponentMenu("KillChord/Debug/Performance/DevicePerformanceBenchmarkLogger")]
    public sealed class DevicePerformanceBenchmarkLogger : MonoBehaviour
    {
        /// <summary> 計測中であれば true です。 </summary>
        public bool IsRecording => _isRecording;

        /// <summary>
        ///     指定シナリオ名で性能計測を開始します。
        /// </summary>
        /// <param name="scenarioName"> 記録するシナリオ名です。 </param>
        public void StartSession(string scenarioName)
        {
            if (_isRecording)
            {
                StopAndSave();
            }

            _activeScenario = string.IsNullOrWhiteSpace(scenarioName) ? _defaultScenario : scenarioName.Trim();
            _frameTimesMs.Clear();
            _elapsedSeconds = 0f;
            _gcAllocSumBytes = 0;
            _gcSampleCount = 0;
            _totalUsedPeakBytes = 0;
            _systemUsedPeakBytes = 0;
            _sceneLoadSeconds = Time.realtimeSinceStartupAsDouble - _awakeRealtimeSeconds;
            _isRecording = true;

            Debug.Log($"[{nameof(DevicePerformanceBenchmarkLogger)}] 計測を開始しました: {_activeScenario}");
        }

        /// <summary>
        ///     現在の計測を終了し、JSONレポートを persistentDataPath 配下へ保存します。
        /// </summary>
        /// <returns> 保存先のファイルパスです。計測中でない場合は空文字を返します。 </returns>
        public string StopAndSave()
        {
            if (!_isRecording)
            {
                return string.Empty;
            }

            _isRecording = false;
            PerfReportDto dto = BuildReportDto();
            string directory = Path.Combine(Application.persistentDataPath, OUTPUT_SUBDIRECTORY);
            Directory.CreateDirectory(directory);

            string safeScenario = SanitizeFileName(_activeScenario);
            string fileName = $"perf_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{safeScenario}.json";
            string filePath = Path.Combine(directory, fileName);

            File.WriteAllText(filePath, JsonUtility.ToJson(dto, true), new UTF8Encoding(false));
            Debug.Log($"[{nameof(DevicePerformanceBenchmarkLogger)}] 計測結果を保存しました: {filePath} (avgFPS={dto.averageFps:F1}, p99={dto.frameTimeMs.p99:F2}ms)");
            return filePath;
        }

        /// <summary> 出力フォルダ名です。 </summary>
        private const string OUTPUT_SUBDIRECTORY = "perf-reports";

        /// <summary> バイトからメガバイトへの変換係数です。 </summary>
        private const float BYTES_TO_MEGABYTES = 1024f * 1024f;

        /// <summary> バイトからキロバイトへの変換係数です。 </summary>
        private const float BYTES_TO_KILOBYTES = 1024f;

        /// <summary> 起動時に自動計測を始めるかどうかです。 </summary>
        [SerializeField, Tooltip("起動時に自動で性能計測を開始する場合は有効にします。")]
        private bool _autoStartOnEnable;

        /// <summary> 自動計測する秒数（0以下で手動停止のみ）です。 </summary>
        [SerializeField, Tooltip("自動停止までの計測秒数です。0以下の場合は手動でStopAndSaveを呼びます。")]
        private float _autoDurationSeconds = 60f;

        /// <summary> 既定のシナリオ名です。 </summary>
        [SerializeField, Tooltip("StartSession引数が空のときに使われる既定のシナリオ名です。")]
        private string _defaultScenario = "NormalBattle";

        private readonly List<float> _frameTimesMs = new(4096);
        private ProfilerRecorder _gcAllocRecorder;
        private ProfilerRecorder _totalMemoryRecorder;
        private ProfilerRecorder _systemMemoryRecorder;
        private bool _isRecording;
        private string _activeScenario;
        private float _elapsedSeconds;
        private double _awakeRealtimeSeconds;
        private double _sceneLoadSeconds;
        private long _gcAllocSumBytes;
        private int _gcSampleCount;
        private long _totalUsedPeakBytes;
        private long _systemUsedPeakBytes;

        private void Awake()
        {
            _awakeRealtimeSeconds = Time.realtimeSinceStartupAsDouble;
        }

        private void OnEnable()
        {
            _gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _totalMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            _systemMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");

            if (_autoStartOnEnable)
            {
                StartSession(_defaultScenario);
            }
        }

        private void Update()
        {
            if (!_isRecording) { return; }

            float dt = Time.unscaledDeltaTime;
            _elapsedSeconds += dt;
            _frameTimesMs.Add(dt * 1000f);

            if (_gcAllocRecorder.Valid)
            {
                _gcAllocSumBytes += _gcAllocRecorder.LastValue;
                _gcSampleCount++;
            }

            if (_totalMemoryRecorder.Valid && _totalMemoryRecorder.LastValue > _totalUsedPeakBytes)
            {
                _totalUsedPeakBytes = _totalMemoryRecorder.LastValue;
            }

            if (_systemMemoryRecorder.Valid && _systemMemoryRecorder.LastValue > _systemUsedPeakBytes)
            {
                _systemUsedPeakBytes = _systemMemoryRecorder.LastValue;
            }

            if (_autoDurationSeconds > 0f && _elapsedSeconds >= _autoDurationSeconds)
            {
                StopAndSave();
            }
        }

        private void OnDisable()
        {
            if (_isRecording)
            {
                StopAndSave();
            }

            _gcAllocRecorder.Dispose();
            _totalMemoryRecorder.Dispose();
            _systemMemoryRecorder.Dispose();
        }

        /// <summary>
        ///     収集済みサンプルから集計DTOを組み立てます。
        /// </summary>
        private PerfReportDto BuildReportDto()
        {
            List<float> sorted = new(_frameTimesMs);
            sorted.Sort();

            float avgMs = ComputeAverage(sorted);
            float avgFps = avgMs > 0f ? 1000f / avgMs : 0f;
            float gcKbAvg = _gcSampleCount > 0 ? (_gcAllocSumBytes / (float)_gcSampleCount) / BYTES_TO_KILOBYTES : 0f;

            string[] qualityNames = QualitySettings.names;
            int qualityIndex = QualitySettings.GetQualityLevel();
            string qualityName = qualityIndex >= 0 && qualityIndex < qualityNames.Length ? qualityNames[qualityIndex] : qualityIndex.ToString();

            return new PerfReportDto
            {
                scenario = _activeScenario,
                sceneName = SceneManager.GetActiveScene().name,
                durationSeconds = _elapsedSeconds,
                sampleCount = sorted.Count,
                averageFps = avgFps,
                gcAllocPerFrameKbAvg = gcKbAvg,
                sceneLoadSeconds = (float)_sceneLoadSeconds,
                device = new DeviceInfoDto
                {
                    deviceModel = SystemInfo.deviceModel,
                    operatingSystem = SystemInfo.operatingSystem,
                    graphicsDeviceType = SystemInfo.graphicsDeviceType.ToString(),
                    qualityLevel = qualityName,
                    screenWidth = Screen.width,
                    screenHeight = Screen.height
                },
                frameTimeMs = new FrameTimeStatsDto
                {
                    avg = avgMs,
                    p50 = ComputePercentile(sorted, 0.50f),
                    p95 = ComputePercentile(sorted, 0.95f),
                    p99 = ComputePercentile(sorted, 0.99f),
                    max = sorted.Count > 0 ? sorted[^1] : 0f
                },
                memoryMb = new MemoryStatsDto
                {
                    totalUsedPeakMb = _totalUsedPeakBytes / BYTES_TO_MEGABYTES,
                    systemUsedPeakMb = _systemUsedPeakBytes / BYTES_TO_MEGABYTES
                }
            };
        }

        /// <summary>
        ///     平均値を計算します。
        /// </summary>
        private static float ComputeAverage(IReadOnlyList<float> values)
        {
            if (values.Count == 0) { return 0f; }

            double sum = 0d;
            for (int i = 0; i < values.Count; i++)
            {
                sum += values[i];
            }

            return (float)(sum / values.Count);
        }

        /// <summary>
        ///     ソート済みリストからパーセンタイル値を計算します。
        /// </summary>
        private static float ComputePercentile(IReadOnlyList<float> sortedValues, float percentile)
        {
            if (sortedValues.Count == 0) { return 0f; }

            int index = Mathf.Clamp(Mathf.CeilToInt(sortedValues.Count * percentile) - 1, 0, sortedValues.Count - 1);
            return sortedValues[index];
        }

        /// <summary>
        ///     ファイル名として使えない文字をアンダースコアへ置換します。
        /// </summary>
        private static string SanitizeFileName(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string result = raw;
            for (int i = 0; i < invalid.Length; i++)
            {
                result = result.Replace(invalid[i], '_');
            }

            return result;
        }

        [Serializable]
        private struct PerfReportDto
        {
            public string scenario;
            public string sceneName;
            public float durationSeconds;
            public int sampleCount;
            public float averageFps;
            public float gcAllocPerFrameKbAvg;
            public float sceneLoadSeconds;
            public DeviceInfoDto device;
            public FrameTimeStatsDto frameTimeMs;
            public MemoryStatsDto memoryMb;
        }

        [Serializable]
        private struct DeviceInfoDto
        {
            public string deviceModel;
            public string operatingSystem;
            public string graphicsDeviceType;
            public string qualityLevel;
            public int screenWidth;
            public int screenHeight;
        }

        [Serializable]
        private struct FrameTimeStatsDto
        {
            public float avg;
            public float p50;
            public float p95;
            public float p99;
            public float max;
        }

        [Serializable]
        private struct MemoryStatsDto
        {
            public float totalUsedPeakMb;
            public float systemUsedPeakMb;
        }
    }
}
