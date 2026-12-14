using System.IO;
using System.Linq;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.Build.Profile;

namespace KillChord.Editor.AutoBuilder
{
    /// <summary>
    ///     起動中の Editor で AutoBuilder を Unity CLI（unity command）から使うためのコマンドです。
    ///     CI が使う AutoBuilder.RunFromCli・ExportProfileNamesFromCli はそのまま残し、ここは薄い入口だけを持ちます。
    /// </summary>
    internal static class AutoBuilderCliCommands
    {
        /// <summary>
        ///     種別・モード・プロファイル名に当てはまるビルドプロファイルと、その出力先を 1 件ずつ返します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="gameDataVariant"> release、demo、exhibition、steamdemo のいずれかです。 </param>
        /// <param name="buildMode"> Development または Master です。空なら両方です。 </param>
        /// <param name="selectedProfiles"> カンマ区切りのプロファイル名です。部分一致で絞り込みます。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand("skc_list_build_profiles", "List the AutoBuilder build profiles and output paths for a variant.",
            Effect = CommandEffect.ReadOnly)]
        internal static ExitCode ListBuildProfiles(
            CommandContext cmd,
            [CliArg("gameDataVariant", "release, demo, exhibition or steamdemo", Required = true)] string gameDataVariant,
            [CliArg("buildMode", "Development or Master. Both when omitted")] string buildMode = null,
            [CliArg("selectedProfiles", "Comma-separated profile names to keep, e.g. Windows,Android")] string selectedProfiles = null)
        {
            if (!AutoBuilder.TryResolveProfiles(gameDataVariant, buildMode, selectedProfiles, out BuildProfile[] profiles))
            {
                cmd.Log.Error("No build profiles matched. See the Unity console for the reason.");
                return ExitCode.NotFound;
            }

            string baseOutputDirectory = AutoBuilder.ResolveBaseOutputDirectory();
            foreach (BuildProfile profile in profiles)
            {
                cmd.Result.WriteRecord(new
                {
                    profile = profile.name,
                    assetPath = AssetDatabase.GetAssetPath(profile),
                    outputPath = Path.Combine(baseOutputDirectory, profile.name),
                });
            }

            return ExitCode.Success;
        }

        /// <summary>
        ///     当てはまるビルドプロファイルの自動ビルドを、起動中の Editor で始めます。
        ///     ビルドはプロファイルの切り替えでドメインリロードを挟むため、開始したことだけを返します。
        /// </summary>
        /// <param name="cmd"> コマンドの実行情報です。 </param>
        /// <param name="gameDataVariant"> release、demo、exhibition、steamdemo のいずれかです。 </param>
        /// <param name="buildMode"> Development または Master です。空なら両方です。 </param>
        /// <param name="selectedProfiles"> カンマ区切りのプロファイル名です。部分一致で絞り込みます。 </param>
        /// <returns> 終了コードです。 </returns>
        [CliCommand("skc_build", "Start an AutoBuilder build in the running Editor. Poll skc_preflight_status for isAutoBuildRunning.",
            Effect = CommandEffect.Additive)]
        internal static ExitCode Build(
            CommandContext cmd,
            [CliArg("gameDataVariant", "release, demo, exhibition or steamdemo", Required = true)] string gameDataVariant,
            [CliArg("buildMode", "Development or Master. Both when omitted")] string buildMode = null,
            [CliArg("selectedProfiles", "Comma-separated profile names to keep, e.g. Windows,Android")] string selectedProfiles = null)
        {
            // 二重に始めると進行状況（SessionState）を上書きするので、実行中なら断る。
            if (AutoBuildExecuter.IsRunning)
            {
                cmd.Log.Error("An AutoBuilder build is already running.");
                return ExitCode.Failed;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                cmd.Log.Error("Stop Play Mode before starting a build.");
                return ExitCode.Failed;
            }

            if (!AutoBuilder.TryResolveProfiles(gameDataVariant, buildMode, selectedProfiles, out BuildProfile[] profiles))
            {
                cmd.Log.Error("No build profiles matched. See the Unity console for the reason.");
                return ExitCode.NotFound;
            }

            // ビルド中はメインスレッドが長く止まるので、応答を返してから次のフレームで始める。
            string baseOutputDirectory = AutoBuilder.ResolveBaseOutputDirectory();
            EditorApplication.delayCall += () => AutoBuildExecuter.Run(baseOutputDirectory, profiles, isBatchMode: false);

            cmd.Result.Write(new
            {
                started = true,
                outputDirectory = baseOutputDirectory,
                profiles = profiles.Select(profile => profile.name).ToArray(),
            });
            return ExitCode.Success;
        }
    }
}
