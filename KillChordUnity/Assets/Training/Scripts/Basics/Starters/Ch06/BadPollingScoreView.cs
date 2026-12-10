using TMPro;
using UnityEngine;

namespace KillChord.Training.Basics.Starters.Ch06
{
    /// <summary>
    ///     第6章の観察用：Update ポーリングで毎フレーム文字列生成・UI更新を行うスコア保持モデル。
    /// </summary>
    internal sealed class TrainingBadScoreModel
    {
        public int Score { get; private set; }

        public void AddScore(int delta)
        {
            Score += delta;
        }
    }

    /// <summary>
    ///     【悪い例】Update() で毎フレーム監視してUIを書き換えるポーリング実装。第6章の観察用コード。
    ///     <para> スコアが変化していないフレームでも毎回文字列生成とUI更新が走る。意図的なアンチパターンのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class BadPollingScoreView : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI _scoreText;

        private readonly TrainingBadScoreModel _model = new();

        [ContextMenu("Add Score (350)")]
        private void AddScoreFromMenu()
        {
            _model.AddScore(350);
        }

        private void Update()
        {
            // 値が変わっていないフレームでも毎回文字列生成とUI書き換えが走ってしまう。
            _scoreText.text = $"Score: {_model.Score}";
        }
    }
}
