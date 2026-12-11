using System.Threading.Tasks;

namespace KillChord.Runtime.Adaptor.InGame.Sequence
{
    /// <summary>
    ///     ポーズ画面で「ステージをあきらめる」を選んだときの遷移を表すインターフェース。
    ///     <para>
    ///         戻り先(タイトル・ホームなど)ごとに実装を分け、どれを使うかはCompositionが注入する。
    ///         呼び出し側は戻り先を知らずに遷移だけを要求する。
    ///     </para>
    /// </summary>
    public interface IStageGiveUpTransition
    {
        /// <summary>
        ///     ステージをあきらめて戻り先のシーンへ遷移する。
        /// </summary>
        /// <param name="fallbackFromSceneName">
        ///     バトルステージが選択されていない場合に遷移元とするシーン名。
        /// </param>
        /// <returns> 遷移に成功した場合はtrue。 </returns>
        Task<bool> GiveUpAsync(string fallbackFromSceneName);
    }
}
