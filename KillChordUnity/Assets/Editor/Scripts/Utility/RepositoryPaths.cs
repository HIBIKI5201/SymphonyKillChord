using System.IO;
using UnityEngine;

namespace KillChord.Editor.Utility
{
    /// <summary>
    ///     リポジトリのルートと、Unity プロジェクトの場所を返す。
    ///     Unity プロジェクトはリポジトリのルート直下の KillChordUnity/ にあり、
    ///     仕様書の写し（Docs/）・SinfoniaOperator・ビルド成果物（Build/）などはリポジトリのルートにある。
    /// </summary>
    public static class RepositoryPaths
    {
        /// <summary> Unity プロジェクトのフォルダ（Assets の親）の絶対パス。 </summary>
        public static string UnityProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        /// <summary> リポジトリのルート（Unity プロジェクトの親）の絶対パス。 </summary>
        public static string RepositoryRoot => Directory.GetParent(UnityProjectRoot).FullName;

        /// <summary> リポジトリのルートから見た Unity プロジェクトのフォルダ名。 </summary>
        public const string UNITY_PROJECT_FOLDER_NAME = "KillChordUnity";

        /// <summary>
        ///     リポジトリのルートからの相対パスを絶対パスにする。絶対パスはそのまま返す。
        /// </summary>
        /// <param name="relativePath"> リポジトリのルートからの相対パス。 </param>
        /// <returns> 絶対パス。 </returns>
        public static string FromRepositoryRoot(string relativePath)
        {
            if (Path.IsPathRooted(relativePath)) { return Path.GetFullPath(relativePath); }

            return Path.GetFullPath(Path.Combine(RepositoryRoot, relativePath));
        }
    }
}
