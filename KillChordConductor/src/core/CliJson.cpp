#include "CliJson.h"

#include "Actions.h"

#include <nlohmann/json.hpp>

#include <algorithm>

namespace skc::conductor
{
    namespace
    {
        using Json = nlohmann::json;

        /// <summary>
        ///     動かし方を文字列にする。
        /// </summary>
        const char* ModeName(RunMode mode)
        {
            return mode == RunMode::Capture ? "capture" : "console";
        }

        /// <summary>
        ///     文字列から動かし方を読む。
        /// </summary>
        RunMode ModeFromName(const std::string& name)
        {
            return name == "capture" ? RunMode::Capture : RunMode::Console;
        }

        /// <summary>
        ///     文字列の欄を読む。無ければ空。
        /// </summary>
        std::string StringOr(const Json& node, const char* key)
        {
            auto it = node.find(key);
            return it != node.end() && it->is_string() ? it->get<std::string>() : std::string();
        }

        /// <summary>JSON に入れるファイル・コミットの数の上限（件数は別に入れる）。</summary>
        constexpr std::size_t MAX_LISTED_ITEMS = 200;

        /// <summary>
        ///     先頭の MAX_LISTED_ITEMS 件を返す。
        /// </summary>
        std::vector<std::string> FirstItems(const std::vector<std::string>& items)
        {
            return std::vector<std::string>(items.begin(), items.begin() + static_cast<std::ptrdiff_t>(std::min(items.size(), MAX_LISTED_ITEMS)));
        }

        /// <summary>
        ///     JSON を読み、例外を理由の文に直す。
        /// </summary>
        template <typename Reader>
        bool ReadJson(const std::string& text, std::string& error, Reader reader)
        {
            error.clear();
            try
            {
                reader(Json::parse(text));
                return true;
            }
            catch (const std::exception& exception)
            {
                error = std::string("CLI の出力を読めません: ") + exception.what();
                return false;
            }
        }
    }

    std::string ScriptListToJson(const std::vector<ListedScript>& scripts)
    {
        Json list = Json::array();
        for (const ListedScript& listed : scripts)
        {
            const ScriptEntry& entry = listed.Entry;
            Json presets = Json::array();
            for (std::size_t i = 0; i < entry.Presets.size(); ++i)
            {
                presets.push_back({
                    { "label", entry.Presets[i].Label },
                    { "args", entry.Presets[i].Args },
                    { "mode", ModeName(entry.ModeFor(i)) },
                });
            }

            list.push_back({
                { "id", entry.Id },
                { "name", entry.Name },
                { "category", entry.Category },
                { "windows", entry.WindowsPath },
                { "mac", entry.MacPath },
                { "description", entry.Description },
                { "confirm", entry.Confirm },
                { "mode", ModeName(entry.Mode) },
                { "elevate", entry.IsElevated },
                { "localOnly", entry.IsLocalOnly },
                { "exists", listed.Exists },
                { "presets", presets },
            });
        }

        return Json{ { "scripts", list } }.dump(2);
    }

    bool ScriptListFromJson(const std::string& text, std::vector<ListedScript>& scripts, std::string& error)
    {
        scripts.clear();
        return ReadJson(text, error, [&](const Json& root)
        {
            for (const Json& node : root.at("scripts"))
            {
                ListedScript listed;
                ScriptEntry& entry = listed.Entry;
                entry.Id = node.at("id").get<std::string>();
                entry.Name = StringOr(node, "name");
                entry.Category = StringOr(node, "category");
                entry.WindowsPath = StringOr(node, "windows");
                entry.MacPath = StringOr(node, "mac");
                entry.Description = StringOr(node, "description");
                entry.Confirm = StringOr(node, "confirm");
                entry.Mode = ModeFromName(StringOr(node, "mode"));
                entry.IsElevated = node.value("elevate", false);
                entry.IsLocalOnly = node.value("localOnly", false);
                listed.Exists = node.value("exists", false);
                for (const Json& presetNode : node.at("presets"))
                {
                    ScriptPreset preset;
                    preset.Label = StringOr(presetNode, "label");
                    preset.Args = presetNode.value("args", std::vector<std::string>());
                    preset.Mode = ModeFromName(StringOr(presetNode, "mode"));
                    entry.Presets.push_back(std::move(preset));
                }

                scripts.push_back(std::move(listed));
            }
        });
    }

    std::string HomeViewToJson(const HomeView& view)
    {
        Json roles = Json::array();
        for (const RoleEntry& role : view.Roles) { roles.push_back({ { "id", role.Id }, { "label", role.Label } }); }

        Json tiles = Json::array();
        for (const HomeTile& tile : view.Tiles)
        {
            Json node = {
                { "id", tile.Id },
                { "title", tile.Title },
                { "note", tile.Note },
                { "roles", tile.Roles },
            };
            if (!tile.Action.empty())
            {
                const BuiltinAction* action = FindBuiltinAction(tile.Action);
                std::vector<std::string> args = action != nullptr ? action->Args : std::vector<std::string>();
                node["action"] = tile.Action;
                node["args"] = args;
                node["command"] = FormatConductorCommand(args);
            }
            else if (tile.Page.empty())
            {
                node["script"] = tile.ScriptId;
                node["presetIndex"] = tile.PresetIndex;
                node["command"] = FormatScriptRunCommand(tile.ScriptId, tile.PresetIndex);
            }
            else
            {
                node["page"] = tile.Page;
            }

            tiles.push_back(std::move(node));
        }

        Json links = Json::array();
        for (const HomeLink& link : view.Links)
        {
            links.push_back({ { "id", link.Id }, { "title", link.Title }, { "note", link.Note }, { "url", link.Url } });
        }

        return Json{ { "role", view.Role }, { "roles", roles }, { "tiles", tiles }, { "links", links } }.dump(2);
    }

    bool HomeViewFromJson(const std::string& text, HomeView& view, std::string& error)
    {
        view = HomeView();
        return ReadJson(text, error, [&](const Json& root)
        {
            view.Role = StringOr(root, "role");
            for (const Json& node : root.at("roles")) { view.Roles.push_back(RoleEntry{ StringOr(node, "id"), StringOr(node, "label") }); }

            for (const Json& node : root.at("tiles"))
            {
                HomeTile tile;
                tile.Id = StringOr(node, "id");
                tile.Title = StringOr(node, "title");
                tile.Note = StringOr(node, "note");
                tile.ScriptId = StringOr(node, "script");
                tile.PresetIndex = node.value("presetIndex", static_cast<std::size_t>(0));
                tile.Page = StringOr(node, "page");
                tile.Action = StringOr(node, "action");
                tile.Roles = node.value("roles", std::vector<std::string>());
                view.Tiles.push_back(std::move(tile));
            }

            if (auto links = root.find("links"); links != root.end())
            {
                for (const Json& node : *links)
                {
                    view.Links.push_back(HomeLink{ StringOr(node, "id"), StringOr(node, "title"), StringOr(node, "note"), StringOr(node, "url") });
                }
            }
        });
    }

    std::string StatusToJson(const ProjectStatus& status)
    {
        Json submodules = Json::array();
        for (const SubmoduleState& submodule : status.Submodules)
        {
            submodules.push_back({ { "path", submodule.Path }, { "state", submodule.State } });
        }

        return Json{
            { "root", status.Root },
            { "git", {
                { "error", status.GitError },
                { "branch", status.Branch },
                { "upstream", status.Upstream },
                { "ahead", status.Ahead },
                { "behind", status.Behind },
                { "changes", status.Changes },
            } },
            { "submodules", submodules },
            { "unity", {
                { "projectVersion", status.UnityVersion },
                { "revision", status.UnityRevision },
                { "cli", status.UnityCliPath },
                { "editor", status.UnityEditorPath },
                { "isOpen", status.IsUnityOpen },
                { "hubInstallUrl", UnityHubInstallUrl(status.UnityVersion, status.UnityRevision) },
            } },
            { "cri", {
                { "project", status.CriProjectPath },
                { "app", status.CriAppPath },
            } },
            { "assets", {
                { "driveFolder", status.DriveFolder },
            } },
            { "docs", {
                { "hasSpecMirror", status.HasSpecMirror },
            } },
            { "secrets", {
                { "file", status.SecretsFile },
                { "isValid", status.IsSecretsFileValid },
                { "emptyKeys", status.EmptySecretKeys },
            } },
        }.dump(2);
    }

    bool StatusFromJson(const std::string& text, ProjectStatus& status, std::string& error)
    {
        status = ProjectStatus();
        return ReadJson(text, error, [&](const Json& root)
        {
            status.Root = StringOr(root, "root");
            const Json& git = root.at("git");
            status.GitError = StringOr(git, "error");
            status.Branch = StringOr(git, "branch");
            status.Upstream = StringOr(git, "upstream");
            status.Ahead = git.value("ahead", 0);
            status.Behind = git.value("behind", 0);
            status.Changes = git.value("changes", 0);
            for (const Json& node : root.at("submodules"))
            {
                status.Submodules.push_back(SubmoduleState{ StringOr(node, "path"), StringOr(node, "state") });
            }

            const Json& unity = root.at("unity");
            status.UnityVersion = StringOr(unity, "projectVersion");
            status.UnityCliPath = StringOr(unity, "cli");
            status.UnityRevision = StringOr(unity, "revision");
            status.UnityEditorPath = StringOr(unity, "editor");
            status.IsUnityOpen = unity.value("isOpen", false);
            if (auto cri = root.find("cri"); cri != root.end())
            {
                status.CriProjectPath = StringOr(*cri, "project");
                status.CriAppPath = StringOr(*cri, "app");
            }

            if (auto assets = root.find("assets"); assets != root.end()) { status.DriveFolder = StringOr(*assets, "driveFolder"); }
            if (auto docs = root.find("docs"); docs != root.end()) { status.HasSpecMirror = docs->value("hasSpecMirror", false); }
            if (auto secrets = root.find("secrets"); secrets != root.end())
            {
                status.SecretsFile = StringOr(*secrets, "file");
                status.IsSecretsFileValid = secrets->value("isValid", false);
                status.EmptySecretKeys = secrets->value("emptyKeys", std::vector<std::string>());
            }
        });
    }

    std::string ModuleListToJson(const ModuleConfig& config, const std::vector<ModuleState>& states, const GitTools& tools)
    {
        Json list = Json::array();
        for (std::size_t i = 0; i < config.Modules.size() && i < states.size(); ++i)
        {
            const ModuleEntry& entry = config.Modules[i];
            const ModuleState& state = states[i];
            list.push_back({
                { "id", entry.Id },
                { "name", entry.Name },
                { "description", entry.Description },
                { "audience", entry.Audience },
                { "kind", ModuleKindName(entry.Kind) },
                { "path", entry.Path },
                { "submodules", entry.Submodules },
                { "recommendedRoles", entry.RecommendedRoles },
                { "state", state.State },
                { "isInstalled", state.IsInstalled },
                { "hasLocalChanges", !state.Changes.empty() },
                { "changeCount", state.Changes.size() },
                { "changes", FirstItems(state.Changes) },
                { "missingSubmodules", state.MissingSubmodules },
                { "hasCache", state.HasCache },
                { "error", state.Error },
            });
        }

        // ファイル名が UTF-8 でないことがあるので、読めないバイトは置き換える。
        return Json{
            { "git", { { "version", tools.Version }, { "supportsSparse", tools.SupportsSparse }, { "hasLfs", tools.HasLfs } } },
            { "access", { { "text", config.AccessText }, { "url", config.AccessUrl } } },
            { "modules", list },
        }.dump(2, ' ', false, Json::error_handler_t::replace);
    }

    std::string ModulePresetToJson(const std::string& role, const std::vector<std::string>& modules)
    {
        return Json{ { "role", role }, { "modules", modules } }.dump(2);
    }

    std::string ModuleApplyResultToJson(const ModuleApplyResult& result)
    {
        Json blockers = Json::array();
        for (const ModuleBlocker& blocker : result.Blockers)
        {
            blockers.push_back({
                { "module", blocker.ModuleId },
                { "kind", blocker.Kind },
                { "message", blocker.Message },
                { "itemCount", blocker.Items.size() },
                { "items", FirstItems(blocker.Items) },
            });
        }

        return Json{
            { "dryRun", result.IsDryRun },
            { "success", result.IsSuccess },
            { "enabled", result.Enabled },
            { "disabled", result.Disabled },
            { "blockers", blockers },
            { "commands", result.Commands },
            { "notes", result.Notes },
        }.dump(2, ' ', false, Json::error_handler_t::replace);
    }

    std::string FormatScriptRunCommand(const std::string& scriptId, std::size_t presetIndex)
    {
        return "conductor scripts run " + scriptId + " --preset " + std::to_string(presetIndex + 1);
    }
}
