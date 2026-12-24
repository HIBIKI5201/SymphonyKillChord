using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Editor.AssetManagement
{
    /// <summary>
    ///     Drive 同期の進捗とログを表示するウィンドウ。
    /// </summary>
    [NoAutoStaticsCleanup]
    internal sealed partial class DriveImportSyncWindow : EditorWindow
    {
        /// <summary> 進捗表示ウィンドウ。 </summary>
        private static DriveImportSyncWindow _window;

        /// <summary> ログ入力数の上限。超過時は古い入力から削除される。 </summary>
        private const int MAX_LOG_ENTRIES = 300;
        /// <summary> ログエントリのリスト。 </summary>
        private readonly List<LogEntry> _logs = new();

        /// <summary> スクロール位置。 </summary>
        private Vector2 _scroll;

        /// <summary> 同期ステータス文字列 (待機中/同期中/完了)。 </summary>
        private string _status = "待機中";
        /// <summary> 現在処理中のファイル名。 </summary>
        private string _current = "";

        /// <summary> 現在処理済みファイル数。 </summary>
        private int _currentCount;
        /// <summary> 総処理対象ファイル数。 </summary>
        private int _totalCount;
        
        /// <summary> 同期実行中であるかを示すフラグ。 </summary>
        private bool _isRunning;
        /// <summary> 次の OnGUI で自動スクロール下へ移動させるか。 </summary>
        private bool _scrollToBottom;

        /// <summary>
        ///     ログ表示用のウィンドウを開く。
        /// </summary>
        private static void Open()
        {
            _window = GetWindow<DriveImportSyncWindow>("Drive Import");
            _window.minSize = new Vector2(600, 400);
        }

        /// <summary>
        ///     同期を開始し、ウィンドウを初期化する。
        /// </summary>
        public static void StartSync()
        {
            Open();

            _window._status = "同期中";
            _window._current = "";
            _window._currentCount = 0;
            _window._totalCount = 0;
            _window.Repaint();
            _window._isRunning = true;
        }

        /// <summary>
        ///     同期完了をマークしてウィンドウを更新する。
        /// </summary>
        public static void Finish()
        {
            if (_window == null)
                return;

            _window._status = "完了";
            _window.Repaint();
            _window._isRunning = false;
        }

        /// <summary>
        ///     進捗状況 (現在数/総数) と処理中ファイル名を更新する。
        /// </summary>
        /// <param name="current"> 現在処理済みファイル数。 </param>
        /// <param name="total"> 総処理対象ファイル数。 </param>
        /// <param name="file"> 現在処理中のファイル名。 </param>
        public static void SetProgress(int current, int total, string file)
        {
            if (_window == null) return;
            EditorApplication.delayCall += () =>
            {
                if (_window == null) return;
                _window._currentCount = current;
                _window._totalCount = total;
                _window._current = file;
                _window.Repaint();
            };
        }

        /// <summary> 情報ログを追加する。 </summary>
        public static void Log(string message)    => AddLog(LogType.Info, message);
        /// <summary> 警告ログを追加する。 </summary>
        public static void Warning(string message) => AddLog(LogType.Warning, message);
        /// <summary> エラーログを追加する。 </summary>
        public static void Error(string message)   => AddLog(LogType.Error, message);

        /// <summary>
        ///     ウィンドウにログエントリを追加する。
        ///     ウィンドウが既に閉じられている場合は、Unity のコンソールにフォールバックして出力する。
        /// </summary>
        /// <param name="type"> ログタイプ (情報/警告/エラー)。 </param>
        /// <param name="message"> ログメッセージ。 </param>
        private static void AddLog(LogType type, string message)
        {
            if (_window == null)
            {
                FallbackToConsoleLog(type, message);
                return;
            }
            
            EditorApplication.delayCall += () =>
            {
                if (_window == null)
                {
                    FallbackToConsoleLog(type, message);
                    return;
                }
                _window._logs.Add(new LogEntry(type, message));
                if (_window._logs.Count > MAX_LOG_ENTRIES)
                {
                    _window._logs.RemoveAt(0);
                }

                _window._scrollToBottom = true;

                _window.Repaint();
            };
        }

        /// <summary>
        ///     ウィンドウが閉じられている場合に、LogEntry を Unity のコンソールにフォールバックしてログを出力する。
        /// </summary>
        /// <param name="type"> ログタイプ (情報/警告/エラー)。 </param>
        /// <param name="message"> ログメッセージ。 </param>
        private static void FallbackToConsoleLog(LogType type, string message)
        {
            switch (type)
            {
                case LogType.Info:
                    Debug.Log(message);
                    break;
                case LogType.Warning:
                    Debug.LogWarning($"[{nameof(DriveImportSyncWindow)}] {message}");
                    break;
                case LogType.Error:
                    Debug.LogError($"[{nameof(DriveImportSyncWindow)}] {message}");
                    break;
            }
        }

        /// <summary>
        ///     同期状態・進捗バー・ログを描画する。
        /// </summary>
        private void OnGUI()
        {
            // 状態と進捗バーを描画する。
            EditorGUILayout.LabelField("状態", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(_status);

            EditorGUILayout.Space();
            Rect rect = GUILayoutUtility.GetRect(1, 20);

            EditorGUI.ProgressBar(
                rect,
                _totalCount == 0 ? 0f : (float)_currentCount / _totalCount,
                $"{_currentCount}/{_totalCount}");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("現在処理中", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(string.IsNullOrEmpty(_current) ? "-" : _current);

            EditorGUILayout.Space();
            // ログを描画する。情報以外は HelpBox で目立たせる。
            EditorGUILayout.LabelField("ログ", EditorStyles.boldLabel);

            _scroll = EditorGUILayout.BeginScrollView(
                _scroll,
                GUILayout.ExpandHeight(true));

            foreach (var entry in _logs)
            {
                if (entry.Type == LogType.Info)
                {
                    EditorGUILayout.LabelField(entry.Message);
                }
                else
                {
                    var messageType = entry.Type == LogType.Warning ? MessageType.Warning : MessageType.Error;
                    EditorGUILayout.HelpBox(entry.Message, messageType);
                }
            }

            EditorGUILayout.EndScrollView();

            // 新しいログが追加されたら一番下までスクロールする。
            if (_scrollToBottom)
            {
                _scroll.y = float.MaxValue;
                _scrollToBottom = false;
            }

            // 実行中はキャンセルだけ、停止中は閉じるだけを押せるようにする。
            EditorGUILayout.BeginHorizontal();

            EditorGUI.BeginDisabledGroup(!_isRunning);
            if (GUILayout.Button("Cancel"))
            {
                DriveImportSync.Cancel();
            }
            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(_isRunning);
            if (GUILayout.Button("Close"))
            {
                Close();
            }
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        ///     ウィンドウ破棄時に保持している自身の参照を解除する。
        /// </summary>
        private void OnDestroy()
        {
            if (_window == this)
            {
                _window = null;
            }
        }

        /// <summary>
        ///     ログエントリの種類。
        /// </summary>
        private enum LogType
        {
            /// <summary> 通常情報。 </summary>
            Info,
            /// <summary> 警告。 </summary>
            Warning,
            /// <summary> エラー。 </summary>
            Error,
        }

        /// <summary>
        ///     ログエントリ。
        /// </summary>
        private readonly struct LogEntry
        {
            /// <summary> ログの種類。 </summary>
            public readonly LogType Type;
            /// <summary> ログメッセージ。 </summary>
            public readonly string Message;

            /// <summary>
            ///     ログ1件を生成する。
            /// </summary>
            public LogEntry(LogType type, string message)
            {
                Type = type;
                Message = message;
            }
        }
    }
}