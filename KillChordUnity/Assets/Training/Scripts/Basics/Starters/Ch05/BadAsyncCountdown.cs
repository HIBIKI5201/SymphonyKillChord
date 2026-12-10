using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace KillChord.Training.Basics.Starters.Ch05
{
    /// <summary>
    ///     【悪い例】async void・CancellationToken 未使用のカウントダウン演出。第5章の観察用コード。
    ///     <para> 待機中に GameObject が破棄されると MissingReferenceException を再現する。意図的なアンチパターンのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class BadAsyncCountdown : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI _countdownText;

        [SerializeField]
        private int _startSeconds = 5;

        private async void Start()
        {
            // async void のため呼び出し元は完了を待てず、例外も呼び出し元で捕捉できない。
            await RunCountdownAsync();
        }

        private async Task RunCountdownAsync()
        {
            for (int remaining = _startSeconds; remaining > 0; remaining--)
            {
                // CancellationToken を渡していないため、破棄後も待機が継続してしまう。
                await Task.Delay(1000);

                // 破棄済みでも実行され続け、_countdownText へのアクセスで例外が発生し得る。
                _countdownText.text = remaining.ToString();
            }

            _countdownText.text = "START!";
        }
    }
}
