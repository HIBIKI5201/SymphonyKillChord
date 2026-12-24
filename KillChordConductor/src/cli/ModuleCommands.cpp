// モジュール（Unity・CRI・仕様の写しなど）の出し入れ。
// 消す操作を含むので、先にすべて調べ、1つでも止める理由があれば何も変えない。
#include "ModuleCommands.h"

#include "CliJson.h"
#include "ExitCodes.h"
#include "ModuleConfig.h"
#include "ModulePlan.h"
#include "Platform.h"

#include <algorithm>
#include <set>
#include <sstream>

namespace skc::conductor::cli
{
    namespace
    {
        /// <summary>モジュールの定義ファイル（リポジトリのルートから）。</summary>
        constexpr const char* MODULE_CONFIG_RELATIVE_PATH = "KillChordConductor/modules.json";

        /// <summary>sparse-checkout set --cone が使える git の版。</summary>
        constexpr int SPARSE_GIT_MAJOR = 2;

        /// <summary>sparse-checkout set --cone が使える git の版。</summary>
        constexpr int SPARSE_GIT_MINOR = 35;

        /// <summary>確認や文に並べるファイルの数の上限。</summary>
        constexpr std::size_t MAX_SHOWN_ITEMS = 10;

        /// <summary>調べたコミットを並べる数の上限。</summary>
        constexpr const char* MAX_UNPUSHED_COMMITS = "--max-count=50";

        /// <summary>
        ///     リポジトリの、モジュールの出し入れに関わる状態。
        /// </summary>
        struct RepositoryState
        {
            /// <summary>サブモジュール（.gitmodules）。</summary>
            std::vector<SubmoduleDefinition> Submodules;

            /// <summary>Sparse Checkout が効いているか。</summary>
            bool IsSparse = false;

            /// <summary>Sparse Checkout が Cone Mode か。</summary>
            bool IsCone = false;

            /// <summary>Cone Mode で出しているフォルダ。</summary>
            std::vector<std::string> ConeDirectories;

            /// <summary>
            ///     サブモジュールをパスで探す。
            /// </summary>
            const SubmoduleDefinition* Find(const std::string& path) const
            {
                auto it = std::find_if(Submodules.begin(), Submodules.end(), [&](const SubmoduleDefinition& item) { return item.Path == path; });
                return it == Submodules.end() ? nullptr : &*it;
            }
        };

        /// <summary>
        ///     前後の空白・改行を外す。
        /// </summary>
        std::string Trim(const std::string& text)
        {
            constexpr const char* SPACES = " \t\r\n";
            std::size_t start = text.find_first_not_of(SPACES);
            if (start == std::string::npos) { return std::string(); }

            return text.substr(start, text.find_last_not_of(SPACES) - start + 1);
        }

        /// <summary>
        ///     空でない行に分ける。
        /// </summary>
        std::vector<std::string> SplitLines(const std::string& text)
        {
            std::vector<std::string> lines;
            std::istringstream stream(text);
            std::string line;
            while (std::getline(stream, line))
            {
                line = Trim(line);
                if (!line.empty()) { lines.push_back(line); }
            }

            return lines;
        }

        /// <summary>
        ///     git が成功したかを返す。
        /// </summary>
        bool IsOk(const CaptureResult& result)
        {
            return result.IsStarted && result.ExitCode == 0;
        }

        /// <summary>
        ///     git を動かして出力を受ける。
        /// </summary>
        CaptureResult Git(const std::vector<std::string>& args, const std::filesystem::path& folder, const CaptureOptions& options = CaptureOptions())
        {
            std::vector<std::string> argv = { "git" };
            argv.insert(argv.end(), args.begin(), args.end());
            return RunAndCapture(argv, folder, options);
        }

        /// <summary>
        ///     サブモジュールが取り出してあるか（フォルダに .git があるか）を返す。
        /// </summary>
        bool IsCheckedOut(const std::filesystem::path& root, const std::string& path)
        {
            std::error_code error;
            return std::filesystem::exists(root / Utf8ToPath(path) / ".git", error);
        }

        /// <summary>
        ///     サブモジュールのキャッシュ（.git/modules/名前）の場所を返す。
        /// </summary>
        /// <returns>場所。.git/modules の外になるか、調べられなければ空。</returns>
        std::filesystem::path CachePath(const std::filesystem::path& root, const SubmoduleDefinition& submodule)
        {
            CaptureResult result = Git({ "rev-parse", "--git-path", "modules" }, root);
            if (!IsOk(result) || submodule.Name.empty()) { return std::filesystem::path(); }

            std::filesystem::path base = (root / Utf8ToPath(Trim(result.Output))).lexically_normal();
            std::filesystem::path cache = (base / Utf8ToPath(submodule.Name)).lexically_normal();
            std::filesystem::path relative = cache.lexically_relative(base);

            // 消す対象になるので、.git/modules の中を指していることを必ず確かめる。
            if (relative.empty() || relative == "." || *relative.begin() == "..") { return std::filesystem::path(); }

            return cache;
        }

        /// <summary>
        ///     サブモジュールのキャッシュがあるかを返す。
        /// </summary>
        bool HasCache(const std::filesystem::path& root, const SubmoduleDefinition& submodule)
        {
            std::filesystem::path cache = CachePath(root, submodule);
            return !cache.empty() && IsFile(cache / "HEAD");
        }

        /// <summary>
        ///     モジュールの定義を読む。
        /// </summary>
        int LoadModules(const Context& context, const HomeConfig& home, ModuleConfig& modules)
        {
            std::string text;
            if (!ReadAllText(context.Root / MODULE_CONFIG_RELATIVE_PATH, text))
            {
                return Fail(EXIT_FAILED, std::string("モジュールの定義ファイルを開けません: ") + MODULE_CONFIG_RELATIVE_PATH);
            }

            ModuleConfigResult result = ParseModuleConfig(text, home.Roles);
            if (!result.IsSuccess())
            {
                return Fail(EXIT_FAILED, std::string(MODULE_CONFIG_RELATIVE_PATH) + " の書き方に誤りがあります: " + result.Error);
            }

            modules = std::move(result.Config);
            return EXIT_OK;
        }

        /// <summary>
        ///     サブモジュールと Sparse Checkout の状態を読む。
        /// </summary>
        int ReadRepository(const std::filesystem::path& root, RepositoryState& state)
        {
            CaptureResult inside = Git({ "rev-parse", "--show-prefix" }, root);
            if (!inside.IsStarted) { return Fail(EXIT_PRECONDITION, inside.Error); }
            if (inside.ExitCode != 0 || !Trim(inside.Output).empty())
            {
                return Fail(EXIT_PRECONDITION, "git のリポジトリのルートではありません: " + PathToUtf8(root));
            }

            if (IsFile(root / ".gitmodules"))
            {
                CaptureResult modules = Git({ "config", "--file", ".gitmodules", "--list", "-z" }, root);
                if (!IsOk(modules)) { return Fail(EXIT_FAILED, ".gitmodules を読めません。"); }

                state.Submodules = ParseGitmodulesList(modules.Output);
            }

            state.IsSparse = Trim(Git({ "config", "--type=bool", "--get", "core.sparseCheckout" }, root).Output) == "true";
            if (!state.IsSparse) { return EXIT_OK; }

            state.IsCone = Trim(Git({ "config", "--type=bool", "--get", "core.sparseCheckoutCone" }, root).Output) == "true";
            if (state.IsCone)
            {
                CaptureResult list = Git({ "-c", "core.quotepath=false", "sparse-checkout", "list" }, root);
                if (!IsOk(list)) { return Fail(EXIT_FAILED, "Sparse Checkout の設定を読めません（git sparse-checkout list）。"); }

                state.ConeDirectories = SplitLines(list.Output);
            }

            return EXIT_OK;
        }

        /// <summary>
        ///     フォルダの変更（コミットしていない・追跡していないファイル）を足す。
        /// </summary>
        /// <param name="folder">git を動かすフォルダ。</param>
        /// <param name="pathspec">見る範囲。空ならフォルダ全体。</param>
        /// <param name="prefix">結果のパスの前に付けるもの。</param>
        /// <param name="changes">足す先。</param>
        /// <returns>調べられたら true。</returns>
        bool AppendChanges(const std::filesystem::path& folder, const std::string& pathspec, const std::string& prefix, std::vector<std::string>& changes)
        {
            // サブモジュールは別に調べるので、ここでは見ない。
            std::vector<std::string> args = { "status", "--porcelain=v1", "-z", "--untracked-files=all" };
            if (!pathspec.empty()) { args.insert(args.end(), { "--ignore-submodules=all", "--", pathspec }); }

            CaptureResult status = Git(args, folder);
            if (!IsOk(status)) { return false; }

            for (const std::string& path : ParseStatusPaths(status.Output, false)) { changes.push_back(prefix + path); }

            return true;
        }

        /// <summary>
        ///     モジュールの今の状態を調べる。
        /// </summary>
        ModuleState InspectModule(const std::filesystem::path& root, const RepositoryState& repository, const ModuleEntry& entry)
        {
            ModuleState state;
            state.Id = entry.Id;
            std::error_code error;
            if (entry.Kind == ModuleKind::Core)
            {
                state.IsInstalled = true;
                state.State = "installed";
                return state;
            }

            if (entry.Kind == ModuleKind::Directory)
            {
                state.IsInstalled = !repository.IsSparse || (repository.IsCone ? IsInCone(repository.ConeDirectories, entry.Path)
                    : std::filesystem::is_directory(root / Utf8ToPath(entry.Path), error));
                if (state.IsInstalled && !AppendChanges(root, entry.Path, std::string(), state.Changes))
                {
                    state.Error = entry.Path + " の変更を調べられません（git status が失敗しました）。";
                }
            }

            for (const std::string& path : entry.Submodules)
            {
                const SubmoduleDefinition* submodule = repository.Find(path);
                if (IsCheckedOut(root, path))
                {
                    state.IsInstalled = true;
                    if (!AppendChanges(root / Utf8ToPath(path), std::string(), path + "/", state.Changes))
                    {
                        state.Error = path + " の変更を調べられません（git status が失敗しました）。";
                    }
                }
                else
                {
                    state.MissingSubmodules.push_back(path);
                    state.HasCache = state.HasCache || (submodule != nullptr && HasCache(root, *submodule));
                }
            }

            state.State = DecideModuleStateName(state, false);
            return state;
        }

        /// <summary>
        ///     コミットが、親のリポジトリの、送信済みの履歴に記録されたことがあるかを返す。
        ///     浅いクローンでは、記録されたコミットがサブモジュールのリモートのブランチから辿れないため、これで補う。
        /// </summary>
        bool IsRecordedInPushedHistory(const std::filesystem::path& root, const std::string& path, const std::string& commit)
        {
            // .gitmodules の ignore = all が効くと差分に出てこないので、none を指定する。
            CaptureResult log = Git({ "log", "--max-count=1", "--format=%H", "--remotes", "--ignore-submodules=none", "--find-object=" + commit, "--", path }, root);
            return IsOk(log) && !Trim(log.Output).empty();
        }

        /// <summary>
        ///     サブモジュールの、リモートに無いコミットを調べる。
        /// </summary>
        /// <param name="gitArgs">git に先に渡す引数（キャッシュだけのときの --git-dir など）。</param>
        /// <param name="folder">git を動かすフォルダ。</param>
        /// <param name="commits">見つけたコミット（短い番号と題）。</param>
        /// <returns>調べられたら true。</returns>
        bool FindUnpushedCommits(const std::filesystem::path& root, const std::string& path, const std::vector<std::string>& gitArgs,
            const std::filesystem::path& folder, std::vector<std::string>& commits)
        {
            auto list = [&](const std::vector<std::string>& exclusions)
            {
                std::vector<std::string> args = gitArgs;
                args.insert(args.end(), { "log", MAX_UNPUSHED_COMMITS, "--format=%h %s", "--branches", "HEAD", "--not", "--remotes" });
                args.insert(args.end(), exclusions.begin(), exclusions.end());
                args.push_back("--");
                return Git(args, folder);
            };

            CaptureResult result = list({});
            if (!IsOk(result)) { return false; }

            commits = SplitLines(result.Output);
            if (commits.empty()) { return true; }

            std::vector<std::string> headArgs = gitArgs;
            headArgs.insert(headArgs.end(), { "rev-parse", "HEAD" });
            std::string head = Trim(Git(headArgs, folder).Output);
            if (head.empty() || !IsRecordedInPushedHistory(root, path, head)) { return true; }

            result = list({ head });
            if (!IsOk(result)) { return false; }

            commits = SplitLines(result.Output);
            return true;
        }

        /// <summary>
        ///     サブモジュールを外してよいかを調べ、止める理由を足す。
        /// </summary>
        void CheckSubmoduleRemoval(const std::filesystem::path& root, const RepositoryState& repository, const std::string& moduleId,
            const std::string& path, bool isPurging, ModuleApplyResult& result)
        {
            const SubmoduleDefinition* submodule = repository.Find(path);
            if (submodule == nullptr)
            {
                result.Blockers.push_back({ moduleId, "unknown", path + " が .gitmodules にありません。", {} });
                return;
            }

            bool isCheckedOut = IsCheckedOut(root, path);
            bool hasCache = HasCache(root, *submodule);
            if (!isCheckedOut && !(isPurging && hasCache)) { return; }

            // 取り出してあれば普通に、キャッシュだけなら（作業フォルダの設定が残っているので）場所を指定して調べる。
            std::filesystem::path folder = isCheckedOut ? root / Utf8ToPath(path) : root;
            std::vector<std::string> gitArgs;
            if (!isCheckedOut) { gitArgs = { "--git-dir=" + PathToUtf8(CachePath(root, *submodule)), "--work-tree=" + PathToUtf8(root) }; }

            std::vector<std::string> commits;
            if (!FindUnpushedCommits(root, path, gitArgs, folder, commits))
            {
                result.Blockers.push_back({ moduleId, "unknown", path + " に未送信のコミットがあるかを調べられません。壊れているかもしれないので、リードに相談してください。", {} });
            }
            else if (!commits.empty())
            {
                result.Blockers.push_back({ moduleId, "unpushed", path + " に、リモートへ送っていないコミットがあります。push してから外してください。", commits });
            }

            if (isPurging && hasCache)
            {
                std::vector<std::string> args = gitArgs;
                args.insert(args.end(), { "stash", "list" });
                CaptureResult stash = Git(args, folder);
                std::vector<std::string> entries = SplitLines(stash.Output);
                if (!IsOk(stash))
                {
                    result.Blockers.push_back({ moduleId, "unknown", path + " の stash を調べられません。", {} });
                }
                else if (!entries.empty())
                {
                    result.Blockers.push_back({ moduleId, "stash", path + " に stash があります。キャッシュを消すと失われるので、先に戻すか消してください。", entries });
                }
            }

            if (!isCheckedOut) { return; }

            CaptureResult ignored = Git({ "status", "--porcelain=v1", "-z", "--ignored", "--untracked-files=normal" }, folder);
            std::vector<std::string> ignoredPaths = ParseStatusPaths(ignored.Output, true);
            if (!ignoredPaths.empty())
            {
                std::string shown;
                for (std::size_t i = 0; i < ignoredPaths.size() && i < MAX_SHOWN_ITEMS; ++i) { shown += (i == 0 ? "" : "、") + ignoredPaths[i]; }

                result.Notes.push_back(path + " の、git の管理外のファイル " + std::to_string(ignoredPaths.size()) + " 件も消えます（"
                    + shown + (ignoredPaths.size() > MAX_SHOWN_ITEMS ? " ほか" : "") + "）。");
            }
        }

        /// <summary>
        ///     モジュールを外してよいかを調べ、止める理由を足す。
        /// </summary>
        void CheckRemoval(const std::filesystem::path& root, const RepositoryState& repository, const ModuleEntry& entry, const ModuleState& state,
            bool isPurging, ModuleApplyResult& result)
        {
            if (!state.Error.empty()) { result.Blockers.push_back({ entry.Id, "unknown", state.Error, {} }); }
            if (!state.Changes.empty())
            {
                result.Blockers.push_back({ entry.Id, "changes", "「" + entry.Name + "」に、コミットしていない変更が " + std::to_string(state.Changes.size())
                    + " 件あります。コミットするか片付けてから外してください。", state.Changes });
            }

            if (state.IsInstalled && !entry.LockFile.empty() && IsLockFileInUse(root / Utf8ToPath(entry.LockFile)))
            {
                result.Blockers.push_back({ entry.Id, "in_use", "「" + entry.Name + "」を開いているアプリがあります。閉じてからもう一度試してください（閉じているのに出るときは、"
                    + entry.LockFile + " を消してください）。", {} });
            }

            for (const std::string& process : entry.Processes)
            {
                if (state.IsInstalled && IsProcessRunning(process))
                {
                    result.Blockers.push_back({ entry.Id, "in_use", process + " が動いています。保存して閉じてから、もう一度試してください。", {} });
                }
            }

            for (const std::string& path : entry.Submodules) { CheckSubmoduleRemoval(root, repository, entry.Id, path, isPurging, result); }
        }

        /// <summary>
        ///     サブモジュールのリポジトリを読めるかを調べ、読めなければ止める理由を足す。
        /// </summary>
        /// <returns>読めたら true。</returns>
        bool CheckAccess(const std::filesystem::path& root, const RepositoryState& repository, const ModuleConfig& modules, const std::string& moduleId,
            const std::string& path, const CaptureOptions& options, std::vector<ModuleBlocker>& blockers)
        {
            const SubmoduleDefinition* submodule = repository.Find(path);
            if (submodule == nullptr)
            {
                blockers.push_back({ moduleId, "unknown", path + " が .gitmodules にありません。", {} });
                return false;
            }

            std::string origin = Trim(Git({ "config", "--get", "remote.origin.url" }, root).Output);
            std::string url = ResolveSubmoduleUrl(origin, submodule->Url);
            CaptureResult result = Git({ "ls-remote", "--exit-code", "--", url, "HEAD" }, root, options);
            if (IsOk(result)) { return true; }

            if (!result.IsStarted || IsNetworkError(result.Output))
            {
                blockers.push_back({ moduleId, "network", path + " のリポジトリにつながりません。通信を確かめてから、もう一度試してください。",
                    result.IsStarted ? SplitLines(result.Output) : std::vector<std::string>{ result.Error } });
                return false;
            }

            blockers.push_back({ moduleId, "access_denied", path + " を取得できません。" + modules.AccessText
                + (modules.AccessUrl.empty() ? std::string() : "（" + modules.AccessUrl + "）"), SplitLines(result.Output) });
            return false;
        }

        /// <summary>
        ///     conductor modules list。
        /// </summary>
        int ModulesList(const Context& context, const ModuleConfig& modules)
        {
            RepositoryState repository;
            if (int code = ReadRepository(context.Root, repository); code != EXIT_OK) { return code; }

            // 一覧を出すだけなので、サインインの画面は出させない。
            SetEnvironment("GCM_INTERACTIVE", "never");
            std::vector<ModuleState> states;
            for (const ModuleEntry& entry : modules.Modules)
            {
                ModuleState state = InspectModule(context.Root, repository, entry);
                if (context.Args.Has("check-access") && !state.HasCache)
                {
                    CaptureOptions options;
                    options.MergesError = true;
                    for (const std::string& path : state.MissingSubmodules)
                    {
                        std::vector<ModuleBlocker> blockers;
                        if (CheckAccess(context.Root, repository, modules, entry.Id, path, options, blockers)) { continue; }

                        state.Error = blockers.front().Message;
                        state.State = DecideModuleStateName(state, blockers.front().Kind == "access_denied");
                    }
                }

                states.push_back(std::move(state));
            }

            if (context.Args.Has("json"))
            {
                GitTools tools;
                tools.Version = Trim(Git({ "--version" }, context.Root).Output);
                tools.SupportsSparse = IsGitVersionAtLeast(tools.Version, SPARSE_GIT_MAJOR, SPARSE_GIT_MINOR);
                tools.HasLfs = IsOk(Git({ "lfs", "version" }, context.Root));
                WriteOut(ModuleListToJson(modules, states, tools) + "\n");
                return EXIT_OK;
            }

            std::string text;
            for (std::size_t i = 0; i < states.size(); ++i)
            {
                const ModuleEntry& entry = modules.Modules[i];
                const ModuleState& state = states[i];
                std::string name = state.State == "installed" ? "入っている" : state.State == "dirty" ? "入っている（変更 " + std::to_string(state.Changes.size()) + " 件）"
                    : state.State == "incomplete" ? "一部だけ入っている" : state.State == "access_denied" ? "権限が無い" : "入っていない";
                text += entry.Id + "  " + entry.Name + "  " + name + (state.HasCache ? "（キャッシュあり）" : "") + "\n";
                if (!entry.Description.empty()) { text += "      " + entry.Description + "\n"; }
                for (const std::string& path : state.MissingSubmodules) { text += "      取っていない: " + path + "\n"; }
                if (!state.Error.empty()) { text += "      " + state.Error + "\n"; }
            }

            WriteOut(text);
            return EXIT_OK;
        }

        /// <summary>
        ///     conductor modules preset。
        /// </summary>
        int ModulesPreset(const Context& context, const HomeConfig& home, const ModuleConfig& modules)
        {
            std::string role = context.Args.Positional(2);
            if (role.empty()) { return Fail(EXIT_USAGE, "役職を指定してください（conductor home で一覧が出ます）。"); }
            if (home.FindRole(role) == nullptr) { return Fail(EXIT_USAGE, "役職 \"" + role + "\" はありません（conductor home で一覧が出ます）。"); }

            std::vector<std::string> ids = RecommendedModules(modules, role);
            if (context.Args.Has("json"))
            {
                WriteOut(ModulePresetToJson(role, ids) + "\n");
                return EXIT_OK;
            }

            std::string text;
            for (const std::string& id : ids) { text += id + "  " + modules.Find(id)->Name + "\n"; }

            WriteOut(text);
            return EXIT_OK;
        }

        /// <summary>
        ///     出し入れの手順（git のコマンドとキャッシュの削除）。
        /// </summary>
        struct ApplyPlan
        {
            /// <summary>先に外すサブモジュールの git の引数。</summary>
            std::vector<std::vector<std::string>> Deinits;

            /// <summary>消すキャッシュ。</summary>
            std::vector<std::filesystem::path> Purges;

            /// <summary>Sparse Checkout の git の引数。要らなければ空。</summary>
            std::vector<std::string> Sparse;

            /// <summary>取るサブモジュールの git の引数。</summary>
            std::vector<std::vector<std::string>> Updates;
        };

        /// <summary>
        ///     Sparse Checkout を変える要があれば、その引数を決める。
        /// </summary>
        int PlanSparse(const std::filesystem::path& root, const RepositoryState& repository, const ModuleConfig& modules,
            const std::set<std::string>& target, std::vector<std::string>& arguments)
        {
            bool isAllDirectoriesEnabled = std::all_of(modules.Modules.begin(), modules.Modules.end(),
                [&](const ModuleEntry& entry) { return entry.Kind != ModuleKind::Directory || target.count(entry.Id) > 0; });
            if (isAllDirectoriesEnabled && !repository.IsSparse) { return EXIT_OK; }
            if (repository.IsSparse && !repository.IsCone)
            {
                return Fail(EXIT_PRECONDITION, "Sparse Checkout が Cone Mode 以外で設定されているので、変えられません。手で設定したものなら git sparse-checkout disable で戻してください。");
            }

            if (isAllDirectoriesEnabled)
            {
                arguments = { "sparse-checkout", "disable" };
                return EXIT_OK;
            }

            CaptureResult version = Git({ "--version" }, root);
            if (!IsOk(version) || !IsGitVersionAtLeast(version.Output, SPARSE_GIT_MAJOR, SPARSE_GIT_MINOR))
            {
                return Fail(EXIT_PRECONDITION, "git " + std::to_string(SPARSE_GIT_MAJOR) + "." + std::to_string(SPARSE_GIT_MINOR)
                    + " 以降が要ります（今は " + Trim(version.Output) + "）。Git を新しくしてください。");
            }

            CaptureResult top = Git({ "ls-tree", "-d", "-z", "HEAD" }, root);
            if (!IsOk(top)) { return Fail(EXIT_FAILED, "コミットのフォルダの一覧を読めません（git ls-tree）。"); }

            std::vector<std::string> directories;
            for (const std::string& item : SplitNul(top.Output))
            {
                // 1件は「<モード> <種類> <ハッシュ>\t<パス>」。サブモジュール（commit）は、渡すと git が失敗するので除く。
                std::size_t tab = item.find('\t');
                if (tab != std::string::npos && item.find(" tree ") < tab) { directories.push_back(item.substr(tab + 1)); }
            }

            std::vector<std::string> cone = SelectConeDirectories(modules, directories, target);
            std::set<std::string> wanted(cone.begin(), cone.end());
            std::set<std::string> current(repository.ConeDirectories.begin(), repository.ConeDirectories.end());
            if (repository.IsSparse && wanted == current) { return EXIT_OK; }

            arguments = { "sparse-checkout", "set", "--cone" };
            arguments.insert(arguments.end(), cone.begin(), cone.end());
            return EXIT_OK;
        }

        /// <summary>
        ///     git を、出力を流しながら動かす。
        /// </summary>
        /// <returns>成功したら true。</returns>
        bool RunStep(const std::filesystem::path& root, const std::vector<std::string>& arguments, std::string& error)
        {
            std::vector<std::string> argv = { "git" };
            argv.insert(argv.end(), arguments.begin(), arguments.end());
            CaptureResult result = RunToStandardError(argv, root);
            if (IsOk(result)) { return true; }

            error = "git " + arguments[0] + " が失敗しました" + (result.IsStarted ? "（終了コード " + std::to_string(result.ExitCode) + "）。" : ": " + result.Error);
            return false;
        }

        /// <summary>
        ///     フォルダを中身ごと消す。git のオブジェクトは読み取り専用なので、書けるようにしてから消す。
        /// </summary>
        bool RemoveFolder(const std::filesystem::path& folder, std::string& error)
        {
            std::error_code code;
            for (std::filesystem::recursive_directory_iterator it(folder, code), end; !code && it != end; it.increment(code))
            {
                std::error_code ignored;
                if (it->is_symlink(ignored)) { continue; }

                std::filesystem::permissions(it->path(), std::filesystem::perms::owner_write, std::filesystem::perm_options::add, ignored);
            }

            std::filesystem::remove_all(folder, code);
            if (!code) { return true; }

            error = "キャッシュを消せません: " + PathToUtf8(folder) + "（" + code.message() + "）";
            return false;
        }

        /// <summary>
        ///     手順を順に動かす。サブモジュールを外してからフォルダを隠し、フォルダを出してからサブモジュールを取る。
        /// </summary>
        bool RunPlan(const std::filesystem::path& root, const ApplyPlan& plan, std::string& error)
        {
            for (const std::vector<std::string>& arguments : plan.Deinits)
            {
                WriteError("外しています: " + arguments.back() + "\n");
                if (!RunStep(root, arguments, error)) { return false; }
            }

            for (const std::filesystem::path& cache : plan.Purges)
            {
                WriteError("キャッシュを消しています: " + PathToUtf8(cache) + "\n");
                if (!RemoveFolder(cache, error)) { return false; }
            }

            if (!plan.Sparse.empty())
            {
                WriteError("手元に出すフォルダを変えています（ダウンロードがあると、時間がかかります）\n");
                if (!RunStep(root, plan.Sparse, error)) { return false; }
            }

            for (const std::vector<std::string>& arguments : plan.Updates)
            {
                WriteError("取得しています: " + arguments.back() + "（大きいものは時間がかかります）\n");
                if (!RunStep(root, arguments, error)) { return false; }
            }

            return true;
        }

        /// <summary>
        ///     止めた理由を標準エラーに出す。
        /// </summary>
        void WriteBlockers(const std::vector<ModuleBlocker>& blockers)
        {
            for (const ModuleBlocker& blocker : blockers)
            {
                WriteError("conductor: " + blocker.Message + "\n");
                for (std::size_t i = 0; i < blocker.Items.size() && i < MAX_SHOWN_ITEMS; ++i) { WriteError("  " + blocker.Items[i] + "\n"); }
                if (blocker.Items.size() > MAX_SHOWN_ITEMS) { WriteError("  ほか " + std::to_string(blocker.Items.size() - MAX_SHOWN_ITEMS) + " 件\n"); }
            }
        }

        /// <summary>
        ///     結果を出す（--json なら標準出力に JSON、そうでなければ文）。
        /// </summary>
        void WriteResult(const Context& context, const ModuleApplyResult& result)
        {
            WriteBlockers(result.Blockers);
            if (context.Args.Has("json"))
            {
                WriteOut(ModuleApplyResultToJson(result) + "\n");
                return;
            }

            std::string text;
            if (result.IsDryRun && result.Blockers.empty())
            {
                text += result.Commands.empty() ? "変えるものはありません。\n" : "次を動かします（まだ何も変えていません）:\n";
                for (const std::string& command : result.Commands) { text += "  " + command + "\n"; }
            }

            for (const std::string& note : result.Notes) { text += note + "\n"; }
            if (!result.IsDryRun && result.IsSuccess) { text += result.Commands.empty() ? "変えるものはありませんでした。\n" : "終わりました。\n"; }

            WriteOut(text);
        }

        /// <summary>
        ///     コマンドを画面に出す形にする。
        /// </summary>
        std::string JoinForDisplay(const std::vector<std::string>& arguments)
        {
            std::string text;
            for (const std::string& argument : arguments)
            {
                bool needsQuote = argument.find(' ') != std::string::npos;
                text += (text.empty() ? "" : " ") + (needsQuote ? "\"" + argument + "\"" : argument);
            }

            return text;
        }

        /// <summary>
        ///     入れているモジュールを、この PC の設定に書く。
        /// </summary>
        int SaveSelection(const ModuleConfig& modules, const std::set<std::string>& target)
        {
            Settings settings;
            if (int code = LoadSettings(settings); code != EXIT_OK) { return code; }

            std::string value;
            for (const ModuleEntry& entry : modules.Modules)
            {
                if (target.count(entry.Id) > 0) { value += (value.empty() ? "" : ",") + entry.Id; }
            }

            settings.Values[SETTING_MODULES] = value;
            return SaveSettings(settings);
        }

        /// <summary>
        ///     conductor modules apply。
        /// </summary>
        int ModulesApply(const Context& context, const ModuleConfig& modules)
        {
            std::vector<std::string> enable = context.Args.List("enable");
            std::vector<std::string> disable = context.Args.List("disable");
            if (enable.empty() && disable.empty()) { return Fail(EXIT_USAGE, "--enable か --disable で、モジュールの id を指定してください。"); }
            if (std::string error = ValidateModuleSelection(modules, enable, disable); !error.empty()) { return Fail(EXIT_USAGE, error); }

            // 出力を受けて動かすとき（GUI）に、見えない端末で名前とパスワードを待って止まらないようにする。
            SetEnvironment("GIT_TERMINAL_PROMPT", "0");
            RepositoryState repository;
            if (int code = ReadRepository(context.Root, repository); code != EXIT_OK) { return code; }

            bool isPurging = context.Args.Has("purge-cache");
            ModuleApplyResult result;
            result.IsDryRun = context.Args.Has("dry-run");
            ApplyPlan plan;
            std::set<std::string> target;
            auto isListed = [](const std::vector<std::string>& ids, const std::string& id) { return std::find(ids.begin(), ids.end(), id) != ids.end(); };

            for (const ModuleEntry& entry : modules.Modules)
            {
                ModuleState state = InspectModule(context.Root, repository, entry);
                if (isListed(disable, entry.Id))
                {
                    if (!state.IsInstalled && !(isPurging && state.HasCache)) { continue; }

                    result.Disabled.push_back(entry.Id);
                    CheckRemoval(context.Root, repository, entry, state, isPurging, result);
                    for (const std::string& path : entry.Submodules)
                    {
                        const SubmoduleDefinition* submodule = repository.Find(path);
                        if (submodule == nullptr) { continue; }
                        if (IsCheckedOut(context.Root, path)) { plan.Deinits.push_back({ "submodule", "deinit", "-f", "--", path }); }
                        if (isPurging && HasCache(context.Root, *submodule)) { plan.Purges.push_back(CachePath(context.Root, *submodule)); }
                    }

                    continue;
                }

                bool isEnabling = isListed(enable, entry.Id);
                if (state.IsInstalled || isEnabling) { target.insert(entry.Id); }
                if (!isEnabling || (state.IsInstalled && state.MissingSubmodules.empty())) { continue; }

                result.Enabled.push_back(entry.Id);
                CaptureOptions options;
                options.MergesError = true;
                options.TimeoutSeconds = 300;
                for (const std::string& path : state.MissingSubmodules)
                {
                    const SubmoduleDefinition* submodule = repository.Find(path);
                    bool isCached = submodule != nullptr && HasCache(context.Root, *submodule);
                    if (!isCached && !CheckAccess(context.Root, repository, modules, entry.Id, path, options, result.Blockers)) { continue; }

                    // 記録したコミットを気にしないもの（仕様の写し）は、Setup.bat と同じくブランチの最新だけを取る。
                    std::vector<std::string> update = { "submodule", "update", "--init", "--recursive" };
                    if (submodule->IsFollowingBranch) { update.insert(update.end(), { "--remote", "--depth", "1" }); }

                    update.insert(update.end(), { "--", path });
                    plan.Updates.push_back(update);
                }
            }

            if (result.Blockers.empty())
            {
                if (int code = PlanSparse(context.Root, repository, modules, target, plan.Sparse); code != EXIT_OK) { return code; }
            }

            for (const std::vector<std::string>& arguments : plan.Deinits) { result.Commands.push_back("git " + JoinForDisplay(arguments)); }
            for (const std::filesystem::path& cache : plan.Purges) { result.Commands.push_back("（削除）" + PathToUtf8(cache)); }
            if (!plan.Sparse.empty()) { result.Commands.push_back("git " + JoinForDisplay(plan.Sparse)); }
            for (const std::vector<std::string>& arguments : plan.Updates) { result.Commands.push_back("git " + JoinForDisplay(arguments)); }

            if (!result.Blockers.empty())
            {
                result.Commands.clear();
                WriteResult(context, result);
                bool isNetworkOnly = std::all_of(result.Blockers.begin(), result.Blockers.end(), [](const ModuleBlocker& blocker) { return blocker.Kind == "network"; });
                return isNetworkOnly ? EXIT_FAILED : EXIT_PRECONDITION;
            }

            if (result.IsDryRun)
            {
                result.IsSuccess = true;
                WriteResult(context, result);
                return EXIT_OK;
            }

            if (!result.Disabled.empty() && !context.Args.Has("yes"))
            {
                std::string message = "次のモジュールを、この PC から外します（あとで入れ直せます）:\n";
                for (const std::string& id : result.Disabled) { message += "  " + modules.Find(id)->Name + "\n"; }
                for (const std::string& note : result.Notes) { message += note + "\n"; }
                if (!AskYesNo(message + "続けますか？")) { return Fail(EXIT_CANCELLED, "取り消しました。"); }
            }

            std::string error;
            result.IsSuccess = RunPlan(context.Root, plan, error);
            if (!result.IsSuccess) { result.Blockers.push_back({ std::string(), "unknown", error + " 途中まで進んでいることがあるので、conductor modules list で確かめてください。", {} }); }

            // フォルダを隠しても、git の管理外のもの（Unity の Library など）は残る。勝手に消さず、場所だけ伝える。
            for (const std::string& id : result.Disabled)
            {
                const ModuleEntry* entry = modules.Find(id);
                std::error_code code;
                if (result.IsSuccess && entry->Kind == ModuleKind::Directory && std::filesystem::exists(context.Root / Utf8ToPath(entry->Path), code))
                {
                    result.Notes.push_back(entry->Path + " に、git の管理外のファイル（Library など）が残っています。容量を空けるなら、中を確かめてからフォルダを消してください。");
                }
            }

            int code = result.IsSuccess ? EXIT_OK : EXIT_FAILED;
            if (result.IsSuccess) { code = SaveSelection(modules, target); }

            WriteResult(context, result);
            return code;
        }
    }

    int Modules(const Context& context)
    {
        HomeConfig home;
        if (int code = LoadHome(context, home); code != EXIT_OK) { return code; }

        ModuleConfig modules;
        if (int code = LoadModules(context, home, modules); code != EXIT_OK) { return code; }

        std::string action = context.Args.Positional(1);
        if (action == "list" || action.empty()) { return ModulesList(context, modules); }
        if (action == "preset") { return ModulesPreset(context, home, modules); }
        if (action == "apply") { return ModulesApply(context, modules); }
        if (action == "access")
        {
            std::string error;
            if (modules.AccessUrl.empty()) { return Fail(EXIT_FAILED, "案内のページが登録されていません。" + modules.AccessText); }
            if (!OpenWithShell(modules.AccessUrl, error)) { return Fail(EXIT_FAILED, "ブラウザで開けません: " + error); }

            WriteOut(modules.AccessText + "\n");
            return EXIT_OK;
        }

        return Fail(EXIT_USAGE, "modules のあとは list・preset・apply・access のどれかです。");
    }
}
