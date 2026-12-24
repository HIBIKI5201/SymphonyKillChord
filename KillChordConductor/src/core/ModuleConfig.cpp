#include "ModuleConfig.h"

#include <nlohmann/json.hpp>

#include <algorithm>
#include <set>
#include <stdexcept>

namespace skc::conductor
{
    namespace
    {
        using Json = nlohmann::json;

        /// <summary>
        ///     文字列の欄を読む。必須なのに無いか、文字列でなければ例外にする。
        /// </summary>
        std::string ReadString(const Json& node, const char* key, const std::string& where, bool isRequired)
        {
            auto it = node.find(key);
            bool isMissing = it == node.end() || it->is_null();
            if (isMissing && !isRequired) { return std::string(); }
            if (isMissing || !it->is_string() || (isRequired && it->get<std::string>().empty()))
            {
                throw std::runtime_error(where + " の \"" + key + "\" は" + (isRequired ? "空でない" : "") + "文字列で書いてください。");
            }

            return it->get<std::string>();
        }

        /// <summary>
        ///     文字列の配列の欄を読む。無ければ空。
        /// </summary>
        std::vector<std::string> ReadStrings(const Json& node, const char* key, const std::string& where)
        {
            std::vector<std::string> values;
            auto it = node.find(key);
            if (it == node.end() || it->is_null()) { return values; }

            bool isStringArray = it->is_array() && std::all_of(it->begin(), it->end(), [](const Json& value) { return value.is_string(); });
            if (!isStringArray) { throw std::runtime_error(where + " の \"" + key + "\" は文字列の配列で書いてください。"); }

            for (const Json& value : *it) { values.push_back(value.get<std::string>()); }

            return values;
        }

        /// <summary>
        ///     リポジトリの中を指すパス（/ 区切り）でなければ例外にする。消す操作に使うので、外を指せないようにする。
        /// </summary>
        void RequireInnerPath(const std::string& path, const std::string& where)
        {
            bool isValid = !path.empty() && path.front() != '/' && path.back() != '/' && path.front() != '-'
                && path.find_first_of("\\:*?\"<>|") == std::string::npos && path.find("//") == std::string::npos;
            std::string padded = "/" + path + "/";
            isValid = isValid && padded.find("/../") == std::string::npos && padded.find("/./") == std::string::npos
                && padded.rfind("/.git/", 0) != 0;
            if (!isValid) { throw std::runtime_error(where + " のパス \"" + path + "\" は、リポジトリのルートからの / 区切りで書いてください。"); }
        }

        /// <summary>
        ///     種類の文字列を読む。
        /// </summary>
        ModuleKind ParseKind(const std::string& name, const std::string& where)
        {
            for (ModuleKind kind : { ModuleKind::Core, ModuleKind::Directory, ModuleKind::Submodule })
            {
                if (name == ModuleKindName(kind)) { return kind; }
            }

            throw std::runtime_error(where + " の \"kind\" は core・directory・submodule のどれかです（\"" + name + "\" と書かれています）。");
        }

        /// <summary>
        ///     モジュール1つ分を読む。
        /// </summary>
        ModuleEntry ParseModule(const Json& node, std::size_t index, const std::vector<RoleEntry>& roles)
        {
            std::string where = "modules[" + std::to_string(index) + "]";
            if (!node.is_object()) { throw std::runtime_error(where + " はオブジェクトで書いてください。"); }

            ModuleEntry entry;
            entry.Id = ReadString(node, "id", where, true);
            where += "（" + entry.Id + "）";
            bool isIdValid = entry.Id.front() != '-' && std::all_of(entry.Id.begin(), entry.Id.end(),
                [](char c) { return (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-'; });
            if (!isIdValid) { throw std::runtime_error(where + " の \"id\" は英小文字・数字・ハイフンで書いてください。"); }

            entry.Name = ReadString(node, "name", where, true);
            entry.Description = ReadString(node, "description", where, false);
            entry.Audience = ReadString(node, "audience", where, false);
            entry.Kind = ParseKind(ReadString(node, "kind", where, true), where);
            entry.Path = ReadString(node, "path", where, entry.Kind != ModuleKind::Core);
            entry.Submodules = ReadStrings(node, "submodules", where);
            entry.LockFile = ReadString(node, "lockFile", where, false);
            entry.Processes = ReadStrings(node, "processes", where);
            entry.RecommendedRoles = ReadStrings(node, "recommendedRoles", where);

            if (!entry.Path.empty()) { RequireInnerPath(entry.Path, where); }
            if (!entry.LockFile.empty()) { RequireInnerPath(entry.LockFile, where); }
            for (const std::string& submodule : entry.Submodules) { RequireInnerPath(submodule, where); }

            if (entry.Kind != ModuleKind::Directory && !entry.Submodules.empty())
            {
                throw std::runtime_error(where + " の \"submodules\" は、kind が directory のときだけ書けます。");
            }

            if (entry.Kind == ModuleKind::Core && !entry.Path.empty()) { throw std::runtime_error(where + " は core なので \"path\" は書けません。"); }
            if (entry.Kind == ModuleKind::Submodule) { entry.Submodules = { entry.Path }; }
            if (entry.Kind == ModuleKind::Directory && entry.Path.find('/') != std::string::npos)
            {
                throw std::runtime_error(where + " の \"path\" は、ルート直下のフォルダにしてください。");
            }

            for (const std::string& submodule : entry.Submodules)
            {
                if (entry.Kind == ModuleKind::Directory && submodule.rfind(entry.Path + "/", 0) != 0)
                {
                    throw std::runtime_error(where + " のサブモジュール \"" + submodule + "\" は、\"" + entry.Path + "\" の中のものにしてください。");
                }
            }

            for (const std::string& role : entry.RecommendedRoles)
            {
                bool isKnown = std::any_of(roles.begin(), roles.end(), [&](const RoleEntry& known) { return known.Id == role; });
                if (!isKnown) { throw std::runtime_error(where + " の役職 \"" + role + "\" が home.json にありません。"); }
            }

            return entry;
        }
    }

    const ModuleEntry* ModuleConfig::Find(const std::string& id) const
    {
        auto it = std::find_if(Modules.begin(), Modules.end(), [&](const ModuleEntry& entry) { return entry.Id == id; });
        return it == Modules.end() ? nullptr : &*it;
    }

    const char* ModuleKindName(ModuleKind kind)
    {
        switch (kind)
        {
            case ModuleKind::Directory:
                return "directory";
            case ModuleKind::Submodule:
                return "submodule";
            default:
                return "core";
        }
    }

    ModuleConfigResult ParseModuleConfig(const std::string& jsonText, const std::vector<RoleEntry>& roles)
    {
        ModuleConfigResult result;
        try
        {
            Json root = Json::parse(jsonText);
            if (!root.is_object()) { throw std::runtime_error("ファイルの一番外側はオブジェクトにしてください。"); }

            auto version = root.find("version");
            if (version == root.end() || !version->is_number_integer()) { throw std::runtime_error("\"version\"（整数）がありません。"); }
            if (version->get<int>() != ModuleConfig::SUPPORTED_VERSION)
            {
                throw std::runtime_error("\"version\" が " + std::to_string(version->get<int>()) +
                    " です。このツールは " + std::to_string(ModuleConfig::SUPPORTED_VERSION) + " だけ読めます。ツールを新しくしてください。");
            }

            if (auto access = root.find("access"); access != root.end())
            {
                if (!access->is_object()) { throw std::runtime_error("\"access\" はオブジェクトで書いてください。"); }

                result.Config.AccessText = ReadString(*access, "text", "access", false);
                result.Config.AccessUrl = ReadString(*access, "url", "access", false);
                if (!result.Config.AccessUrl.empty() && result.Config.AccessUrl.rfind("https://", 0) != 0)
                {
                    throw std::runtime_error("access の \"url\" は https:// で始めてください。");
                }
            }

            auto modules = root.find("modules");
            if (modules == root.end() || !modules->is_array() || modules->empty()) { throw std::runtime_error("\"modules\"（1つ以上の配列）がありません。"); }

            std::set<std::string> ids;
            std::set<std::string> paths;
            for (std::size_t i = 0; i < modules->size(); ++i)
            {
                ModuleEntry entry = ParseModule((*modules)[i], i, roles);
                if (!ids.insert(entry.Id).second) { throw std::runtime_error("モジュールの id \"" + entry.Id + "\" が2回以上使われています。"); }

                std::vector<std::string> owned = entry.Submodules;
                if (entry.Kind == ModuleKind::Directory) { owned.push_back(entry.Path); }
                for (const std::string& path : owned)
                {
                    if (!paths.insert(path).second) { throw std::runtime_error("パス \"" + path + "\" が、2つ以上のモジュールに書かれています。"); }
                }

                result.Config.Modules.push_back(std::move(entry));
            }
        }
        catch (const nlohmann::json::exception& exception)
        {
            result.Config = ModuleConfig();
            result.Error = std::string("JSON として読めません: ") + exception.what();
        }
        catch (const std::exception& exception)
        {
            result.Config = ModuleConfig();
            result.Error = exception.what();
        }

        return result;
    }

    std::vector<std::string> RecommendedModules(const ModuleConfig& config, const std::string& role)
    {
        std::vector<std::string> ids;
        for (const ModuleEntry& entry : config.Modules)
        {
            bool isRecommended = std::find(entry.RecommendedRoles.begin(), entry.RecommendedRoles.end(), role) != entry.RecommendedRoles.end();
            if (entry.Kind == ModuleKind::Core || isRecommended) { ids.push_back(entry.Id); }
        }

        return ids;
    }
}
