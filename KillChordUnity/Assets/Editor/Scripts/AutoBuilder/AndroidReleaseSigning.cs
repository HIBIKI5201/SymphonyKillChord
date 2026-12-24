using System;
using System.IO;
using System.Linq;
using KillChord.Editor.Utility;
using UnityEditor;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Editor.AutoBuilder
{
    /// <summary>
    ///     自動ビルドで Android のプレイヤーをアップロード鍵で署名するための設定を、一時的に適用します。
    ///     設定は環境変数（CI）を優先し、無ければ共通秘密設定ファイル（Secrets/secrets.json）の同じ名前のキーから読みます。
    ///     鍵のパスとパスワードは ProjectSettings に保存せず、ビルドが終わったら元の設定へ戻します。
    /// </summary>
    [NoAutoStaticsCleanup]
    internal static partial class AndroidReleaseSigning
    {
        /// <summary>
        ///     Android のビルドの直前に呼び、署名の設定を適用します。
        /// </summary>
        /// <param name="target"> これからビルドするプラットフォームです。 </param>
        /// <param name="profileName"> ログに出すビルドプロファイル名です。 </param>
        /// <returns> ビルドを続けてよい場合は true です。署名が必須なのに設定が足りない場合は false です。 </returns>
        public static bool TryApply(BuildTarget target, string profileName)
        {
            if (target != BuildTarget.Android)
            {
                return true;
            }

            // 環境変数か共通秘密設定ファイルから、鍵の場所・別名・パスワードを読む。
            string keystorePath = ReadSetting(KEYSTORE_PATH_ENV);
            string keystorePass = ReadSetting(KEYSTORE_PASS_ENV);
            string keyaliasName = ReadSetting(KEYALIAS_NAME_ENV);
            string keyaliasPass = ReadSetting(KEYALIAS_PASS_ENV);
            bool isRequired = string.Equals(
                Environment.GetEnvironmentVariable(SIGNING_REQUIRED_ENV),
                "true",
                StringComparison.OrdinalIgnoreCase);

            // 空の設定の名前を集める。値はログに出さない。
            string missingNames = string.Join("・", new[]
            {
                string.IsNullOrEmpty(keystorePath) ? KEYSTORE_PATH_ENV : null,
                string.IsNullOrEmpty(keystorePass) ? KEYSTORE_PASS_ENV : null,
                string.IsNullOrEmpty(keyaliasName) ? KEYALIAS_NAME_ENV : null,
                string.IsNullOrEmpty(keyaliasPass) ? KEYALIAS_PASS_ENV : null,
            }.Where(name => name != null));

            if (missingNames.Length > 0)
            {
                if (isRequired)
                {
                    Debug.LogError($"[{nameof(AndroidReleaseSigning)}] {profileName} はリリース署名が必須ですが、次の設定が空です: {missingNames}。デバッグ署名の APK/AAB は Google Play に提出できないため、ビルドを止めます。");
                    return false;
                }

                Debug.LogWarning($"[{nameof(AndroidReleaseSigning)}] {profileName} は署名の設定が空のため（{missingNames}）、デバッグ署名でビルドします。");
                return true;
            }

            if (!File.Exists(keystorePath))
            {
                if (isRequired)
                {
                    Debug.LogError(
                        $"[{nameof(AndroidReleaseSigning)}] {profileName} の署名に使う鍵ファイルが見つかりません: {keystorePath}");
                    return false;
                }

                Debug.LogWarning($"[{nameof(AndroidReleaseSigning)}] {profileName} の署名に使う鍵ファイルが見つからないため、デバッグ署名でビルドします: {keystorePath}");
                return true;
            }

            // 元の設定を覚えてから、署名の設定を入れる。
            if (!_hasSavedState)
            {
                _savedUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
                _savedKeystoreName = PlayerSettings.Android.keystoreName;
                _savedKeyaliasName = PlayerSettings.Android.keyaliasName;
                _hasSavedState = true;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyaliasName;
            PlayerSettings.Android.keyaliasPass = keyaliasPass;

            Debug.Log($"[{nameof(AndroidReleaseSigning)}] {profileName} をアップロード鍵（別名 {keyaliasName}）で署名します。");
            return true;
        }

        /// <summary>
        ///     適用した署名の設定を、適用前の値へ戻します。パスワードは空にします。
        /// </summary>
        public static void Restore()
        {
            if (!_hasSavedState)
            {
                return;
            }

            PlayerSettings.Android.useCustomKeystore = _savedUseCustomKeystore;
            PlayerSettings.Android.keystoreName = _savedKeystoreName;
            PlayerSettings.Android.keyaliasName = _savedKeyaliasName;
            PlayerSettings.Android.keystorePass = string.Empty;
            PlayerSettings.Android.keyaliasPass = string.Empty;
            _hasSavedState = false;
        }

        /// <summary>
        ///     署名の設定を1つ読みます。環境変数を優先し、空なら共通秘密設定ファイルの同じ名前のキーを使います。
        /// </summary>
        /// <param name="name"> 環境変数名で、共通秘密設定ファイルのキー名です。 </param>
        /// <returns> 設定値です。どちらにも無ければ空文字です。 </returns>
        private static string ReadSetting(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? SharedSecrets.GetValue(name) : value;
        }

        /// <summary> 鍵ファイル（.keystore / .jks）の絶対パスを渡す環境変数名です。 </summary>
        private const string KEYSTORE_PATH_ENV = "SKC_ANDROID_KEYSTORE_PATH";

        /// <summary> 鍵ファイルのパスワードを渡す環境変数名です。 </summary>
        private const string KEYSTORE_PASS_ENV = "SKC_ANDROID_KEYSTORE_PASS";

        /// <summary> 鍵の別名を渡す環境変数名です。 </summary>
        private const string KEYALIAS_NAME_ENV = "SKC_ANDROID_KEYALIAS_NAME";

        /// <summary> 鍵の別名のパスワードを渡す環境変数名です。 </summary>
        private const string KEYALIAS_PASS_ENV = "SKC_ANDROID_KEYALIAS_PASS";

        /// <summary> true のとき、署名の設定が無ければビルドを止めることを表す環境変数名です。 </summary>
        private const string SIGNING_REQUIRED_ENV = "SKC_ANDROID_SIGNING_REQUIRED";

        private static bool _hasSavedState;
        private static bool _savedUseCustomKeystore;
        private static string _savedKeystoreName;
        private static string _savedKeyaliasName;
    }
}
