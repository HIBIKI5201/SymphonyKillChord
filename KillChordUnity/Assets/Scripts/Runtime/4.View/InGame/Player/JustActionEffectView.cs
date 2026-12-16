using UnityEngine;

namespace KillChord.Runtime.View.InGame.Player
{
    /// <summary>
    ///     ジャスト攻撃・ジャスト回避の音波リングと、回避の軌道に残る光の粒を再生するView。
    ///     プレイヤーの子に置き、リングは常に足元へ水平に広げる。
    /// </summary>
    [AddComponentMenu("KillChord/View/Player/JustActionEffectView")]
    public sealed class JustActionEffectView : MonoBehaviour
    {
        /// <summary>
        ///     回避の開始位置を控える。ジャスト回避になったとき、ここからの軌道に光の粒を並べる。
        /// </summary>
        public void BeginDodge()
        {
            _dodgeStartPosition = transform.position;
            _isDodging = true;
        }

        /// <summary>
        ///     回避の終了で、光の粒を新しく出すのを止める。出ている粒は余韻として残す。
        /// </summary>
        public void EndDodge()
        {
            _dodgeEndPosition = transform.position;
            _isDodging = false;
            if (_dodgeSparkParticle != null)
            {
                _dodgeSparkParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        /// <summary>
        ///     ジャスト攻撃の音波リングを足元に出す。
        /// </summary>
        public void PlayJustAttack()
        {
            EmitRing(_attackRingDiameter);
        }

        /// <summary>
        ///     ジャスト回避の音波リングを足元に出し、回避の軌道に光の粒を残す。
        /// </summary>
        public void PlayJustDodge()
        {
            // 連撃をまとめて避けたときに、同じ演出が重なって白く飛ばないようにする。
            if (Time.unscaledTime - _lastJustDodgeTime < MIN_JUST_DODGE_INTERVAL_SECONDS)
            {
                return;
            }

            _lastJustDodgeTime = Time.unscaledTime;
            EmitRing(_dodgeRingDiameter);
            EmitSparksAlongDodge();
        }

        /// <summary> ジャスト回避の演出を続けて出せる最短の間隔（秒）。 </summary>
        private const float MIN_JUST_DODGE_INTERVAL_SECONDS = 0.08f;

        [SerializeField, Tooltip("音波リングのParticleSystem。水平のビルボードで、足元についてくるようローカル空間で動かす。")]
        private ParticleSystem _ringParticle;

        [SerializeField, Tooltip("回避の軌道に残す光の粒のParticleSystem。ワールド空間で動かし、移動距離に応じて出す。")]
        private ParticleSystem _dodgeSparkParticle;

        [SerializeField, Min(0f), Tooltip("ジャスト攻撃のリングが広がりきったときの直径（m）。")]
        private float _attackRingDiameter = 5f;

        [SerializeField, Min(0f), Tooltip("ジャスト回避のリングが広がりきったときの直径（m）。")]
        private float _dodgeRingDiameter = 7f;

        [SerializeField, Min(0f), Tooltip("地面へのめり込みを避けるため、リングを足元から浮かせる高さ（m）。")]
        private float _ringGroundOffset = 0.06f;

        [SerializeField, Min(0), Tooltip("ジャスト回避の瞬間に、回避の開始位置から今の位置までに並べる光の粒の数。")]
        private int _sparkCount = 40;

        [SerializeField, Min(0f), Tooltip("光の粒を出す高さの中心（m）。足元からの高さ。")]
        private float _sparkHeight = 0.9f;

        private Vector3 _dodgeStartPosition;
        private Vector3 _dodgeEndPosition;
        private bool _isDodging;
        private float _lastJustDodgeTime = float.NegativeInfinity;

        /// <summary>
        ///     足元に水平な音波リングを1つ出す。回避で移動している間も足元についてくる。
        /// </summary>
        /// <param name="diameter"> 広がりきったときの直径（m）。 </param>
        private void EmitRing(float diameter)
        {
            if (_ringParticle == null)
            {
                return;
            }

            ParticleSystem.EmitParams emitParams = new()
            {
                position = Vector3.up * _ringGroundOffset,
                velocity = Vector3.zero,
                startSize = diameter,
            };
            _ringParticle.Emit(emitParams, 1);
        }

        /// <summary>
        ///     回避の開始位置から今の位置までに光の粒を並べ、回避が終わるまで移動に合わせて出し続ける。
        ///     回避が終わったあとに成立した場合は、回避した軌道にだけ並べる。
        /// </summary>
        private void EmitSparksAlongDodge()
        {
            if (_dodgeSparkParticle == null)
            {
                return;
            }

            Vector3 heightOffset = Vector3.up * _sparkHeight;
            Vector3 start = _dodgeStartPosition + heightOffset;
            Vector3 end = (_isDodging ? transform.position : _dodgeEndPosition) + heightOffset;
            _dodgeSparkParticle.Play();
            for (int i = 0; i < _sparkCount; i++)
            {
                // 位置だけ軌道に合わせ、散らばり方はParticleSystemの形状の設定に任せる。
                ParticleSystem.EmitParams emitParams = new()
                {
                    position = Vector3.Lerp(start, end, Random.value),
                    applyShapeToPosition = true,
                };
                _dodgeSparkParticle.Emit(emitParams, 1);
            }

            // 回避は終わっているため、このあとの移動では光の粒を出さない。
            if (!_isDodging)
            {
                _dodgeSparkParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
