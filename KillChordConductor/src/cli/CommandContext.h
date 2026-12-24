#pragma once

#include "CliArgs.h"
#include "HomeConfig.h"
#include "ScriptConfig.h"
#include "Settings.h"

#include <filesystem>
#include <string>

namespace skc::conductor::cli
{
    /// <summary>
    ///     コマンドを動かすのに要るもの（リポジトリ・登録）を読んだもの。
    /// </summary>
    struct Context
    {
        /// <summary>引数。</summary>
        CliArgs Args;

        /// <summary>リポジトリのルート。</summary>
        std::filesystem::path Root;

        /// <summary>スクリプトの登録。</summary>
        ScriptConfig Scripts;
    };

    /// <summary>
    ///     ファイルを丸ごと読む。先頭の BOM は外す。
    /// </summary>
    bool ReadAllText(const std::filesystem::path& path, std::string& text);

    /// <summary>
    ///     エラーを1行出して、終了コードを返す。
    /// </summary>
    int Fail(int exitCode, const std::string& message);

    /// <summary>
    ///     リポジトリとスクリプトの登録を読む。
    /// </summary>
    int LoadContext(Context& context);

    /// <summary>
    ///     ホーム画面の登録を読む。
    /// </summary>
    int LoadHome(const Context& context, HomeConfig& home);

    /// <summary>
    ///     この PC だけの設定を読む。ファイルが無ければ空の設定。
    /// </summary>
    int LoadSettings(Settings& settings);

    /// <summary>
    ///     設定を書く（いったん別名で書いてから置き換える）。
    /// </summary>
    int SaveSettings(const Settings& settings);

    /// <summary>
    ///     確認の文を出し、y で答えたかを返す。
    /// </summary>
    bool AskYesNo(const std::string& message);

    /// <summary>
    ///     ファイルがあるかを返す（例外を出さない）。
    /// </summary>
    bool IsFile(const std::filesystem::path& path);
}
