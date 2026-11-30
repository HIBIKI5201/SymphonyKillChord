#pragma once

#include <filesystem>
#include <optional>

namespace skc::conductor
{
    /// <summary>リポジトリのルートから見た、スクリプト登録ファイルの場所。</summary>
    inline constexpr const char* SCRIPT_CONFIG_RELATIVE_PATH = "KillChordConductor/launcher-scripts.json";

    /// <summary>リポジトリのルートから見た、Unity プロジェクトのフォルダ。</summary>
    inline constexpr const char* UNITY_PROJECT_RELATIVE_PATH = "KillChordUnity";

    /// <summary>リポジトリのルートから見た、CRI Atom Craft のプロジェクトのフォルダ（サブモジュール）。</summary>
    inline constexpr const char* CRI_PROJECT_RELATIVE_PATH = "KillChordCRI";

    /// <summary>
    ///     指定のフォルダから上へたどり、スクリプト登録ファイルのあるリポジトリのルートを探す。
    /// </summary>
    /// <param name="start">探し始めるフォルダ（ツールの exe のあるフォルダ）。</param>
    /// <returns>見つかったルート。無ければ空。</returns>
    std::optional<std::filesystem::path> FindRepositoryRoot(const std::filesystem::path& start);
}
