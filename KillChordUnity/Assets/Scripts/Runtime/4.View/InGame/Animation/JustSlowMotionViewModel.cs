using KillChord.Runtime.Adaptor.InGame.Animation;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Animation
{
    /// <summary>
    ///     ジャスト成立時のスローモーションの状態を保持し、
    ///     プレイヤーと敵のアニメーションへ現在の再生倍率を渡すViewModel。
    ///     ゲーム内時刻（Time.time）で進めるため、ポーズ中は止まる。
    /// </summary>
    public sealed class JustSlowMotionViewModel : IJustSlowMotionViewModel
    {
        /// <summary>
        ///     スローモーションの設定を受け取る。
        /// </summary>
        /// <param name="settings"> スローモーションの長さと倍率の設定。 </param>
        /// <param name="justDodgeSettings"> ジャスト回避のスローモーションの設定。未指定ならジャスト回避ではスローにしない。 </param>
        public JustSlowMotionViewModel(JustSlowMotionSettings settings, JustSlowMotionSettings justDodgeSettings = null)
        {
            _curve = new JustSlowMotionCurve(settings);
            _justDodgeCurve = justDodgeSettings != null ? new JustSlowMotionCurve(justDodgeSettings) : null;
        }

        /// <summary>
        ///     このフレームのアニメーション再生倍率を取得する。
        /// </summary>
        /// <returns> アニメーション再生倍率。等速は1。 </returns>
        public float GetCurrentPlaybackScale()
        {
            float scale = _curve.GetPlaybackScale(Time.time, Time.deltaTime);
            // ジャスト攻撃とジャスト回避のスローが重なったときは、両方の倍率を掛ける。
            return _justDodgeCurve != null
                ? scale * _justDodgeCurve.GetPlaybackScale(Time.time, Time.deltaTime)
                : scale;
        }

        /// <summary>
        ///     現在の時刻からスローモーションを始める。
        /// </summary>
        public void PlayJustSlowMotion()
        {
            _curve.StartAt(Time.time);
        }

        /// <summary>
        ///     現在の時刻から、ジャスト回避用の短いスローモーションを始める。
        /// </summary>
        public void PlayJustDodgeSlowMotion()
        {
            _justDodgeCurve?.StartAt(Time.time);
        }

        private readonly JustSlowMotionCurve _curve;
        private readonly JustSlowMotionCurve _justDodgeCurve;
    }
}
