// Windows でのプロセス起動・入出力。
#include "Platform.h"

#include "CommandLine.h"
#include "PipeReader.h"
#include "ProcessTree.h"
#include "TextConvert.h"

#include <windows.h>
#include <shellapi.h>
#include <tlhelp32.h>

#include <cstdlib>
#include <cwctype>
#include <fstream>
#include <sstream>

namespace skc::conductor::cli
{
    namespace
    {
        using win32::Utf8ToWide;
        using win32::WideToUtf8;

        /// <summary>1回に読むバイト数。</summary>
        constexpr DWORD READ_BUFFER_SIZE = 4096;

        /// <summary>
        ///     Windows のエラー番号を文にする。
        /// </summary>
        std::string DescribeError(DWORD error)
        {
            wchar_t* buffer = nullptr;
            DWORD length = FormatMessageW(
                FORMAT_MESSAGE_ALLOCATE_BUFFER | FORMAT_MESSAGE_FROM_SYSTEM | FORMAT_MESSAGE_IGNORE_INSERTS,
                nullptr, error, 0, reinterpret_cast<wchar_t*>(&buffer), 0, nullptr);
            std::wstring message = length > 0 ? std::wstring(buffer, length) : std::wstring();
            if (buffer != nullptr) { LocalFree(buffer); }

            while (!message.empty() && (message.back() == L'\r' || message.back() == L'\n')) { message.pop_back(); }

            return WideToUtf8(message) + "（エラー " + std::to_string(error) + "）";
        }

        /// <summary>
        ///     System32 の cmd.exe・powershell.exe の場所を返す（PATH を書き換えられていても System32 のものを使う）。
        /// </summary>
        ToolPaths SystemToolPaths()
        {
            std::wstring system(MAX_PATH, L'\0');
            UINT length = GetSystemDirectoryW(system.data(), static_cast<UINT>(system.size()));
            system.resize(length);

            ToolPaths tools;
            tools.CmdExe = WideToUtf8(system + L"\\cmd.exe");
            tools.PowerShellExe = WideToUtf8(system + L"\\WindowsPowerShell\\v1.0\\powershell.exe");
            return tools;
        }

        /// <summary>
        ///     標準のハンドルが、コンソールではなくパイプ・ファイルにつながっているかを返す。
        /// </summary>
        bool IsRedirected(HANDLE handle)
        {
            if (handle == nullptr || handle == INVALID_HANDLE_VALUE) { return false; }

            return GetFileType(handle) != FILE_TYPE_CHAR;
        }

        /// <summary>
        ///     標準のハンドルへ書く。コンソールなら UTF-16 で、そうでなければ UTF-8 のまま書く。
        /// </summary>
        void WriteTo(DWORD which, const std::string& text)
        {
            HANDLE handle = GetStdHandle(which);
            if (handle == nullptr || handle == INVALID_HANDLE_VALUE || text.empty()) { return; }

            DWORD written = 0;
            if (!IsRedirected(handle))
            {
                std::wstring wide = Utf8ToWide(text);
                WriteConsoleW(handle, wide.data(), static_cast<DWORD>(wide.size()), &written, nullptr);
                return;
            }

            WriteFile(handle, text.data(), static_cast<DWORD>(text.size()), &written, nullptr);
        }

        /// <summary>
        ///     環境変数を読む。無ければ空。
        /// </summary>
        std::wstring GetEnvironment(const wchar_t* name)
        {
            wchar_t buffer[32768];
            DWORD length = GetEnvironmentVariableW(name, buffer, 32768);
            return length > 0 && length < 32768 ? std::wstring(buffer, length) : std::wstring();
        }

        /// <summary>
        ///     Ctrl+C を無視する（子のスクリプトに任せ、こちらは終わるのを待つ）。
        /// </summary>
        BOOL WINAPI IgnoreControlEvent(DWORD)
        {
            return TRUE;
        }

        /// <summary>
        ///     プロセスが終わるのを待ち、終了コードを返す。
        /// </summary>
        int WaitExitCode(HANDLE process)
        {
            WaitForSingleObject(process, INFINITE);
            DWORD exitCode = 0;
            GetExitCodeProcess(process, &exitCode);
            CloseHandle(process);
            return static_cast<int>(exitCode);
        }
    }

    std::string PathToUtf8(const std::filesystem::path& path)
    {
        return WideToUtf8(path.wstring());
    }

    std::filesystem::path Utf8ToPath(const std::string& text)
    {
        return std::filesystem::path(Utf8ToWide(text));
    }

    std::filesystem::path ExecutableDirectory()
    {
        std::wstring buffer(MAX_PATH, L'\0');
        while (true)
        {
            DWORD length = GetModuleFileNameW(nullptr, buffer.data(), static_cast<DWORD>(buffer.size()));
            if (length == 0) { return std::filesystem::current_path(); }
            if (length < buffer.size())
            {
                buffer.resize(length);
                return std::filesystem::path(buffer).parent_path();
            }

            buffer.resize(buffer.size() * 2);
        }
    }

    std::filesystem::path SettingsFilePath()
    {
        wchar_t buffer[32768];
        DWORD length = GetEnvironmentVariableW(L"KILLCHORD_CONDUCTOR_SETTINGS", buffer, 32768);
        if (length > 0 && length < 32768) { return std::filesystem::path(std::wstring(buffer, length)); }

        length = GetEnvironmentVariableW(L"LOCALAPPDATA", buffer, 32768);
        if (length == 0 || length >= 32768) { return std::filesystem::path(); }

        return std::filesystem::path(std::wstring(buffer, length)) / L"KillChordConductor" / L"settings.json";
    }

    std::optional<std::string> FindOnPath(const std::string& name)
    {
        std::wstring wideName = Utf8ToWide(name);
        for (const wchar_t* extension : { L".exe", L".cmd", L".bat" })
        {
            wchar_t found[MAX_PATH];
            DWORD length = SearchPathW(nullptr, wideName.c_str(), extension, MAX_PATH, found, nullptr);
            if (length > 0 && length < MAX_PATH) { return WideToUtf8(std::wstring(found, length)); }
        }

        return std::nullopt;
    }

    CaptureResult RunAndCapture(const std::vector<std::string>& argv, const std::filesystem::path& workingDirectory, const CaptureOptions& options)
    {
        CaptureResult result;
        if (argv.empty()) { return result; }

        std::optional<std::string> program = FindOnPath(argv[0]);
        if (!program.has_value())
        {
            result.Error = argv[0] + " が見つかりません（PATH にありません）。";
            return result;
        }

        SECURITY_ATTRIBUTES inheritable{ sizeof(SECURITY_ATTRIBUTES), nullptr, TRUE };
        HANDLE readPipe = nullptr;
        HANDLE writePipe = nullptr;
        if (!CreatePipe(&readPipe, &writePipe, &inheritable, 0))
        {
            result.Error = DescribeError(GetLastError());
            return result;
        }

        SetHandleInformation(readPipe, HANDLE_FLAG_INHERIT, 0);
        HANDLE nullDevice = CreateFileW(L"NUL", GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE, &inheritable, OPEN_EXISTING, 0, nullptr);

        // 子へ渡すハンドルを、この2つだけに絞る（GUI から渡された標準出力などを、git の常駐プロセスに持たせない）。
        HANDLE inherited[] = { writePipe, nullDevice };
        SIZE_T attributeSize = 0;
        InitializeProcThreadAttributeList(nullptr, 1, 0, &attributeSize);
        std::vector<unsigned char> attributeBuffer(attributeSize);
        auto* attributes = reinterpret_cast<LPPROC_THREAD_ATTRIBUTE_LIST>(attributeBuffer.data());
        bool hasAttributes = nullDevice != INVALID_HANDLE_VALUE && InitializeProcThreadAttributeList(attributes, 1, 0, &attributeSize) &&
            UpdateProcThreadAttribute(attributes, 0, PROC_THREAD_ATTRIBUTE_HANDLE_LIST, inherited, sizeof(inherited), nullptr, nullptr);

        STARTUPINFOEXW startup{};
        startup.StartupInfo.cb = sizeof(startup);
        startup.StartupInfo.dwFlags = STARTF_USESTDHANDLES;
        startup.StartupInfo.hStdInput = nullDevice;
        startup.StartupInfo.hStdOutput = writePipe;
        startup.StartupInfo.hStdError = options.MergesError ? writePipe : nullDevice;
        startup.lpAttributeList = hasAttributes ? attributes : nullptr;

        std::vector<std::string> arguments(argv.begin() + 1, argv.end());
        std::wstring application = Utf8ToWide(*program);
        std::wstring commandLine = L"\"" + application + L"\"";
        if (!arguments.empty()) { commandLine += L" " + Utf8ToWide(JoinArguments(arguments)); }

        std::wstring directory = workingDirectory.wstring();
        PROCESS_INFORMATION process{};
        BOOL isCreated = CreateProcessW(application.c_str(), commandLine.data(), nullptr, nullptr, TRUE,
            CREATE_NO_WINDOW | CREATE_SUSPENDED | CREATE_UNICODE_ENVIRONMENT | (hasAttributes ? EXTENDED_STARTUPINFO_PRESENT : 0), nullptr,
            directory.empty() ? nullptr : directory.c_str(), &startup.StartupInfo, &process);
        DWORD createError = GetLastError();
        if (hasAttributes) { DeleteProcThreadAttributeList(attributes); }

        CloseHandle(writePipe);
        if (nullDevice != INVALID_HANDLE_VALUE) { CloseHandle(nullDevice); }

        if (!isCreated)
        {
            CloseHandle(readPipe);
            result.Error = DescribeError(createError);
            return result;
        }

        // 孫ごと止められるようにまとめてから動かす。
        win32::ProcessTree tree;
        tree.Assign(process.hProcess);
        ResumeThread(process.hThread);
        CloseHandle(process.hThread);

        // パイプの終わりは待たず、子が終わるまで読む（孫が書く側を持ったままでも止まらない）。終わらなければ孫ごと止める。
        bool isExited = win32::ReadPipesUntilExit(process.hProcess, { { readPipe, &result.Output } }, static_cast<DWORD>(options.TimeoutSeconds) * 1000);
        CloseHandle(readPipe);
        if (!isExited)
        {
            tree.Terminate(process.hProcess);
            CloseHandle(process.hProcess);
            result.Error = argv[0] + " が " + std::to_string(options.TimeoutSeconds) + " 秒たっても終わらないので止めました。";
            return result;
        }

        result.IsStarted = true;
        result.ExitCode = WaitExitCode(process.hProcess);
        return result;
    }

    CaptureResult RunToStandardError(const std::vector<std::string>& argv, const std::filesystem::path& workingDirectory)
    {
        CaptureResult result;
        std::optional<std::string> program = argv.empty() ? std::nullopt : FindOnPath(argv[0]);
        if (!program.has_value())
        {
            result.Error = (argv.empty() ? std::string("プログラム") : argv[0]) + " が見つかりません（PATH にありません）。";
            return result;
        }

        SECURITY_ATTRIBUTES inheritable{ sizeof(SECURITY_ATTRIBUTES), nullptr, TRUE };
        HANDLE nullInput = CreateFileW(L"NUL", GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, &inheritable, OPEN_EXISTING, 0, nullptr);
        HANDLE error = GetStdHandle(STD_ERROR_HANDLE);
        if (error != nullptr && error != INVALID_HANDLE_VALUE) { SetHandleInformation(error, HANDLE_FLAG_INHERIT, HANDLE_FLAG_INHERIT); }

        STARTUPINFOW startup{};
        startup.cb = sizeof(startup);
        startup.dwFlags = STARTF_USESTDHANDLES;
        startup.hStdInput = nullInput;
        startup.hStdOutput = error;
        startup.hStdError = error;

        std::vector<std::string> arguments(argv.begin() + 1, argv.end());
        std::wstring application = Utf8ToWide(*program);
        std::wstring commandLine = L"\"" + application + L"\"";
        if (!arguments.empty()) { commandLine += L" " + Utf8ToWide(JoinArguments(arguments)); }

        std::wstring directory = workingDirectory.wstring();
        PROCESS_INFORMATION process{};
        BOOL isCreated = CreateProcessW(application.c_str(), commandLine.data(), nullptr, nullptr, TRUE, CREATE_UNICODE_ENVIRONMENT, nullptr,
            directory.empty() ? nullptr : directory.c_str(), &startup, &process);
        DWORD createError = GetLastError();
        if (nullInput != INVALID_HANDLE_VALUE) { CloseHandle(nullInput); }

        if (!isCreated)
        {
            result.Error = DescribeError(createError);
            return result;
        }

        CloseHandle(process.hThread);
        result.IsStarted = true;
        result.ExitCode = WaitExitCode(process.hProcess);
        return result;
    }

    void SetEnvironment(const std::string& name, const std::string& value)
    {
        SetEnvironmentVariableW(Utf8ToWide(name).c_str(), value.empty() ? nullptr : Utf8ToWide(value).c_str());
    }

    bool IsProcessRunning(const std::string& name)
    {
        HANDLE snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if (snapshot == INVALID_HANDLE_VALUE) { return false; }

        std::wstring target = Utf8ToWide(name) + L".exe";
        bool isFound = false;
        PROCESSENTRY32W entry{};
        entry.dwSize = sizeof(entry);
        for (BOOL hasEntry = Process32FirstW(snapshot, &entry); hasEntry && !isFound; hasEntry = Process32NextW(snapshot, &entry))
        {
            isFound = lstrcmpiW(entry.szExeFile, target.c_str()) == 0;
        }

        CloseHandle(snapshot);
        return isFound;
    }

    bool IsLockFileInUse(const std::filesystem::path& path)
    {
        // 共有を許さずに開くと、ほかのプロセスが開いている間は失敗する。
        HANDLE file = CreateFileW(path.c_str(), GENERIC_READ, 0, nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
        if (file != INVALID_HANDLE_VALUE)
        {
            CloseHandle(file);
            return false;
        }

        DWORD error = GetLastError();
        return error != ERROR_FILE_NOT_FOUND && error != ERROR_PATH_NOT_FOUND;
    }

    std::string ScriptPathForThisOs(const ScriptEntry& entry)
    {
        return entry.WindowsPath;
    }

    ScriptRunResult RunScript(const ScriptEntry& entry, std::size_t presetIndex,
        const std::filesystem::path& repositoryRoot, RunMode mode, bool holdWindow)
    {
        ScriptRunResult result;
        LaunchCommand command = BuildLaunchCommand(entry, presetIndex, PathToUtf8(repositoryRoot), SystemToolPaths(), mode, holdWindow);
        std::wstring application = Utf8ToWide(command.Application);
        std::wstring directory = Utf8ToWide(command.WorkingDirectory);

        if (entry.IsElevated)
        {
            // 管理者で動かすものは UAC を通すため、新しいウィンドウで開き、終わるのを待つ。
            std::wstring arguments = Utf8ToWide(command.Arguments);
            SHELLEXECUTEINFOW info{};
            info.cbSize = sizeof(info);
            info.fMask = SEE_MASK_NOCLOSEPROCESS | SEE_MASK_NOASYNC;
            info.lpVerb = L"runas";
            info.lpFile = application.c_str();
            info.lpParameters = arguments.empty() ? nullptr : arguments.c_str();
            info.lpDirectory = directory.empty() ? nullptr : directory.c_str();
            info.nShow = SW_SHOWNORMAL;
            if (!ShellExecuteExW(&info))
            {
                DWORD error = GetLastError();
                result.IsCancelled = error == ERROR_CANCELLED;
                result.Error = result.IsCancelled ? "UAC の確認で取り消しました。" : DescribeError(error);
                return result;
            }

            result.IsStarted = true;
            SetConsoleCtrlHandler(IgnoreControlEvent, TRUE);
            result.ExitCode = info.hProcess != nullptr ? WaitExitCode(info.hProcess) : 0;
            return result;
        }

        // 標準入出力がパイプ（GUI が出力を受けているとき）なら、そのパイプを子へ渡す。
        // コンソールなら何も指定せず、子は同じコンソールを使う。
        STARTUPINFOW startup{};
        startup.cb = sizeof(startup);
        HANDLE input = GetStdHandle(STD_INPUT_HANDLE);
        HANDLE output = GetStdHandle(STD_OUTPUT_HANDLE);
        HANDLE error = GetStdHandle(STD_ERROR_HANDLE);
        if (IsRedirected(input) || IsRedirected(output) || IsRedirected(error))
        {
            for (HANDLE handle : { input, output, error })
            {
                if (handle != nullptr && handle != INVALID_HANDLE_VALUE) { SetHandleInformation(handle, HANDLE_FLAG_INHERIT, HANDLE_FLAG_INHERIT); }
            }

            startup.dwFlags = STARTF_USESTDHANDLES;
            startup.hStdInput = input;
            startup.hStdOutput = output;
            startup.hStdError = error;
        }

        std::wstring commandLine = Utf8ToWide(command.FullCommandLine());
        PROCESS_INFORMATION process{};
        if (!CreateProcessW(application.c_str(), commandLine.data(), nullptr, nullptr, TRUE, CREATE_UNICODE_ENVIRONMENT, nullptr,
                directory.empty() ? nullptr : directory.c_str(), &startup, &process))
        {
            result.Error = DescribeError(GetLastError());
            return result;
        }

        CloseHandle(process.hThread);
        result.IsStarted = true;
        SetConsoleCtrlHandler(IgnoreControlEvent, TRUE);
        result.ExitCode = WaitExitCode(process.hProcess);
        return result;
    }

    bool OpenWithShell(const std::string& target, std::string& error)
    {
        std::wstring wide = Utf8ToWide(target);
        HINSTANCE result = ShellExecuteW(nullptr, L"open", wide.c_str(), nullptr, nullptr, SW_SHOWNORMAL);
        if (reinterpret_cast<INT_PTR>(result) > 32) { return true; }

        error = DescribeError(GetLastError());
        return false;
    }

    bool LaunchDetached(const std::string& program, const std::vector<std::string>& args,
        const std::filesystem::path& workingDirectory, std::string& error)
    {
        std::wstring application = Utf8ToWide(program);
        std::wstring commandLine = L"\"" + application + L"\"";
        if (!args.empty()) { commandLine += L" " + Utf8ToWide(JoinArguments(args)); }

        // .cmd・.bat は CreateProcess で直に動かせないので、cmd.exe /d /s /c に渡す。
        std::wstring extension = std::filesystem::path(application).extension().wstring();
        for (wchar_t& c : extension) { c = static_cast<wchar_t>(towlower(c)); }
        if (extension == L".cmd" || extension == L".bat")
        {
            std::wstring shell = GetEnvironment(L"ComSpec");
            if (shell.empty()) { shell = L"cmd.exe"; }

            commandLine = L"\"" + shell + L"\" /d /s /c \"" + commandLine + L"\"";
            application = shell;
        }

        std::wstring directory = workingDirectory.wstring();
        STARTUPINFOW startup{};
        startup.cb = sizeof(startup);
        PROCESS_INFORMATION process{};
        // コンソールのプログラムでも黒い窓を出さない（GUI のプログラムには効かないので、そのまま窓が出る）。
        if (!CreateProcessW(application.c_str(), commandLine.data(), nullptr, nullptr, FALSE,
                CREATE_NO_WINDOW | CREATE_NEW_PROCESS_GROUP | CREATE_UNICODE_ENVIRONMENT, nullptr,
                directory.empty() ? nullptr : directory.c_str(), &startup, &process))
        {
            error = DescribeError(GetLastError());
            return false;
        }

        CloseHandle(process.hThread);
        CloseHandle(process.hProcess);
        return true;
    }

    std::vector<std::filesystem::path> UnityEditorCandidates(const std::string& version)
    {
        std::vector<std::filesystem::path> candidates;
        std::wstring wideVersion = Utf8ToWide(version);
        for (const wchar_t* variable : { L"ProgramFiles", L"ProgramW6432" })
        {
            std::wstring folder = GetEnvironment(variable);
            if (!folder.empty())
            {
                candidates.push_back(std::filesystem::path(folder) / L"Unity" / L"Hub" / L"Editor" / wideVersion / L"Editor" / L"Unity.exe");
            }
        }

        // Unity Hub で入れ先を変えたときは、%APPDATA%\UnityHub\secondaryInstallPath.json に JSON の文字列で入っている。
        std::wstring appData = GetEnvironment(L"APPDATA");
        if (!appData.empty())
        {
            std::ifstream stream(std::filesystem::path(appData) / L"UnityHub" / L"secondaryInstallPath.json", std::ios::binary);
            std::ostringstream buffer;
            buffer << stream.rdbuf();
            std::string text = buffer.str();
            std::size_t first = text.find('"');
            std::size_t last = text.rfind('"');
            if (first != std::string::npos && last != std::string::npos && last > first + 1)
            {
                std::string folder = text.substr(first + 1, last - first - 1);
                std::string unescaped;
                for (std::size_t i = 0; i < folder.size(); ++i)
                {
                    if (folder[i] == '\\' && i + 1 < folder.size() && folder[i + 1] == '\\') { ++i; }
                    unescaped.push_back(folder[i]);
                }

                candidates.push_back(Utf8ToPath(unescaped) / wideVersion / L"Editor" / L"Unity.exe");
            }
        }

        return candidates;
    }

    std::optional<std::filesystem::path> FindCriAtomCraft()
    {
        // 名前に cri を含むフォルダの下を、浅く探す（Program Files 全体は重いので探さない）。
        std::vector<std::filesystem::path> roots;
        for (const wchar_t* variable : { L"ProgramFiles", L"ProgramFiles(x86)", L"LOCALAPPDATA" })
        {
            std::wstring folder = GetEnvironment(variable);
            if (!folder.empty()) { roots.push_back(folder); }
        }

        std::wstring systemDrive = GetEnvironment(L"SystemDrive");
        roots.push_back(std::filesystem::path((systemDrive.empty() ? std::wstring(L"C:") : systemDrive) + L"\\"));

        auto isCriFolder = [](const std::filesystem::path& path)
        {
            std::wstring name = path.filename().wstring();
            for (wchar_t& c : name) { c = static_cast<wchar_t>(towlower(c)); }
            return name.find(L"cri") != std::wstring::npos;
        };

        auto isAtomCraft = [](const std::filesystem::path& path)
        {
            std::wstring name = path.filename().wstring();
            for (wchar_t& c : name) { c = static_cast<wchar_t>(towlower(c)); }
            return name.find(L"atom") != std::wstring::npos && name.find(L"craft") != std::wstring::npos && path.extension() == L".exe";
        };

        for (const std::filesystem::path& root : roots)
        {
            std::error_code error;
            for (std::filesystem::directory_iterator it(root, std::filesystem::directory_options::skip_permission_denied, error), end;
                 !error && it != end; it.increment(error))
            {
                if (!it->is_directory(error) || !isCriFolder(it->path())) { continue; }

                std::filesystem::recursive_directory_iterator walk(it->path(), std::filesystem::directory_options::skip_permission_denied, error);
                for (std::filesystem::recursive_directory_iterator walkEnd; !error && walk != walkEnd; walk.increment(error))
                {
                    if (walk.depth() > 4) { walk.disable_recursion_pending(); continue; }
                    if (walk->is_regular_file(error) && isAtomCraft(walk->path())) { return walk->path(); }
                }

                error.clear();
            }
        }

        return std::nullopt;
    }

    std::vector<std::filesystem::path> DriveFolderCandidates()
    {
        std::vector<std::filesystem::path> candidates;
        DWORD drives = GetLogicalDrives();
        for (int i = 3; i < 26; ++i)
        {
            if ((drives & (1u << i)) == 0) { continue; }

            std::wstring root = std::wstring(1, static_cast<wchar_t>(L'A' + i)) + L":\\";
            candidates.push_back(std::filesystem::path(root) / L"マイドライブ" / L"SymphonyKillChord");
            candidates.push_back(std::filesystem::path(root) / L"My Drive" / L"SymphonyKillChord");
        }

        return candidates;
    }

    void WriteOut(const std::string& text)
    {
        WriteTo(STD_OUTPUT_HANDLE, text);
    }

    void WriteError(const std::string& text)
    {
        WriteTo(STD_ERROR_HANDLE, text);
    }

    bool ReadLine(std::string& line)
    {
        line.clear();
        HANDLE input = GetStdHandle(STD_INPUT_HANDLE);
        if (input == nullptr || input == INVALID_HANDLE_VALUE) { return false; }

        if (!IsRedirected(input))
        {
            wchar_t buffer[1024];
            DWORD read = 0;
            if (!ReadConsoleW(input, buffer, 1024, &read, nullptr) || read == 0) { return false; }

            std::wstring wide(buffer, read);
            while (!wide.empty() && (wide.back() == L'\r' || wide.back() == L'\n')) { wide.pop_back(); }

            line = WideToUtf8(wide);
            return true;
        }

        char c = 0;
        DWORD read = 0;
        bool isAny = false;
        while (ReadFile(input, &c, 1, &read, nullptr) && read == 1)
        {
            isAny = true;
            if (c == '\n') { break; }
            if (c != '\r') { line.push_back(c); }
        }

        return isAny;
    }
}
