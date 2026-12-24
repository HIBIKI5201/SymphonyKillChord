#include "ModulePlan.h"

#include <algorithm>
#include <cstdio>
#include <map>

namespace skc::conductor
{
    namespace
    {
        /// <summary>
        ///     一覧に値があるかを返す。
        /// </summary>
        bool Contains(const std::vector<std::string>& values, const std::string& value)
        {
            return std::find(values.begin(), values.end(), value) != values.end();
        }

        /// <summary>
        ///     文字列が接頭辞で始まるかを返す。
        /// </summary>
        bool StartsWith(const std::string& text, const std::string& prefix)
        {
            return text.rfind(prefix, 0) == 0;
        }
    }

    std::string ValidateModuleSelection(const ModuleConfig& config, const std::vector<std::string>& enable, const std::vector<std::string>& disable)
    {
        for (const std::vector<std::string>* ids : { &enable, &disable })
        {
            for (const std::string& id : *ids)
            {
                if (config.Find(id) == nullptr) { return "モジュール \"" + id + "\" はありません（conductor modules list で一覧が出ます）。"; }
            }
        }

        for (const std::string& id : disable)
        {
            const ModuleEntry* entry = config.Find(id);
            if (entry->Kind == ModuleKind::Core) { return "「" + entry->Name + "」は外せません。"; }
            if (Contains(enable, id)) { return "モジュール \"" + id + "\" が、--enable と --disable の両方にあります。"; }
        }

        return std::string();
    }

    std::vector<std::string> SplitNul(const std::string& output)
    {
        std::vector<std::string> parts;
        std::size_t start = 0;
        while (start < output.size())
        {
            std::size_t end = output.find('\0', start);
            if (end == std::string::npos) { end = output.size(); }
            if (end > start) { parts.push_back(output.substr(start, end - start)); }

            start = end + 1;
        }

        return parts;
    }

    std::vector<SubmoduleDefinition> ParseGitmodulesList(const std::string& output)
    {
        // 1件は「submodule.<名前>.<キー>\n<値>」。名前には . と / が入ることがあるので、最後の . で分ける。
        constexpr const char* PREFIX = "submodule.";
        std::vector<SubmoduleDefinition> found;
        std::map<std::string, std::size_t> indexes;
        for (const std::string& item : SplitNul(output))
        {
            std::size_t newline = item.find('\n');
            if (newline == std::string::npos || !StartsWith(item, PREFIX)) { continue; }

            std::string key = item.substr(0, newline);
            std::string value = item.substr(newline + 1);
            std::size_t nameStart = std::string(PREFIX).size();
            std::size_t dot = key.rfind('.');
            if (dot == std::string::npos || dot <= nameStart) { continue; }

            std::string name = key.substr(nameStart, dot - nameStart);
            std::string field = key.substr(dot + 1);
            auto [it, isNew] = indexes.emplace(name, found.size());
            if (isNew)
            {
                found.push_back(SubmoduleDefinition());
                found.back().Name = name;
            }

            SubmoduleDefinition& definition = found[it->second];
            if (field == "path") { definition.Path = value; }
            else if (field == "url") { definition.Url = value; }
            else if (field == "ignore") { definition.IsFollowingBranch = value == "all"; }
        }

        found.erase(std::remove_if(found.begin(), found.end(), [](const SubmoduleDefinition& definition) { return definition.Path.empty(); }), found.end());
        return found;
    }

    std::vector<std::string> ParseStatusPaths(const std::string& output, bool isIgnored)
    {
        std::vector<std::string> paths;
        std::vector<std::string> items = SplitNul(output);
        for (std::size_t i = 0; i < items.size(); ++i)
        {
            const std::string& item = items[i];
            if (item.size() < 4) { continue; }

            if ((item.compare(0, 2, "!!") == 0) == isIgnored) { paths.push_back(item.substr(3)); }

            // 名前の変更・コピーは、次の1件に元のパスが来る。
            if (item[0] == 'R' || item[0] == 'C' || item[1] == 'R' || item[1] == 'C') { ++i; }
        }

        return paths;
    }

    bool IsGitVersionAtLeast(const std::string& versionOutput, int major, int minor)
    {
        int actualMajor = 0;
        int actualMinor = 0;
        std::size_t digit = versionOutput.find_first_of("0123456789");
        if (digit == std::string::npos) { return false; }
        if (std::sscanf(versionOutput.c_str() + digit, "%d.%d", &actualMajor, &actualMinor) != 2) { return false; }

        return actualMajor > major || (actualMajor == major && actualMinor >= minor);
    }

    std::string ResolveSubmoduleUrl(const std::string& originUrl, const std::string& url)
    {
        if (!StartsWith(url, "./") && !StartsWith(url, "../")) { return url; }

        std::string base = originUrl;
        while (!base.empty() && base.back() == '/') { base.pop_back(); }

        std::string rest = url;
        while (true)
        {
            if (StartsWith(rest, "./")) { rest.erase(0, 2); }
            else if (StartsWith(rest, "../"))
            {
                rest.erase(0, 3);

                // git@host:repo.git のように / が無ければ、: までを残す。
                std::size_t slash = base.find_last_of("/\\");
                std::size_t cut = slash != std::string::npos ? slash : base.rfind(':');
                if (cut == std::string::npos) { return rest; }

                base = base.substr(0, base[cut] == ':' ? cut + 1 : cut);
            }
            else { break; }
        }

        return base + (!base.empty() && base.back() == ':' ? "" : "/") + rest;
    }

    bool IsNetworkError(const std::string& gitError)
    {
        for (const char* phrase : { "Could not resolve host", "Couldn't resolve host", "Failed to connect", "Could not connect", "timed out",
                 "Connection refused", "Connection reset", "Network is unreachable" })
        {
            if (gitError.find(phrase) != std::string::npos) { return true; }
        }

        return false;
    }

    bool IsInCone(const std::vector<std::string>& coneDirectories, const std::string& path)
    {
        return std::any_of(coneDirectories.begin(), coneDirectories.end(),
            [&](const std::string& directory) { return directory == path || StartsWith(path, directory + "/"); });
    }

    std::vector<std::string> SelectConeDirectories(const ModuleConfig& config, const std::vector<std::string>& topDirectories,
        const std::set<std::string>& enabled)
    {
        std::vector<std::string> selected;
        for (const std::string& directory : topDirectories)
        {
            bool isExcluded = std::any_of(config.Modules.begin(), config.Modules.end(), [&](const ModuleEntry& entry)
            {
                return entry.Kind == ModuleKind::Directory && entry.Path == directory && enabled.count(entry.Id) == 0;
            });
            if (!isExcluded) { selected.push_back(directory); }
        }

        return selected;
    }

    std::string DecideModuleStateName(const ModuleState& state, bool isAccessDenied)
    {
        if (!state.IsInstalled) { return isAccessDenied ? "access_denied" : "not_installed"; }
        if (!state.MissingSubmodules.empty()) { return isAccessDenied ? "access_denied" : "incomplete"; }

        return state.Changes.empty() ? "installed" : "dirty";
    }
}
