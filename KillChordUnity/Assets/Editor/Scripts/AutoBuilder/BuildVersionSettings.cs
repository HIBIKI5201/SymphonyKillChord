using System;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Editor.AutoBuilder
{
    /// <summary>
    ///     自動ビルドで、環境変数で渡された版（例: 4.1.0、4.2.0-rc.1）をプレイヤーの版番号へ一時的に適用します。
    ///     版は develop・main へのマージで付く v タグまたは RC タグから CI が決めます。ビルドが終わったら元の設定へ戻します。
    /// </summary>
    [NoAutoStaticsCleanup]
    public static partial class BuildVersionSettings
    {
        /// <summary>
        ///     ビルドの直前に呼び、版番号を適用します。環境変数が無い（手元のビルド）ときは何もしません。
        /// </summary>
        /// <param name="profileName"> ログに出すビルドプロファイル名です。 </param>
        /// <returns> ビルドを続けてよい場合は true です。版の形式が正しくない場合は false です。 </returns>
        public static bool TryApply(string profileName)
        {
            string version = Environment.GetEnvironmentVariable(BUILD_VERSION_ENV);
            if (string.IsNullOrEmpty(version))
            {
                return true;
            }

            if (!TryParseVersion(version, out string bundleVersion, out int versionCode))
            {
                Debug.LogError($"[{nameof(BuildVersionSettings)}] {BUILD_VERSION_ENV} の値 '{version}' が <メジャー>.<マイナー>.<パッチ>（任意で -rc.<N>）の形式ではないか上限を超えているため、{profileName} のビルドを止めます。");
                return false;
            }

            // 元の設定を覚えてから、版番号を入れる。
            if (!_hasSavedState)
            {
                _savedBundleVersion = PlayerSettings.bundleVersion;
                _savedAndroidVersionCode = PlayerSettings.Android.bundleVersionCode;
                _savedIosBuildNumber = PlayerSettings.iOS.buildNumber;
                _savedMacBuildNumber = PlayerSettings.macOS.buildNumber;
                _hasSavedState = true;
            }

            PlayerSettings.bundleVersion = bundleVersion;
            PlayerSettings.Android.bundleVersionCode = versionCode;
            PlayerSettings.iOS.buildNumber = versionCode.ToString();
            PlayerSettings.macOS.buildNumber = versionCode.ToString();

            Debug.Log($"[{nameof(BuildVersionSettings)}] {profileName} を版 {bundleVersion}（versionCode {versionCode}）でビルドします。");
            return true;
        }

        /// <summary>
        ///     版文字列（X.Y.Z または X.Y.Z-rc.N）を検証し、bundleVersion と単調増加する versionCode へ変換します。
        /// </summary>
        /// <param name="version"> 入力版文字列です。 </param>
        /// <param name="bundleVersion"> 正規化された bundleVersion です。 </param>
        /// <param name="versionCode"> 単調増加するビルド番号です。 </param>
        /// <returns> 形式と範囲が妥当な場合は true です。 </returns>
        public static bool TryParseVersion(string version, out string bundleVersion, out int versionCode)
        {
            bundleVersion = string.Empty;
            versionCode = 0;
            if (string.IsNullOrWhiteSpace(version))
            {
                return false;
            }

            Match match = VERSION_PATTERN.Match(version.Trim());
            if (!match.Success)
            {
                return false;
            }

            int major = int.Parse(match.Groups[1].Value);
            int minor = int.Parse(match.Groups[2].Value);
            int patch = int.Parse(match.Groups[3].Value);
            if (major > MAX_MAJOR || minor > MAX_MINOR || patch > MAX_PATCH)
            {
                return false;
            }

            bool isRc = match.Groups[4].Success;
            int releaseSlot = FINAL_RELEASE_SLOT;
            if (isRc)
            {
                int rcNumber = int.Parse(match.Groups[4].Value);
                if (rcNumber < 1 || rcNumber >= FINAL_RELEASE_SLOT)
                {
                    return false;
                }

                releaseSlot = rcNumber;
                bundleVersion = $"{major}.{minor}.{patch}-rc.{rcNumber}";
            }
            else
            {
                bundleVersion = $"{major}.{minor}.{patch}";
            }

            // Android の versionCode 上限（2100000000）以内で、rc.1 < rc.2 < 正式版 < 次パッチ の単調増加を保証する。
            versionCode = major * MAJOR_FACTOR + minor * MINOR_FACTOR + patch * PATCH_FACTOR + releaseSlot;
            return true;
        }

        /// <summary>
        ///     適用した版番号を、適用前の値へ戻します。
        /// </summary>
        public static void Restore()
        {
            if (!_hasSavedState)
            {
                return;
            }

            PlayerSettings.bundleVersion = _savedBundleVersion;
            PlayerSettings.Android.bundleVersionCode = _savedAndroidVersionCode;
            PlayerSettings.iOS.buildNumber = _savedIosBuildNumber;
            PlayerSettings.macOS.buildNumber = _savedMacBuildNumber;
            _hasSavedState = false;
        }

        /// <summary> 版（例: 4.1.0、4.2.0-rc.1）を渡す環境変数名です。 </summary>
        private const string BUILD_VERSION_ENV = "SKC_BUILD_VERSION";

        /// <summary> versionCode でのメジャーの重みです。 </summary>
        private const int MAJOR_FACTOR = 10000000;

        /// <summary> versionCode でのマイナーの重みです。 </summary>
        private const int MINOR_FACTOR = 100000;

        /// <summary> versionCode でのパッチの重みです。 </summary>
        private const int PATCH_FACTOR = 100;

        /// <summary> 正式版用の末尾スロットです（RC は 1..98）。 </summary>
        private const int FINAL_RELEASE_SLOT = 99;

        /// <summary> versionCode の上限（2100000000）に収まるメジャーの最大値です。 </summary>
        private const int MAX_MAJOR = 209;

        /// <summary> 隣と桁が衝突しないマイナーの最大値です。 </summary>
        private const int MAX_MINOR = 99;

        /// <summary> 隣と桁が衝突しないパッチの最大値です。 </summary>
        private const int MAX_PATCH = 999;

        /// <summary> 版の形式です。 </summary>
        private static readonly Regex VERSION_PATTERN = new(@"^(\d{1,3})\.(\d{1,2})\.(\d{1,3})(?:-rc\.([1-9]\d?))?$");

        private static bool _hasSavedState;
        private static string _savedBundleVersion;
        private static int _savedAndroidVersionCode;
        private static string _savedIosBuildNumber;
        private static string _savedMacBuildNumber;
    }
}
