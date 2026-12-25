using KillChord.Runtime.Domain.Persistent.Savedata;
using UnityEngine;
using UnityEngine.Serialization;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     セーブデータが存在しない初回起動時に適用する環境設定の既定値を保持するアセット。
    /// </summary>
    [CreateAssetMenu(
        fileName = "EnvironmentSettingsDefaultAsset",
        menuName = "KillChord/InfraStructure/Persistent/Environment Settings Default")]
    public sealed class EnvironmentSettingsDefaultAsset : ScriptableObject
    {
        /// <summary> 初回起動時に適用する解像度の幅。 </summary>
        public int ResolutionWidth => _resolutionWidth;

        /// <summary> 初回起動時に適用する解像度の高さ。 </summary>
        public int ResolutionHeight => _resolutionHeight;

        /// <summary> 初回起動時にフルスクリーンにするかどうか。 </summary>
        public bool IsFullScreen => _isFullScreen;

        /// <summary> 初回起動時に適用する画質プリセットのレベル。実行中のプラットフォームに応じてPC用とモバイル用を切り替える。 </summary>
        public int QualityLevel
        {
            get
            {
#if UNITY_ANDROID || UNITY_IOS
                return _mobileQualityLevel;
#else
                return _pcQualityLevel;
#endif
            }
        }

        /// <summary> 初回起動時に適用する画面の明るさ。 </summary>
        public int Brightness => _brightness;

        /// <summary> 初回起動時に適用する表示言語。 </summary>
        public GameLanguage Language => _language;

        /// <summary> 初回起動時に適用するゲームパッド振動の強さ。 </summary>
        public VibrationStrength VibrationStrength => _vibrationStrength;

        /// <summary> 初回起動時に適用するリズム判定オフセット秒数。 </summary>
        public double RhythmOffsetSeconds => _rhythmOffsetSeconds;

        /// <summary> 初回起動時に適用するカメラ感度。 </summary>
        public int CameraSensitivity => _cameraSensitivity;

        /// <summary> 初回起動時に適用するカメラ操作の反転方向。 </summary>
        public CameraInvertMode CameraInvertMode => _cameraInvertMode;

        /// <summary> 初回起動時にオートロックオンを使うかどうか。 </summary>
        public bool IsAutoLockOnEnabled => _isAutoLockOnEnabled;

        /// <summary> 初回起動時にゲームパッドの決定・キャンセルを日本式にするかどうか。 </summary>
        public bool IsJapaneseButtonLayout => _isJapaneseButtonLayout;

        /// <summary> 初回起動時に適用するマニュアルロックオン時の追従速度。 </summary>
        public int ManualLockOnFollowSpeed => _manualLockOnFollowSpeed;

        /// <summary>
        ///     初回起動時に適用する環境設定のDomainデータへ変換する。
        /// </summary>
        public EnvironmentSettingsData ToEnvironmentSettingsData()
        {
            return new EnvironmentSettingsData(
                _resolutionWidth,
                _resolutionHeight,
                _isFullScreen,
                QualityLevel,
                _brightness,
                _language,
                _vibrationStrength,
                _rhythmOffsetSeconds,
                _cameraSensitivity,
                _cameraInvertMode,
                _isAutoLockOnEnabled,
                _isJapaneseButtonLayout,
                _manualLockOnFollowSpeed);
        }

        private const int DEFAULT_PC_QUALITY_LEVEL = 5;
        private const int DEFAULT_MOBILE_QUALITY_LEVEL = 2;

        [SerializeField, Tooltip("初回起動時に適用する解像度の幅")]
        private int _resolutionWidth = EnvironmentSettingsData.DEFAULT_RESOLUTION_WIDTH;

        [SerializeField, Tooltip("初回起動時に適用する解像度の高さ")]
        private int _resolutionHeight = EnvironmentSettingsData.DEFAULT_RESOLUTION_HEIGHT;

        [SerializeField, Tooltip("初回起動時にフルスクリーンにするかどうか")]
        private bool _isFullScreen = EnvironmentSettingsData.DEFAULT_IS_FULL_SCREEN;

        [SerializeField, FormerlySerializedAs("_qualityLevel"), Tooltip("初回起動時に適用するPC向けの画質プリセットのレベル")]
        private int _pcQualityLevel = DEFAULT_PC_QUALITY_LEVEL;

        // モバイルのビルドだけで読むため、PC のビルドでは未使用の警告を抑える。
#pragma warning disable CS0414
        [SerializeField, Tooltip("初回起動時に適用するモバイル（Android・iOS）向けの画質プリセットのレベル")]
        private int _mobileQualityLevel = DEFAULT_MOBILE_QUALITY_LEVEL;
#pragma warning restore CS0414

        [SerializeField, Tooltip("初回起動時に適用する画面の明るさ（0～10）")]
        private int _brightness = EnvironmentSettingsData.DEFAULT_BRIGHTNESS;

        [SerializeField, Tooltip("初回起動時に適用する表示言語")]
        private GameLanguage _language = EnvironmentSettingsData.DEFAULT_LANGUAGE;

        [SerializeField, Tooltip("初回起動時に適用するゲームパッド振動の強さ")]
        private VibrationStrength _vibrationStrength = EnvironmentSettingsData.DEFAULT_VIBRATION_STRENGTH;

        [SerializeField, Tooltip("初回起動時に適用するリズム判定オフセット秒数（±0.30秒、0.05秒刻み）")]
        private double _rhythmOffsetSeconds = EnvironmentSettingsData.DEFAULT_RHYTHM_OFFSET_SECONDS;

        [SerializeField, Tooltip("初回起動時に適用するカメラ感度（1～10）")]
        private int _cameraSensitivity = EnvironmentSettingsData.DEFAULT_CAMERA_SENSITIVITY;

        [SerializeField, Tooltip("初回起動時に適用するカメラ操作の反転方向")]
        private CameraInvertMode _cameraInvertMode = EnvironmentSettingsData.DEFAULT_CAMERA_INVERT_MODE;

        [SerializeField, Tooltip("初回起動時にオートロックオンを使うかどうか")]
        private bool _isAutoLockOnEnabled = EnvironmentSettingsData.DEFAULT_IS_AUTO_LOCK_ON_ENABLED;

        [SerializeField, Tooltip("初回起動時にゲームパッドの決定・キャンセルを日本式（決定=右ボタン）にするかどうか")]
        private bool _isJapaneseButtonLayout = EnvironmentSettingsData.DEFAULT_IS_JAPANESE_BUTTON_LAYOUT;

        [SerializeField, Tooltip("初回起動時に適用するマニュアルロックオン時の追従速度（1～10）")]
        private int _manualLockOnFollowSpeed = EnvironmentSettingsData.DEFAULT_MANUAL_LOCK_ON_FOLLOW_SPEED;
    }
}
