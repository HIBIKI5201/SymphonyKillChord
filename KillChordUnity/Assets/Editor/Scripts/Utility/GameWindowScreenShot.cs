using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KillChord.Editor.Utility
{
    /// <summary>
    ///     Gameビューのスクリーンショットを保存するエディタユーティリティ。
    /// </summary>
    public static class GameWindowScreenShot
    {
        private const string MENU_PATH = ToolConst.TOOLS_PATH + "Take Screenshot %&s";
        private const string SCREENSHOTS_FOLDER_NAME = "Screenshots";
        private const string FILE_NAME_PREFIX = "screenshot_";
        private const string TIMESTAMP_FORMAT = "yyyyMMdd_HHmmss";
        private const string FILE_EXTENSION = ".png";

        /// <summary>
        ///     現在のGameビューをPNG画像として保存する。
        /// </summary>
        [MenuItem(MENU_PATH)]
        private static void CaptureScreenShot()
        {
            // 保存先フォルダが存在しない場合は作成する。
            string folderPath = Path.Combine(Application.dataPath, SCREENSHOTS_FOLDER_NAME);
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // タイムスタンプ付きのファイル名でスクリーンショットを出力する。
            string fileName = FILE_NAME_PREFIX + DateTime.Now.ToString(TIMESTAMP_FORMAT) + FILE_EXTENSION;
            string fullPath = Path.Combine(folderPath, fileName);

            ScreenCapture.CaptureScreenshot(fullPath);
            Debug.Log($"[{nameof(GameWindowScreenShot)}] Saved: {fullPath}");

            AssetDatabase.Refresh();
        }
    }
}
