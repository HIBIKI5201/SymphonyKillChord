namespace KillChord.Runtime.Adaptor.Persistent.Environment
{
    /// <summary>
    ///     UIから環境設定の変更を受け取るコマンドインターフェース。
    /// </summary>
    public interface IEnvironmentSettingsCommand
    {
        /// <summary>
        ///     解像度を前後に切り替える。
        /// </summary>
        /// <param name="direction"> 1なら次、-1なら前へ切り替える。 </param>
        void CycleResolution(int direction);

        /// <summary>
        ///     フルスクリーンとウィンドウを切り替える。
        /// </summary>
        void ToggleScreenMode();

        /// <summary>
        ///     画質プリセットを前後に切り替える。
        /// </summary>
        /// <param name="direction"> 1なら次、-1なら前へ切り替える。 </param>
        void CycleQualityLevel(int direction);

        /// <summary>
        ///     画面の明るさを設定する。
        /// </summary>
        /// <param name="brightness"> 設定する明るさ。 </param>
        void SetBrightness(int brightness);

        /// <summary>
        ///     表示言語を前後に切り替える。
        /// </summary>
        /// <param name="direction"> 1なら次、-1なら前へ切り替える。 </param>
        void CycleLanguage(int direction);

        /// <summary>
        ///     ゲームパッド振動の強さを前後に切り替える。
        /// </summary>
        /// <param name="direction"> 1なら次、-1なら前へ切り替える。 </param>
        void CycleVibrationStrength(int direction);

        /// <summary>
        ///     リズム判定オフセットの段階を設定する（0.05秒刻み、-6～6）。
        /// </summary>
        /// <param name="step"> 設定する段階。 </param>
        void SetRhythmOffsetStep(int step);

        /// <summary>
        ///     カメラ感度を設定する（1～10）。
        /// </summary>
        /// <param name="cameraSensitivity"> 設定するカメラ感度。 </param>
        void SetCameraSensitivity(int cameraSensitivity);

        /// <summary>
        ///     マニュアルロックオン時の追従速度を設定する（1～10）。
        /// </summary>
        /// <param name="manualLockOnFollowSpeed"> 設定するマニュアルロックオン時の追従速度。 </param>
        void SetManualLockOnFollowSpeed(int manualLockOnFollowSpeed);

        /// <summary>
        ///     カメラ操作の反転方向を前後に切り替える。
        /// </summary>
        /// <param name="direction"> 1なら次、-1なら前へ切り替える。 </param>
        void CycleCameraInvertMode(int direction);

        /// <summary>
        ///     攻撃時のオートロックオンのオンとオフを切り替える。
        /// </summary>
        void ToggleAutoLockOn();

        /// <summary>
        ///     ゲームパッドの決定・キャンセルの配置を海外式と日本式で切り替える。
        /// </summary>
        void ToggleButtonLayout();

        /// <summary>
        ///     環境設定パネルの項目を既定値へ戻す。表示言語は戻さない。
        /// </summary>
        void ResetEnvironmentToDefaults();

        /// <summary>
        ///     操作設定パネルの項目を既定値へ戻す。
        /// </summary>
        void ResetControlToDefaults();

        /// <summary>
        ///     プレビュー中の変更を保存として確定する。
        /// </summary>
        void ConfirmChanges();

        /// <summary>
        ///     プレビュー中の変更を破棄し、直前に保存された状態へ戻す。
        /// </summary>
        void CancelChanges();
    }
}
