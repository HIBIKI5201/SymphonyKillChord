using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using KillChord.Editor.SourceDataProvider.Core;
using KillChord.Editor.Utility;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KillChord.Editor.AutoBuilder
{
    /// <summary>
    ///     エディタ上で複数のビルドプロファイルを順番にビルドします。
    /// </summary>
    public static class AutoBuildExecuter
    {
        /// <summary> 自動ビルドセッションが実行中の場合はtrueです。 </summary>
        public static bool IsRunning => BuildSession.LoadSession().Running;
        /// <summary>
        ///     実行中のビルド1回分の情報。
        /// </summary>
        [Serializable]
        private struct BuildSession
        {
            /// <summary> ビルド出力先です。 </summary>
            public string OutputPath;

            /// <summary> 実行対象のビルドプロファイルGUID一覧です。 </summary>
            public string[] ProfileGuids;

            /// <summary> 自動ビルド開始前のビルドプロファイルGUIDです。 </summary>
            public string OriginalProfileGuid;

            /// <summary> 現在処理しているプロファイル位置です。 </summary>
            public int CurrentIndex;

            /// <summary>
            ///     現在のプロファイル（CurrentIndex）へのExecuteBuild試行回数です。
            ///     ドメインリロードのたびにInitializeOnLoadMethod経由でResumeBuildが再発火し、
            ///     同一プロファイルのビルドがゼロからやり直されることがあるため、
            ///     無限にやり直し続けることを防ぐ上限判定に使用する。
            /// </summary>
            public int CurrentProfileAttemptCount;

            /// <summary> 自動ビルド中の場合はtrueです。 </summary>
            public bool Running;

            /// <summary> いずれかのビルドが失敗した場合はtrueです。 </summary>
            public bool HasFailure;
            
            /// <summary> バッチモードフラグをセッションに保持します。 </summary>
            public bool ForceBatchMode;

            /// <summary>
            ///     保存済みの自動ビルドセッションを読み込みます。
            /// </summary>
            /// <returns> 保存されているセッションです。 </returns>
            public static BuildSession LoadSession()
            {
                LogDebug("セッションを読み込み開始");
                string json = SessionState.GetString(SESSION_KEY, string.Empty);

                if (string.IsNullOrEmpty(json))
                {
                    return new BuildSession();
                }

                return JsonUtility.FromJson<BuildSession>(json);
            }

            /// <summary>
            ///     自動ビルドセッションを保存します。
            /// </summary>
            /// <param name="session"> 保存するセッションです。 </param>
            public static void SaveSession(BuildSession session)
            {
                LogDebug("セッションを保存開始");
                string json = JsonUtility.ToJson(session);

                SessionState.SetString(SESSION_KEY, json);
            }

            /// <summary>
            ///     保存済みの自動ビルドセッションを削除します。
            /// </summary>
            public static void ClearSession()
            {
                LogDebug("セッションの消去開始");
                SessionState.EraseString(SESSION_KEY);
            }

            private const string SESSION_KEY = "AUTO_BUILD_SESSION";
        }

        /// <summary>
        ///     再出力対象として記録された1件分のログです。
        /// </summary>
        [Serializable]
        private struct CapturedLogEntry
        {
            /// <summary> ログ種別（<see cref="LogType"/>の文字列表現）です。 </summary>
            public string Type;

            /// <summary> ログメッセージです。 </summary>
            public string Message;

            /// <summary> スタックトレースです。 </summary>
            public string StackTrace;
        }

        /// <summary>
        ///     ドメインリロードでコンソールがクリアされた後に再出力するためのログ群です。
        ///     BuildSessionとは別キーで保持し、FinishBuildSessionがセッションを消去した後も
        ///     リロード後の再出力まで生き残るようにする。
        /// </summary>
        [Serializable]
        private struct PendingLogReplay
        {
            /// <summary> ビルドが失敗した場合はtrueです。 </summary>
            public bool HasFailure;

            /// <summary> 記録されたログ一覧です。 </summary>
            public CapturedLogEntry[] Entries;
        }

        /// <summary>
        ///     再出力用ログを保持しすぎないための上限件数です。
        /// </summary>
        private const int MAX_CAPTURED_LOG_COUNT = 50;

        /// <summary>
        ///     プロファイル切替や明示的なアセット更新に伴う再コンパイルの待機上限です。
        /// </summary>
        private const int EXTENDED_EDITOR_READY_TIMEOUT_SECONDS = 900;

        /// <summary>
        ///     ドメインリロードによる再試行が同一プロファイルに対して許容される最大回数です。
        ///     超過した場合はそのプロファイルを失敗としてスキップし、次のプロファイルへ進めます。
        /// </summary>
        private const int MAX_PROFILE_ATTEMPT_COUNT = 10;

        /// <summary> 再出力用ログを保存するSessionStateキーです。 </summary>
        private const string PENDING_LOG_KEY = "AUTO_BUILD_PENDING_LOG";

        /// <summary>
        ///     指定したビルドプロファイルによる自動ビルドを開始します。
        /// </summary>
        /// <param name="path"> ビルド出力先です。 </param>
        /// <param name="profiles"> 実行対象のビルドプロファイル一覧です。 </param>
        /// <param name="isBatchMode"> true の場合、バッチモードでの実行と判定し、ビルド完了後にエディタを終了する。false の場合は手動実行扱い。 </param>
        public static void Run(string path, BuildProfile[] profiles, bool isBatchMode = false)
        {
            LogDebug("自動ビルド処理を開始");
            // プロファイルが無い場合や、現在のプロファイルを取得できない場合は中止する。
            if (profiles == null || profiles.Length == 0)
            {
                Debug.LogError($"[{nameof(AutoBuildExecuter)}] Build Profiles are not set.");
                ExitIfBatchMode(isBatchMode, exitCode: 1);
                return;
            }

            if (!TryGetActiveBuildProfileGuid(out string originalProfileGuid))
            {
                ExitIfBatchMode(isBatchMode, exitCode: 1);
                return;
            }

            // 出力先の相対パス（AutoBuilderSettings の Build/... など）は、リポジトリのルートを基準にする。
            // ドメインリロードを挟んでも続きから再開できるよう、ビルドの進行状況を保存する。
            BuildSession session = new()
            {
                OutputPath = RepositoryPaths.FromRepositoryRoot(path),

                ProfileGuids = profiles
                    .Select(p =>
                    {
                        string assetPath = AssetDatabase.GetAssetPath(p);

                        return AssetDatabase.AssetPathToGUID(assetPath);
                    })
                    .ToArray(),

                OriginalProfileGuid = originalProfileGuid,

                CurrentIndex = 0,

                Running = true,

                HasFailure = false,
                ForceBatchMode = isBatchMode
            };

            BuildSession.SaveSession(session);
            ShowBuildProgress(session, "自動ビルドを準備しています。");

            // 次のエディタ更新でビルドを再開する。
            EditorApplication.delayCall += ResumeBuild;
        }

        /// <summary>
        ///     スクリプトリロード後に自動ビルドセッションを再開できるよう登録します。
        ///     あわせて、ビルド中のエラーログを捕捉する購読と、直前のドメインリロードで
        ///     コンソールから消えたログの再出力を行う。
        /// </summary>
        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            ReplayPendingLogIfAny();
            if (!IsRunning)
            {
                return;
            }

            LogDebug("初期化処理（ドメインリロード後）を開始");
            Application.logMessageReceived += HandleLogMessage;

            EditorApplication.delayCall += Resume;
        }

        /// <summary>
        ///     自動ビルドセッション実行中に発生したエラー/例外/アサートログを捕捉し、
        ///     ドメインリロードを跨いで再出力できるようSessionStateへ記録する。
        /// </summary>
        /// <param name="message"> ログメッセージです。 </param>
        /// <param name="stackTrace"> スタックトレースです。 </param>
        /// <param name="type"> ログ種別です。 </param>
        private static void HandleLogMessage(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }

            LogDebug("ログメッセージ捕捉処理を開始");
            if (!IsRunning)
            {
                return;
            }

            AppendCapturedLog(type, message, stackTrace);
        }

        /// <summary>
        ///     再出力用ログ1件をSessionStateへ追記する。
        /// </summary>
        /// <param name="type"> ログ種別です。 </param>
        /// <param name="message"> ログメッセージです。 </param>
        /// <param name="stackTrace"> スタックトレースです。 </param>
        private static void AppendCapturedLog(LogType type, string message, string stackTrace)
        {
            LogDebug("エラーログを保存セッションへ追記開始");
            PendingLogReplay replay = LoadPendingLogReplay();
            CapturedLogEntry[] entries = replay.Entries ?? Array.Empty<CapturedLogEntry>();

            if (entries.Length >= MAX_CAPTURED_LOG_COUNT)
            {
                return;
            }

            Array.Resize(ref entries, entries.Length + 1);
            entries[^1] = new CapturedLogEntry
            {
                Type = type.ToString(),
                Message = message,
                StackTrace = stackTrace
            };
            replay.Entries = entries;

            SavePendingLogReplay(replay);
        }

        /// <summary>
        ///     自動ビルドの成否を、再出力用ログへ記録する。
        ///     ログが1件も記録されていない場合は何もしない（再出力の必要がないため）。
        /// </summary>
        /// <param name="hasFailure"> いずれかのビルドが失敗した場合はtrueです。 </param>
        private static void SetPendingLogFailure(bool hasFailure)
        {
            LogDebug("再出力用ログへ失敗状態を記録開始");
            PendingLogReplay replay = LoadPendingLogReplay();
            if (replay.Entries == null || replay.Entries.Length == 0)
            {
                return;
            }

            replay.HasFailure = hasFailure;
            SavePendingLogReplay(replay);
        }

        /// <summary>
        ///     直前のドメインリロードで消えた自動ビルドのログが記録されていれば、コンソールへ再出力する。
        /// </summary>
        private static void ReplayPendingLogIfAny()
        {
            LogDebug("ドメインリロードで消失したログの再出力処理を開始");
            // ドメインリロード前に記録したログが無ければ何もしない。
            string json = SessionState.GetString(PENDING_LOG_KEY, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return;
            }

            SessionState.EraseString(PENDING_LOG_KEY);

            PendingLogReplay replay = JsonUtility.FromJson<PendingLogReplay>(json);
            if (replay.Entries == null || replay.Entries.Length == 0)
            {
                return;
            }

            Debug.LogWarning(
                $"[{nameof(AutoBuildExecuter)}] ビルドプロファイル復元時のドメインリロードでコンソールがクリアされたため、直前の自動ビルドで記録されたログを再出力します。({replay.Entries.Length}件)");

            // 記録していたログをコンソールへ出し直す。
            foreach (CapturedLogEntry entry in replay.Entries)
            {
                string formatted = string.IsNullOrEmpty(entry.StackTrace)
                    ? entry.Message
                    : $"{entry.Message}\n{entry.StackTrace}";

                Debug.LogError($"[{nameof(AutoBuildExecuter)}] {formatted}");
            }

            string resultMessage = replay.HasFailure
                ? "自動ビルドは失敗しました。上記の再出力ログを確認してください。"
                : "自動ビルド中に上記のエラー/警告ログが記録されていました。";
            Debug.LogError($"[{nameof(AutoBuildExecuter)}] {resultMessage}");
        }

        /// <summary>
        ///     再出力用ログをSessionStateから読み込む。
        /// </summary>
        /// <returns> 保存されている再出力用ログです。未保存の場合は空です。 </returns>
        private static PendingLogReplay LoadPendingLogReplay()
        {
            LogDebug("再出力用ログの読み込み開始");
            string json = SessionState.GetString(PENDING_LOG_KEY, string.Empty);
            return string.IsNullOrEmpty(json)
                ? new PendingLogReplay { Entries = Array.Empty<CapturedLogEntry>() }
                : JsonUtility.FromJson<PendingLogReplay>(json);
        }

        /// <summary>
        ///     再出力用ログをSessionStateへ保存する。
        /// </summary>
        /// <param name="replay"> 保存する再出力用ログです。 </param>
        private static void SavePendingLogReplay(PendingLogReplay replay)
        {
            LogDebug("再出力用ログの保存開始");
            SessionState.SetString(PENDING_LOG_KEY, JsonUtility.ToJson(replay));
        }

        /// <summary>
        ///     保存済みセッションがあれば自動ビルドを再開します。
        /// </summary>
        private static async void Resume()
        {
            try
            {
                LogDebug("自動ビルドの再開準備（遅延実行）を開始");
                EditorApplication.delayCall -= Resume;

                await Awaitable.NextFrameAsync();

                BuildSession session = BuildSession.LoadSession();

                if (!session.Running)
                {
                    EditorUtility.ClearProgressBar();
                    return;
                }

                ShowBuildProgress(session, "ビルド環境の更新を待機しています。");
                EditorApplication.delayCall += ResumeBuild;
            }
            catch (OperationCanceledException)
            {
                // 中断は正常系として扱う。
            }
            catch (Exception unexpectedException)
            {
                Debug.LogException(unexpectedException);
            }
        }

        /// <summary>
        ///     現在のセッション位置に応じて次のビルドを予約します。
        /// </summary>
        private static void ResumeBuild()
        {
            LogDebug("次のビルドの予約処理を開始");
            EditorApplication.delayCall -= ResumeBuild;

            BuildSession session = BuildSession.LoadSession();

            if (!session.Running)
            {
                return;
            }

            // 完了していたら終了。
            if (session.CurrentIndex >= session.ProfileGuids.Length)
            {
                FinishBuildSession(session);
                return;
            }

            ShowBuildProgress(session, "次のビルドプロファイルを準備しています。");
            EditorApplication.delayCall += ExecuteBuild;
        }

        /// <summary>
        ///     エディタの準備完了後に現在のビルドプロファイルを実行します。
        /// </summary>
        private static async void ExecuteBuild()
        {
            try
            {
                LogDebug("現在のビルドプロファイル実行準備を開始");
                EditorApplication.delayCall -= ExecuteBuild;

                await WaitForEditorReady();
                LogDebug("エディタの準備完了。ビルド処理を開始します");

                BuildSession session = BuildSession.LoadSession();

                // 同じプロファイルのやり直し回数を数える。
                if (!session.Running)
                {
                    return;
                }

                session.CurrentProfileAttemptCount++;
                BuildSession.SaveSession(session);

                // 上限を超えたプロファイルは失敗として飛ばし、次のプロファイルへ進む。
                if (session.CurrentProfileAttemptCount > MAX_PROFILE_ATTEMPT_COUNT)
                {
                    string guid = session.CurrentIndex < session.ProfileGuids.Length
                        ? session.ProfileGuids[session.CurrentIndex]
                        : string.Empty;

                    Debug.LogError(
                        $"[{nameof(AutoBuildExecuter)}] やり直し回数の上限（{MAX_PROFILE_ATTEMPT_COUNT}回）に達したため、このプロファイルをスキップします。GUID: {guid}");

                    session.CurrentIndex++;
                    session.CurrentProfileAttemptCount = 0;
                    session.HasFailure = true;
                    BuildSession.SaveSession(session);

                    EditorApplication.delayCall += ResumeBuild;
                    return;
                }

                // ビルドを実行する。例外が出た場合はセッションを失敗として終える。
                try
                {
                    await ExecuteBuildAsync(session);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    session.HasFailure = true;
                    FinishBuildSession(session);
                }
            }
            catch (OperationCanceledException)
            {
                // 中断は正常系として扱う。
            }
            catch (Exception unexpectedException)
            {
                Debug.LogException(unexpectedException);
            }
        }

        /// <summary>
        ///     現在のセッション位置にあるビルドプロファイルを実行します。
        /// </summary>
        /// <param name="session"> 実行中の自動ビルドセッションです。 </param>
        private static async ValueTask ExecuteBuildAsync(BuildSession session)
        {
            LogDebug("ビルドプロファイルの非同期ビルド処理を開始");
            try
            {
                string guid = session.ProfileGuids[session.CurrentIndex];

                string assetPath = AssetDatabase.GUIDToAssetPath(guid);

                BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(assetPath);

                if (profile == null)
                {
                    Debug.LogError($"[{nameof(AutoBuildExecuter)}] Profile Missing : {guid}");

                    NextSession(true);

                    return;
                }

                Debug.Log($"[{nameof(AutoBuildExecuter)}] Start Build : {profile.name}");
                ShowBuildProgress(session, $"{profile.name} をビルドしています。");

                // 体験版Profileは、グローバルのシーン一覧に終了シーンを加えた一覧へ揃えてからビルドする。
                GameDataVariantProfiles.SynchronizeDemoScenes(profile);

                // Profile切替。
                BuildProfile.SetActiveBuildProfile(profile);

                // プラットフォーム切替（特にAndroid/iOS）はスクリプトの全再コンパイルを
                // 引き起こすことがあり、Libraryがまっさらな状態では120秒を超えることがある。
                // 明示的なアセット更新時と同じく長めに待つ（超過時は例外を投げてこの
                // プロファイルをスキップする挙動は変えない）。
                await WaitForEditorReady(timeoutSeconds: EXTENDED_EDITOR_READY_TIMEOUT_SECONDS);
                LogDebug($"プロファイル切替後のエディタ準備完了: {profile.name}");

                string[] scenes = profile.GetScenesForBuild()
                    .Where(s => s.enabled)
                    .Select(s => s.path)
                    .ToArray();

                // プロファイルに指定がなければグローバルを使用。
                if (scenes.Length == 0)
                {
                    scenes = EditorBuildSettings.scenes
                        .Where(s => s.enabled)
                        .Select(s => s.path)
                        .ToArray();
                }

                if (scenes.Length == 0)
                {
                    Debug.LogWarning($"[{nameof(AutoBuildExecuter)}] No scenes : {profile.name}");

                    NextSession(true);

                    return;
                }

                BuildTarget target = EditorUserBuildSettings.activeBuildTarget;

                string buildDir = Path.Combine(session.OutputPath, profile.name);
                string fileName = Application.productName + GetExtension(target);
                string locationPath = Path.Combine(buildDir, fileName);

                BuildPlayerWithProfileOptions options = CreateBuildPlayerOptions(profile, locationPath);

                // フォルダ生成。
                if (Directory.Exists(buildDir))
                {
                    Directory.Delete(buildDir, true);
                }

                Directory.CreateDirectory(buildDir);

                AssetDatabase.Refresh(ImportAssetOptions.DontDownloadFromCacheServer);

                // クリーンなCI環境では、上記Refreshによる初回インポートと再コンパイルが
                // デフォルトの120秒を超えるため、プロファイル切替時と同じ上限で待機する。
                await WaitForEditorReady(timeoutSeconds: EXTENDED_EDITOR_READY_TIMEOUT_SECONDS);
                LogDebug($"プレイヤービルド直前のエディタ準備完了: {profile.name}");

                // 準備完了の直後にも、Refreshが要求した再コンパイルとそれに伴う再インポートが
                // 始まることがある。回数で打ち切ると数十秒で失敗するため、時間で待機する。
                var executePlayerBuildWaitStopwatch = System.Diagnostics.Stopwatch.StartNew();

                // BuildはdelayCallから実行する。
                EditorApplication.delayCall += ExecutePlayerBuild;

                void ExecutePlayerBuild()
                {
                    EditorApplication.delayCall -= ExecutePlayerBuild;

                    if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                    {
                        if (executePlayerBuildWaitStopwatch.Elapsed.TotalSeconds > EXTENDED_EDITOR_READY_TIMEOUT_SECONDS)
                        {
                            Debug.LogError(
                                $"[{nameof(AutoBuildExecuter)}] BuildPlayer wait timeout exceeded {EXTENDED_EDITOR_READY_TIMEOUT_SECONDS}s : {profile.name}. isCompiling={EditorApplication.isCompiling}, isUpdating={EditorApplication.isUpdating}");

                            NextSession(true);
                            return;
                        }

                        EditorApplication.delayCall += ExecutePlayerBuild;
                        return;
                    }

                    executePlayerBuildWaitStopwatch.Stop();
                    LogDebug(
                        "実際のプレイヤービルド処理(BuildPipeline.BuildPlayer)を開始。" +
                        $"準備待機: {executePlayerBuildWaitStopwatch.Elapsed.TotalSeconds:F2}秒");

                    bool hasFailure;
                    try
                    {
                        Debug.Log(
                            $"[{nameof(AutoBuildExecuter)}] About to call BuildPipeline.BuildPlayer for profile: {profile.name}");

                        SyncSelectedBuildTargetGroupWithActiveTarget();

                        // Android はアップロード鍵の設定があれば署名する。Master で鍵が無ければここで止める。
                        if (!AndroidReleaseSigning.TryApply(target, profile.name))
                        {
                            TryDeleteFailedBuildOutput(buildDir, profile.name);
                            NextSession(true);
                            return;
                        }

                        // CI から版が渡されていれば、プレイヤーの版番号に入れる。形式が正しくなければここで止める。
                        if (!BuildVersionSettings.TryApply(profile.name))
                        {
                            AndroidReleaseSigning.Restore();
                            TryDeleteFailedBuildOutput(buildDir, profile.name);
                            NextSession(true);
                            return;
                        }

                        BuildReport report;
                        bool previousGenerateBuildLayout = ProjectConfigData.GenerateBuildLayout;
                        ProjectConfigData.GenerateBuildLayout = true;
                        try
                        {
                            report = BuildPipeline.BuildPlayer(options);
                        }
                        finally
                        {
                            ProjectConfigData.GenerateBuildLayout = previousGenerateBuildLayout;
                            AndroidReleaseSigning.Restore();
                            BuildVersionSettings.Restore();
                        }

                        hasFailure = report.summary.result != BuildResult.Succeeded;

                        if (hasFailure)
                        {
                            Debug.LogError(
                                $"[{nameof(AutoBuildExecuter)}] Build Failed : {profile.name}");
                        }
                        else
                        {
                            Debug.Log(
                                $"[{nameof(AutoBuildExecuter)}] Build Succeeded : {profile.name}");
                            CopyBuildLayoutArtifact(session.OutputPath, profile.name);
                        }
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                        hasFailure = true;
                    }

                    // プロファイルごとにZIP化・元データ削除を行い、ディスク使用量を1プロファイル分に抑える。
                    // 失敗したプロファイルはZIP化せず削除し、リリース対象へ含めない。
                    if (hasFailure)
                    {
                        TryDeleteFailedBuildOutput(buildDir, profile.name);
                    }
                    else if (!TryArchiveBuildOutput(buildDir, profile.name, session.OutputPath))
                    {
                        hasFailure = true;
                    }

                    NextSession(hasFailure);
                }

                void NextSession(bool hasFailure = false)
                {
                    LogDebug("次のセッションへの移行処理を開始");
                    session.CurrentIndex++;
                    session.CurrentProfileAttemptCount = 0;
                    session.HasFailure |= hasFailure;

                    BuildSession.SaveSession(session);
                    ShowBuildProgress(session, "次のビルドを準備しています。");

                    EditorApplication.delayCall += ResumeBuild;
                }
            }
            catch (TimeoutException timeoutException)
            {
                LogDebug($"タイムアウトが発生しました: {timeoutException.Message}");
                Debug.LogError(
                    $"[{nameof(AutoBuildExecuter)}] EditorReady timeout - Skipping profile: {session.ProfileGuids[session.CurrentIndex]}. {timeoutException.Message}");
                
                // タイムアウト時はプロファイルをスキップして次へ
                session.CurrentIndex++;
                session.CurrentProfileAttemptCount = 0;
                session.HasFailure = true;
                
                BuildSession.SaveSession(session);
                ShowBuildProgress(session, "タイムアウトのため次のビルドを準備しています。");
                
                EditorApplication.delayCall += ResumeBuild;
            }
            catch (Exception exception)
            {
                LogDebug($"例外が発生しました: {exception.Message}");
                Debug.LogException(exception);
                
                // 予期しない例外はプロファイルをスキップして次へ
                session.CurrentIndex++;
                session.CurrentProfileAttemptCount = 0;
                session.HasFailure = true;
                
                BuildSession.SaveSession(session);
                ShowBuildProgress(session, "エラーのため次のビルドを準備しています。");
                
                EditorApplication.delayCall += ResumeBuild;
            }
        }

        /// <summary>
        ///     ビルド設定画面で選択中のプラットフォームを、Profile切替後のアクティブなターゲットに合わせます。
        ///     SetActiveBuildProfileは選択中のプラットフォームを更新しない。Entitiesのコンテンツビルドは
        ///     選択中のプラットフォームのスクリプティングバックエンドでビルド可否を判定するため、
        ///     Android(IL2CPP)の後にWindows(Mono)をビルドすると「IL2CPPが未インストール」として失敗する。
        /// </summary>
        private static void SyncSelectedBuildTargetGroupWithActiveTarget()
        {
            BuildTargetGroup activeGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            if (EditorUserBuildSettings.selectedBuildTargetGroup == activeGroup)
            {
                return;
            }

            LogDebug($"選択中のプラットフォームを {EditorUserBuildSettings.selectedBuildTargetGroup} から {activeGroup} に合わせます");
            EditorUserBuildSettings.selectedBuildTargetGroup = activeGroup;
        }

        /// <summary>
        ///     コンパイル・アセット更新・プレイヤービルドが終了するまで待機します。
        /// </summary>
        /// <param name="timeoutSeconds">タイムアウト時間（秒）。デフォルトは120秒</param>
        /// <exception cref="TimeoutException">指定時間内に準備ができなかった場合</exception>
        private static async ValueTask WaitForEditorReady(int timeoutSeconds = 120)
        {
            LogDebug("エディタの準備完了（コンパイル・アセット更新終了）待機を開始");
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            await SymphonyFramework.Utility.Awaitable.WaitUntil(() =>
            {
                if (stopwatch.Elapsed.TotalSeconds > timeoutSeconds)
                {
                    stopwatch.Stop();
                    throw new TimeoutException(
                        $"[{nameof(AutoBuildExecuter)}] EditorReady timeout exceeded {timeoutSeconds}s. " +
                        $"isCompiling={EditorApplication.isCompiling}, " +
                        $"isUpdating={EditorApplication.isUpdating}, " +
                        $"isBuildingPlayer={BuildPipeline.isBuildingPlayer}");
                }

                if (EditorApplication.isCompiling)
                {
                    return false;
                }

                if (EditorApplication.isUpdating)
                {
                    return false;
                }

                if (BuildPipeline.isBuildingPlayer)
                {
                    return false;
                }

                return true;
            });

            stopwatch.Stop();
            LogDebug($"エディタの準備完了待機が終了。経過時間: {stopwatch.Elapsed.TotalSeconds:F2}秒");

            // 念のためさらに1フレーム待つ。
            await Awaitable.NextFrameAsync();
        }

        /// <summary>
        ///     Addressablesが出力したbuildlayout.jsonをビルド成果物ルートへプロファイル名付きで保存します。
        /// </summary>
        /// <param name="outputRoot"> ZIPと同じ出力先ルートディレクトリです。 </param>
        /// <param name="profileName"> ビルドプロファイル名です。 </param>
        private static void CopyBuildLayoutArtifact(string outputRoot, string profileName)
        {
            string sourcePath = Path.Combine("Library", "com.unity.addressables", "buildlayout.json");
            if (!File.Exists(sourcePath) || string.IsNullOrEmpty(outputRoot))
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(outputRoot);
                string destinationPath = Path.Combine(outputRoot, $"buildlayout_{profileName}.json");
                File.Copy(sourcePath, destinationPath, true);
                Debug.Log($"[{nameof(AutoBuildExecuter)}] Addressables Build Layoutを保存しました: {destinationPath}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[{nameof(AutoBuildExecuter)}] Addressables Build Layoutのコピーに失敗しました: {exception.Message}");
            }
        }

        /// <summary>
        ///     失敗したプロファイルのビルド出力ディレクトリを削除します。
        /// </summary>
        /// <param name="buildDir"> 削除対象のビルド出力ディレクトリです。 </param>
        /// <param name="profileName"> ビルドプロファイル名です（ログ表示用）。 </param>
        private static void TryDeleteFailedBuildOutput(string buildDir, string profileName)
        {
            LogDebug($"失敗したビルド出力の削除処理を開始: {profileName}");

            if (!Directory.Exists(buildDir))
            {
                return;
            }

            try
            {
                Directory.Delete(buildDir, true);
                Debug.Log($"[{nameof(AutoBuildExecuter)}] 失敗したビルドの出力ディレクトリを削除しました（リリース対象外）。Profile: {profileName}, Path: {buildDir}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[{nameof(AutoBuildExecuter)}] 失敗したビルドの出力ディレクトリの削除に失敗しました。Profile: {profileName}, Path: {buildDir}\n{exception}");
            }
        }

        /// <summary>
        ///     1プロファイル分のビルド出力ディレクトリをZIP圧縮し、圧縮元のディレクトリを削除します。
        /// </summary>
        /// <param name="buildDir"> 圧縮対象のビルド出力ディレクトリです。 </param>
        /// <param name="profileName"> ビルドプロファイル名です。ZIPファイル名（拡張子を除く部分）に使用します。 </param>
        /// <param name="outputRoot"> ZIPファイルの出力先ルートディレクトリです（全プロファイル共通の出力先）。 </param>
        /// <returns> 圧縮に成功した場合はtrueです。ディレクトリ削除の失敗はビルド失敗として扱いません。 </returns>
        private static bool TryArchiveBuildOutput(string buildDir, string profileName, string outputRoot)
        {
            LogDebug($"ビルド出力のZIP圧縮処理を開始: {profileName}");

            if (!Directory.Exists(buildDir))
            {
                Debug.LogWarning($"[{nameof(AutoBuildExecuter)}] 圧縮対象のビルド出力ディレクトリが見つかりません。ZIP化をスキップします。Path: {buildDir}");
                return false;
            }

            string zipPath = Path.Combine(outputRoot, profileName + ".zip");
            string temporaryZipPath = zipPath + ".partial";

            try
            {
                // ドメインリロード後の再試行等で同名ZIPが残っている場合は上書きする。
                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }

                if (File.Exists(temporaryZipPath))
                {
                    File.Delete(temporaryZipPath);
                }

                Debug.Log($"[{nameof(AutoBuildExecuter)}] ビルド出力をZIP圧縮しています: {buildDir} -> {zipPath}");

                // 未完成ファイルがリリース対象の*.zip検索に入らないよう、完成後に正式名へ移す。
                CreateArchiveFromDirectory(buildDir, temporaryZipPath);
                long zipSizeBytes = new FileInfo(temporaryZipPath).Length;
                File.Move(temporaryZipPath, zipPath);

                Debug.Log($"[{nameof(AutoBuildExecuter)}] ZIP圧縮が完了しました: {zipPath} ({zipSizeBytes / 1024.0 / 1024.0:F2} MB)");
            }
            catch (Exception exception)
            {
                // ZIP化に失敗した場合、この時点の生データも中途半端なZIPも成果物として不完全なため、
                // 呼び出し元でビルド失敗として扱わせる。生データは復旧の余地を残すため削除しない。
                Debug.LogError($"[{nameof(AutoBuildExecuter)}] ビルド出力のZIP圧縮に失敗しました。Profile: {profileName}, Path: {buildDir}\n{exception}");

                try
                {
                    if (File.Exists(temporaryZipPath))
                    {
                        File.Delete(temporaryZipPath);
                    }
                }
                catch (Exception cleanupException)
                {
                    Debug.LogWarning($"[{nameof(AutoBuildExecuter)}] 不完全なZIPファイルの削除に失敗しました。Path: {temporaryZipPath}\n{cleanupException}");
                }

                return false;
            }

            try
            {
                Directory.Delete(buildDir, true);
                LogDebug($"圧縮済みのビルド出力ディレクトリを削除しました: {buildDir}");
            }
            catch (Exception exception)
            {
                // ZIP自体は作成済みで成果物としては確保できているため、削除失敗はビルド失敗として扱わない。
                Debug.LogWarning($"[{nameof(AutoBuildExecuter)}] 圧縮済みのビルド出力ディレクトリの削除に失敗しました。Path: {buildDir}\n{exception}");
            }

            return true;
        }

        /// <summary>
        ///     ビルド出力ディレクトリをZIPファイルへ圧縮します。
        /// </summary>
        /// <param name="sourceDirectoryPath"> 圧縮対象のディレクトリです。 </param>
        /// <param name="destinationArchivePath"> 作成するZIPファイルのパスです。 </param>
        private static void CreateArchiveFromDirectory(string sourceDirectoryPath, string destinationArchivePath)
        {
            string sourceRoot = Path.GetFullPath(sourceDirectoryPath).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            using (ZipArchive archive = ZipFile.Open(destinationArchivePath, ZipArchiveMode.Create))
            {
                foreach (string filePath in Directory.EnumerateFiles(
                             sourceRoot,
                             "*",
                             SearchOption.AllDirectories))
                {
                    string entryName = filePath.Substring(sourceRoot.Length)
                        .Replace(Path.DirectorySeparatorChar, '/');
                    ZipArchiveEntry entry = archive.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);

                    // WindowsのMAX_PATH境界を超えるビルド成果物は、拡張長パスで直接読み込む。
                    using (FileStream sourceStream = new FileStream(
                               GetExtendedLengthPath(filePath),
                               FileMode.Open,
                               FileAccess.Read,
                               FileShare.Read))
                    using (Stream entryStream = entry.Open())
                    {
                        sourceStream.CopyTo(entryStream);
                    }
                }
            }
        }

        /// <summary>
        ///     Windowsではファイルシステムパスを拡張長形式へ変換します。
        /// </summary>
        /// <param name="path"> 変換するファイルシステムパスです。 </param>
        /// <returns> Windowsでは拡張長パス、それ以外のOSでは入力パスです。 </returns>
        private static string GetExtendedLengthPath(string path)
        {
            if (Path.DirectorySeparatorChar != '\\')
            {
                return path;
            }

            string fullPath = Path.GetFullPath(path);
            if (fullPath.StartsWith(@"\\?\", StringComparison.Ordinal))
            {
                return fullPath;
            }

            if (fullPath.StartsWith(@"\\", StringComparison.Ordinal))
            {
                return @"\\?\UNC\" + fullPath.Substring(2);
            }

            return @"\\?\" + fullPath;
        }

        /// <summary>
        ///     ビルドターゲットと現在のビルド設定に対応する拡張子を取得します。
        /// </summary>
        /// <param name="target"> ビルドターゲットです。 </param>
        /// <returns> 出力ファイルの拡張子です。 </returns>
        public static string GetExtension(BuildTarget target)
        {
            LogDebug("ビルドターゲットに対応する拡張子の取得処理を開始");
            return target switch
            {
                BuildTarget.StandaloneWindows => ".exe",
                BuildTarget.StandaloneWindows64 => ".exe",
                BuildTarget.Android when EditorUserBuildSettings.buildAppBundle => ".aab",
                BuildTarget.Android => ".apk",
                BuildTarget.StandaloneOSX => ".app",
                _ => string.Empty
            };
        }

        /// <summary>
        ///     指定したビルドプロファイルに対応するBuildPlayerWithProfileOptionsを作成します。
        /// </summary>
        public static BuildPlayerWithProfileOptions CreateBuildPlayerOptions(BuildProfile profile, string path = null)
        {
            LogDebug("BuildPlayerWithProfileOptionsの生成処理を開始");

            return new BuildPlayerWithProfileOptions
            {
                buildProfile = profile,
                locationPathName = path,
            };
        }

        /// <summary>
        ///     現在のビルドプロファイルGUIDを取得します。
        /// </summary>
        /// <param name="profileGuid"> 現在のプロファイルGUIDです。プラットフォームプロファイルの場合は空です。 </param>
        /// <returns> 復元に必要な情報を取得できた場合はtrueです。 </returns>
        private static bool TryGetActiveBuildProfileGuid(out string profileGuid)
        {
            LogDebug("現在のアクティブなビルドプロファイルGUIDの取得処理を開始");
            profileGuid = string.Empty;
            BuildProfile activeProfile = BuildProfile.GetActiveBuildProfile();
            if (activeProfile == null)
            {
                return true;
            }

            string assetPath = AssetDatabase.GetAssetPath(activeProfile);
            profileGuid = AssetDatabase.AssetPathToGUID(assetPath);
            if (!string.IsNullOrEmpty(profileGuid))
            {
                return true;
            }

            Debug.LogError($"[{nameof(AutoBuildExecuter)}] 開始時のビルドプロファイルGUIDを取得できませんでした。Profile: {activeProfile.name}");
            return false;
        }

        /// <summary>
        ///     自動ビルドセッションを終了し、開始前のビルドプロファイルへ戻します。
        ///     バッチモード時はビルド成否に対応した終了コードでエディタを終了します。
        /// </summary>
        /// <param name="session"> 終了する自動ビルドセッションです。 </param>
        private static void FinishBuildSession(BuildSession session)
        {
            LogDebug("自動ビルドセッションの終了処理を開始");
            BuildSession.ClearSession();
            EditorUtility.ClearProgressBar();

            bool isBatchMode = Application.isBatchMode || session.ForceBatchMode;
            LogDebug($"バッチモードでの実行判定: isBatchMode={isBatchMode}, Application.isBatchMode={Application.isBatchMode}, session.ForceBatchMode={session.ForceBatchMode}");

            // バッチ実行時はログ出力後すぐに終了する。
            if (isBatchMode)
            {
                bool batchSucceeded = !session.HasFailure;
                string batchMessage = batchSucceeded
                    ? "自動ビルドが完了しました。"
                    : "自動ビルドが終了しました。Consoleでエラーを確認してください。";

                if (batchSucceeded)
                {
                    Debug.Log($"[{nameof(AutoBuildExecuter)}] {batchMessage}");
                }
                else
                {
                    Debug.LogError($"[{nameof(AutoBuildExecuter)}] {batchMessage}");
                }

                ExitIfBatchMode(true, batchSucceeded ? 0 : 1);
                return;
            }

            // ビルドプロファイル復元によるドメインリロードでコンソールが消える前に、
            // 成否だけは再出力用ログへ記録しておく。
            SetPendingLogFailure(session.HasFailure);

            bool restored = TryRestoreBuildProfile(session.OriginalProfileGuid);
            bool succeeded = !session.HasFailure && restored;
            string message = succeeded
                ? "自動ビルドが完了し、開始前のビルドプロファイルへ戻しました。"
                : "自動ビルドが終了しました。Consoleでエラーを確認してください。";

            if (succeeded)
            {
                Debug.Log($"[{nameof(AutoBuildExecuter)}] {message}");
            }
            else
            {
                Debug.LogError($"[{nameof(AutoBuildExecuter)}] {message}");
            }

            EditorUtility.DisplayDialog("AutoBuilder", message, "OK");
        }

        /// <summary>
        ///     バッチモード、または forceBatchMode が true の場合のみ、エディタプロセスを指定されたコードで終了する。
        ///     これにより、手動実行時のエディタ強制終了を回避できる。
        /// </summary>
        /// <param name="forceBatchMode"> true の場合、Application.isBatchMode に関わらずバッチモード判定を行う。 </param>
        /// <param name="exitCode"> 終了コード（0: 成功、1: 失敗）。 </param>
        public static void ExitIfBatchMode(bool forceBatchMode, int exitCode)
        {
            LogDebug("バッチモード時のエディタ終了処理判定を開始");
            bool shouldExit = Application.isBatchMode || forceBatchMode;
            if (shouldExit)
            {
                Debug.Log($"[{nameof(AutoBuildExecuter)}] Exiting Unity editor with code {exitCode} (Batch Mode)");
                EditorApplication.Exit(exitCode);
            }
        }

        /// <summary>
        ///     指定GUIDのビルドプロファイルへ戻します。
        /// </summary>
        /// <param name="profileGuid"> 復元対象GUIDです。空の場合はプラットフォームプロファイルへ戻します。 </param>
        /// <returns> 復元できた場合はtrueです。 </returns>
        private static bool TryRestoreBuildProfile(string profileGuid)
        {
            LogDebug("開始時のビルドプロファイルへの復元処理を開始");
            BuildProfile originalProfile = null;
            if (!string.IsNullOrEmpty(profileGuid))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(profileGuid);
                originalProfile = AssetDatabase.LoadAssetAtPath<BuildProfile>(assetPath);
                if (originalProfile == null)
                {
                    Debug.LogError($"[{nameof(AutoBuildExecuter)}] 開始時のビルドプロファイルが見つかりません。GUID: {profileGuid}");
                    return false;
                }
            }

            try
            {
                if (BuildProfile.GetActiveBuildProfile() != originalProfile)
                {
                    BuildProfile.SetActiveBuildProfile(originalProfile);
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[{nameof(AutoBuildExecuter)}] 開始時のビルドプロファイルへ戻せませんでした。{exception}");
                return false;
            }
        }

        /// <summary>
        ///     自動ビルド中であることと現在の進捗をエディタへ表示します。
        /// </summary>
        /// <param name="session"> 表示対象の自動ビルドセッションです。 </param>
        /// <param name="status"> 現在の処理内容です。 </param>
        private static void ShowBuildProgress(BuildSession session, string status)
        {
            LogDebug("ビルド進捗のUI表示処理を開始");
            if (Application.isBatchMode)
            {
                return;
            }

            int profileCount = session.ProfileGuids?.Length ?? 0;
            int displayIndex = profileCount > 0
                ? Mathf.Clamp(session.CurrentIndex + 1, 1, profileCount)
                : 0;
            float progress = profileCount > 0
                ? Mathf.Clamp01((float)session.CurrentIndex / profileCount)
                : 0f;

            EditorUtility.DisplayProgressBar(
                "AutoBuilder",
                $"自動ビルドを実行中です。 ({displayIndex}/{profileCount})\n{status}",
                progress);
        }

        /// <summary>
        /// メンテナンス用デバッグログを出力します。
        /// </summary>
        /// <param name="message">追加のメッセージ（オプション）</param>
        /// <param name="methodName">呼び出し元のメソッド名（自動取得）</param>
        private static void LogDebug(string message = "", [System.Runtime.CompilerServices.CallerMemberName] string methodName = "")
        {
            // バッチモードでの実行時のみログを出力する
            if (!Application.isBatchMode)
            {
                return;
            }

            string time = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            string additionalMessage = string.IsNullOrEmpty(message) ? "" : $" - {message}";
            Debug.Log($"[{nameof(AutoBuildExecuter)}] [DEBUG] {time} | {methodName}{additionalMessage}");
        }
    }
}
