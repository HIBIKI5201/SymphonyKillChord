using KillChord.Editor.SourceDataProvider.Core;
using KillChord.Editor.Utility;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine.Serialization;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Editor.AutoBuilder
{
    /// <summary>
    ///     オートビルダーの設定を保持するクラス。
    ///     種別（Release / Demo / Exhibition / SteamDemo）とビルドモード（Master / Develop、展示版は Master だけ）の組み合わせごとに枠を持ちます。
    /// </summary>
    [FilePath(
        ProviderConst.PROJECT_SETTINGS_PATH + nameof(AutoBuilderSettings) + ProviderConst.ASSET_EXT,
        FilePathAttribute.Location.ProjectFolder)]
    /// <summary>
    ///     AutoBuilder のビルド出力先とビルドプロファイルを保持するプロジェクト設定。
    /// </summary>
    [NoAutoStaticsCleanup]
    public partial class AutoBuilderSettings : ScriptableSingleton<AutoBuilderSettings>
    {
        [FormerlySerializedAs("MasterPath")]
        public string ReleaseMasterPath;

        [FormerlySerializedAs("MasterBuildProfiles")]
        public BuildProfile[] ReleaseMasterBuildProfiles;

        [FormerlySerializedAs("DevelopPath")]
        public string ReleaseDevelopPath;

        [FormerlySerializedAs("DevelopBuildProfiles")]
        public BuildProfile[] ReleaseDevelopBuildProfiles;

        public string DemoMasterPath;
        public BuildProfile[] DemoMasterBuildProfiles;

        public string DemoDevelopPath;
        public BuildProfile[] DemoDevelopBuildProfiles;

        [FormerlySerializedAs("DemoExhibitionPath")]
        public string ExhibitionMasterPath;

        [FormerlySerializedAs("DemoExhibitionBuildProfiles")]
        public BuildProfile[] ExhibitionMasterBuildProfiles;

        public string SteamDemoMasterPath;
        public BuildProfile[] SteamDemoMasterBuildProfiles;

        public string SteamDemoDevelopPath;
        public BuildProfile[] SteamDemoDevelopBuildProfiles;

        /// <summary> 画面表示とCLIで扱う自動ビルドの枠一覧です。 </summary>
        internal static readonly AutoBuildSlot[] SLOTS =
        {
            new(AutoBuildVariant.Release, AutoBuildMode.Master, nameof(ReleaseMasterPath), nameof(ReleaseMasterBuildProfiles)),
            new(AutoBuildVariant.Release, AutoBuildMode.Development, nameof(ReleaseDevelopPath), nameof(ReleaseDevelopBuildProfiles)),
            new(AutoBuildVariant.Demo, AutoBuildMode.Master, nameof(DemoMasterPath), nameof(DemoMasterBuildProfiles)),
            new(AutoBuildVariant.Demo, AutoBuildMode.Development, nameof(DemoDevelopPath), nameof(DemoDevelopBuildProfiles)),
            new(AutoBuildVariant.Exhibition, AutoBuildMode.Master, nameof(ExhibitionMasterPath), nameof(ExhibitionMasterBuildProfiles)),
            new(AutoBuildVariant.SteamDemo, AutoBuildMode.Master, nameof(SteamDemoMasterPath), nameof(SteamDemoMasterBuildProfiles)),
            new(AutoBuildVariant.SteamDemo, AutoBuildMode.Development, nameof(SteamDemoDevelopPath), nameof(SteamDemoDevelopBuildProfiles)),
        };

        /// <summary>
        ///     出力先パスが空でなく、末尾がスラッシュで終わっているかを判定する。
        /// </summary>
        public static bool IsPathValid(string path)
        {
            return !IsPathNullOrEmpty(path) && IsPathEndsWithSlash(path);
        }

        /// <summary>
        ///     出力先パスが未設定かを判定する。
        /// </summary>
        public static bool IsPathNullOrEmpty(string path)
        {
            return string.IsNullOrEmpty(path);
        }

        /// <summary>
        ///     出力先パスの末尾がスラッシュまたはバックスラッシュかを判定する。
        /// </summary>
        public static bool IsPathEndsWithSlash(string path)
        {
            if (path.Length < 1) { return false; }

            return path[^1] == '/' || path[^1] == '\\';
        }

        /// <summary>
        ///     ビルドプロファイルの配列が空でなく、null や重複を含まないかを判定する。
        /// </summary>
        public static bool IsBuildProfilesValid(BuildProfile[] profiles)
        {
            return !IsBuildProfilesNullOrEmpty(profiles) && !HasEmptyBuildProfile(profiles) && !HasDuplicateBuildProfiles(profiles);
        }

        /// <summary>
        ///     ビルドプロファイルの配列が未設定または空かを判定する。
        /// </summary>
        public static bool IsBuildProfilesNullOrEmpty(BuildProfile[] profiles)
        {
            return profiles == null || profiles.Length == 0;
        }

        /// <summary>
        ///     ビルドプロファイルの配列に null の要素が含まれるかを判定する。
        /// </summary>
        public static bool HasEmptyBuildProfile(BuildProfile[] profiles)
        {
            foreach (BuildProfile profile in profiles)
            {
                if (profile == null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     ビルドプロファイルの配列に同じプロファイルが重複して含まれるかを判定する。
        /// </summary>
        public static bool HasDuplicateBuildProfiles(BuildProfile[] profiles)
        {
            HashSet<BuildProfile> uniqueProfiles = new();

            foreach (BuildProfile profile in profiles)
            {
                if (profile == null) { continue; }
                if (!uniqueProfiles.Add(profile))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     設定をファイルへ保存する。
        /// </summary>
        public static void Save() => instance.Save(true);

        /// <summary>
        ///     種別とモードに対応する枠を取得します。
        /// </summary>
        /// <param name="variant"> 種別です。 </param>
        /// <param name="mode"> ビルドモードです。 </param>
        /// <param name="slot"> 見つかった枠です。 </param>
        /// <returns> 枠が見つかった場合はtrueです。 </returns>
        internal static bool TryGetSlot(AutoBuildVariant variant, AutoBuildMode mode, out AutoBuildSlot slot)
        {
            foreach (AutoBuildSlot candidate in SLOTS)
            {
                if (candidate.Variant == variant && candidate.Mode == mode)
                {
                    slot = candidate;
                    return true;
                }
            }

            slot = default;
            return false;
        }

        /// <summary>
        ///     枠の出力先パスを取得します。
        /// </summary>
        /// <param name="slot"> 対象の枠です。 </param>
        /// <returns> 出力先パスです。 </returns>
        internal string GetPath(AutoBuildSlot slot)
        {
            return (slot.Variant, slot.Mode) switch
            {
                (AutoBuildVariant.Release, AutoBuildMode.Master) => ReleaseMasterPath,
                (AutoBuildVariant.Release, AutoBuildMode.Development) => ReleaseDevelopPath,
                (AutoBuildVariant.Demo, AutoBuildMode.Master) => DemoMasterPath,
                (AutoBuildVariant.Demo, AutoBuildMode.Development) => DemoDevelopPath,
                (AutoBuildVariant.Exhibition, AutoBuildMode.Master) => ExhibitionMasterPath,
                (AutoBuildVariant.SteamDemo, AutoBuildMode.Master) => SteamDemoMasterPath,
                (AutoBuildVariant.SteamDemo, AutoBuildMode.Development) => SteamDemoDevelopPath,
                _ => null,
            };
        }

        /// <summary>
        ///     枠に登録されたBuild Profile一覧を取得します。
        /// </summary>
        /// <param name="slot"> 対象の枠です。 </param>
        /// <returns> Build Profile一覧です。 </returns>
        internal BuildProfile[] GetProfiles(AutoBuildSlot slot)
        {
            return (slot.Variant, slot.Mode) switch
            {
                (AutoBuildVariant.Release, AutoBuildMode.Master) => ReleaseMasterBuildProfiles,
                (AutoBuildVariant.Release, AutoBuildMode.Development) => ReleaseDevelopBuildProfiles,
                (AutoBuildVariant.Demo, AutoBuildMode.Master) => DemoMasterBuildProfiles,
                (AutoBuildVariant.Demo, AutoBuildMode.Development) => DemoDevelopBuildProfiles,
                (AutoBuildVariant.Exhibition, AutoBuildMode.Master) => ExhibitionMasterBuildProfiles,
                (AutoBuildVariant.SteamDemo, AutoBuildMode.Master) => SteamDemoMasterBuildProfiles,
                (AutoBuildVariant.SteamDemo, AutoBuildMode.Development) => SteamDemoDevelopBuildProfiles,
                _ => null,
            };
        }
    }
}
