using UnityEngine;

namespace KillChord.Training.Basics.Starters.Ch04
{
    /// <summary>
    ///     【悪い例】static Instance による静的シングルトン（CG-058 違反）で回転速度を保持する第4章の観察用コード。
    ///     <para> 依存関係が隠れ、テスト時の差し替えもできない。DI での書き換え対象。意図的なアンチパターンのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class BadRotationGameManager : MonoBehaviour
    {
        public static BadRotationGameManager Instance { get; private set; }

        [SerializeField]
        private float _rotationSpeed = 90f;

        public float RotationSpeed => _rotationSpeed;

        private void Awake()
        {
            // シーンに複数配置されると後勝ちで上書きされてしまう典型的な問題もある。
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
