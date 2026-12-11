using System.IO;
using TMPro;
using UnityEngine;

namespace KillChord.Training.Basics.Starters.Ch03
{
    /// <summary>
    ///     【悪い例】計算・進行・UI表示・音・セーブをすべて1つの MonoBehaviour に詰め込んだ第3章の観察用コード。
    ///     <para> 第8章以降で学ぶ6レイヤーへの分解対象。意図的なアンチパターンのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class TrainingComboManager : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI _comboText;

        [SerializeField]
        private TextMeshProUGUI _scoreText;

        [SerializeField]
        private AudioSource _audioSource;

        [SerializeField]
        private AudioClip _comboSe;

        private int _comboCount;
        private int _totalScore;
        private int _maxCombo;

        /// <summary>
        ///     ノーツ命中時の処理。計算・UI更新・サウンド再生・永続化をすべてこのメソッドで行う。
        /// </summary>
        public void OnNoteHit(bool isPerfect)
        {
            // (1) ゲームルール計算（コンボ加算・倍率計算）
            _comboCount++;
            if (_comboCount > _maxCombo)
            {
                _maxCombo = _comboCount;
            }

            float multiplier = 1.0f + (_comboCount / 10) * 0.2f;
            int baseScore = isPerfect ? 100 : 50;
            _totalScore += Mathf.RoundToInt(baseScore * multiplier);

            // (2) UI更新（画面表示）
            if (_comboText != null)
            {
                _comboText.text = $"{_comboCount} COMBO!";
            }

            if (_scoreText != null)
            {
                _scoreText.text = $"SCORE: {_totalScore}";
            }

            // (3) サウンド再生（演出）
            if (_audioSource != null && _comboSe != null)
            {
                _audioSource.PlayOneShot(_comboSe);
            }

            // (4) 永続化（ファイル保存）
            string path = Path.Combine(Application.persistentDataPath, "training_max_combo.txt");
            File.WriteAllText(path, _maxCombo.ToString());
        }
    }
}
