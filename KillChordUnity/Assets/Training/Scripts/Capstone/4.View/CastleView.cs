using System;
using R3;
using TMPro;
using UnityEngine;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     城1つ分の表示。残りの体力を数値で出し、体力が無くなったら城を消す。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(CastleView))]
    public sealed class CastleView : MonoBehaviour
    {
        /// <summary>
        ///     表示を始める。
        /// </summary>
        /// <param name="health"> 城の体力。 </param>
        public void Bind(ReadOnlyReactiveProperty<float> health)
        {
            Unbind();
            _subscription = health.Subscribe(ShowHealth);
        }

        /// <summary>
        ///     体力の購読をやめる。
        /// </summary>
        public void Unbind()
        {
            _subscription?.Dispose();
            _subscription = null;
        }

        private const string HEALTH_FORMAT = "{0}";

        [SerializeField, Tooltip("城の本体の Renderer。")]
        private Renderer _body;

        [SerializeField, Tooltip("残りの体力を出すテキスト。")]
        private TMP_Text _healthText;

        private IDisposable _subscription;

        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>
        ///     体力を表示する。
        /// </summary>
        /// <param name="health"> 残りの体力。 </param>
        private void ShowHealth(float health)
        {
            // 少しでも残っている間は0と表示しないように切り上げる。
            _healthText.SetText(HEALTH_FORMAT, Mathf.Ceil(health));
            _body.enabled = health > 0f;
        }
    }
}
