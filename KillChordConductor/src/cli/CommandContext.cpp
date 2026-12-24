#include "CommandContext.h"

#include "ExitCodes.h"
#include "Platform.h"
#include "RepositoryRoot.h"

#include <fstream>
#include <optional>
#include <sstream>

namespace skc::conductor::cli
{
    namespace
    {
        /// <summary>ホーム画面の登録ファイル（リポジトリのルートから）。</summary>
        constexpr const char* HOME_CONFIG_RELATIVE_PATH = "KillChordConductor/home.json";

        /// <summary>
        ///     リポジトリのルートを決める。
        /// </summary>
        std::optional<std::filesystem::path> ResolveRoot(const CliArgs& args)
        {
            std::string explicitRoot = args.Value("root");
            if (!explicitRoot.empty())
            {
                std::filesystem::path root = Utf8ToPath(explicitRoot);
                std::error_code error;
                if (std::filesystem::is_regular_file(root / SCRIPT_CONFIG_RELATIVE_PATH, error)) { return root; }

                return std::nullopt;
            }

            std::optional<std::filesystem::path> root = FindRepositoryRoot(std::filesystem::current_path());
            if (!root.has_value()) { root = FindRepositoryRoot(ExecutableDirectory()); }

            return root;
        }
    }

    bool ReadAllText(const std::filesystem::path& path, std::string& text)
    {
        std::ifstream stream(path, std::ios::binary);
        if (!stream) { return false; }

        std::ostringstream buffer;
        buffer << stream.rdbuf();
        text = buffer.str();
        if (text.rfind("\xEF\xBB\xBF", 0) == 0) { text.erase(0, 3); }

        return true;
    }

    int Fail(int exitCode, const std::string& message)
    {
        WriteError("conductor: " + message + "\n");
        return exitCode;
    }

    int LoadContext(Context& context)
    {
        std::optional<std::filesystem::path> root = ResolveRoot(context.Args);
        if (!root.has_value())
        {
            return Fail(EXIT_PRECONDITION, std::string("リポジトリが見つかりません。リポジトリの中で動かすか、--root で指定してください（")
                + SCRIPT_CONFIG_RELATIVE_PATH + " のあるフォルダを探しています）。");
        }

        context.Root = *root;
        std::string text;
        if (!ReadAllText(context.Root / SCRIPT_CONFIG_RELATIVE_PATH, text))
        {
            return Fail(EXIT_FAILED, std::string("登録ファイルを開けません: ") + SCRIPT_CONFIG_RELATIVE_PATH);
        }

        ScriptConfigResult result = ParseScriptConfig(text);
        if (!result.IsSuccess())
        {
            return Fail(EXIT_FAILED, std::string(SCRIPT_CONFIG_RELATIVE_PATH) + " の書き方に誤りがあります: " + result.Error);
        }

        context.Scripts = std::move(result.Config);
        return EXIT_OK;
    }

    int LoadHome(const Context& context, HomeConfig& home)
    {
        std::string text;
        if (!ReadAllText(context.Root / HOME_CONFIG_RELATIVE_PATH, text))
        {
            return Fail(EXIT_FAILED, std::string("ホーム画面の登録ファイルを開けません: ") + HOME_CONFIG_RELATIVE_PATH);
        }

        HomeConfigResult result = ParseHomeConfig(text, context.Scripts);
        if (!result.IsSuccess())
        {
            return Fail(EXIT_FAILED, std::string(HOME_CONFIG_RELATIVE_PATH) + " の書き方に誤りがあります: " + result.Error);
        }

        home = std::move(result.Config);
        return EXIT_OK;
    }

    int LoadSettings(Settings& settings)
    {
        std::filesystem::path path = SettingsFilePath();
        std::string text;
        if (path.empty() || !ReadAllText(path, text))
        {
            settings = Settings();
            return EXIT_OK;
        }

        std::string error;
        settings = ParseSettings(text, error);
        if (!error.empty()) { return Fail(EXIT_FAILED, error + "（" + PathToUtf8(path) + "）"); }

        return EXIT_OK;
    }

    int SaveSettings(const Settings& settings)
    {
        std::filesystem::path path = SettingsFilePath();
        if (path.empty()) { return Fail(EXIT_PRECONDITION, "設定ファイルの場所を決められません（LOCALAPPDATA・HOME がありません）。"); }

        std::error_code error;
        std::filesystem::create_directories(path.parent_path(), error);
        std::filesystem::path temporary = path;
        temporary += ".tmp";
        {
            std::ofstream stream(temporary, std::ios::binary | std::ios::trunc);
            stream << SerializeSettings(settings);
            if (!stream) { return Fail(EXIT_FAILED, "設定ファイルを書けません: " + PathToUtf8(temporary)); }
        }

        std::filesystem::rename(temporary, path, error);
        if (error) { return Fail(EXIT_FAILED, "設定ファイルを書けません: " + PathToUtf8(path) + "（" + error.message() + "）"); }

        return EXIT_OK;
    }

    bool AskYesNo(const std::string& message)
    {
        WriteError(message + "\n[y/N] ");
        std::string answer;
        if (!ReadLine(answer)) { return false; }

        return answer == "y" || answer == "Y" || answer == "yes";
    }

    bool IsFile(const std::filesystem::path& path)
    {
        std::error_code error;
        return !path.empty() && std::filesystem::is_regular_file(path, error);
    }
}
