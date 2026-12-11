using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.Persistent.SceneManagement
{
    /// <summary>
    ///     ロード画面付きでAdditiveシーンを読み込み・アンロードする遷移の窓口。
    ///     シーン遷移の具象ユースケースに直接依存せずに、Additive遷移だけを使うために使う。
    /// </summary>
    public interface IAdditiveSceneTransition
    {
        /// <summary>
        ///     Additiveシーンを読み込む。
        /// </summary>
        /// <param name="sceneName"> 読み込むAdditiveシーン名。 </param>
        /// <param name="ct"> キャンセルトークン。 </param>
        /// <returns> シーン読み込みの成否を示すタスク。 </returns>
        Task<bool> LoadAdditiveAsync(string sceneName, CancellationToken ct);

        /// <summary>
        ///     指定したシーンをアンロードして、指定したシーンをアクティブにする。
        /// </summary>
        /// <param name="unloadSceneName"> アンロードするシーン名。 </param>
        /// <param name="activeSceneName"> アクティブにするシーン名。 </param>
        /// <param name="ct"> キャンセルトークン。 </param>
        /// <returns> シーン遷移の成否を示すタスク。 </returns>
        Task<bool> UnloadAndSetActiveAsync(string unloadSceneName, string activeSceneName, CancellationToken ct);
    }
}
