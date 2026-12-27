using UnityEngine;

namespace KillChord.Runtime.View.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     スキルの効果が続いている間の表示1つ分を再生するView。
    /// </summary>
    [AddComponentMenu("KillChord/View/Skill/StatusVisualInstance")]
    public sealed class StatusVisualInstance : MonoBehaviour
    {
        /// <summary> 粒子が残っている場合は true。 </summary>
        public bool IsPlaying
        {
            get
            {
                for (int i = 0; i < _particleSystems.Length; i++)
                {
                    if (_particleSystems[i].IsAlive(false))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        ///     表示を最初から再生する。
        /// </summary>
        public void Play()
        {
            for (int i = 0; i < _particleSystems.Length; i++)
            {
                _particleSystems[i].Play(false);
            }
        }

        /// <summary>
        ///     表示を止める。設定に応じて、残った粒子が消えるのを待つか、すぐに消す。
        /// </summary>
        public void Stop()
        {
            StopParticles(_clearsOnStop
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>
        ///     残った粒子ごと、表示をすぐに消す。
        /// </summary>
        public void StopImmediately()
        {
            StopParticles(ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        [SerializeField, Tooltip("再生するParticleSystemの一覧です。")]
        private ParticleSystem[] _particleSystems;

        [SerializeField, Tooltip("止めたときに、残った粒子もすぐに消すかどうかです。効果が切れた瞬間に消したい表示で有効にします。")]
        private bool _clearsOnStop;

        /// <summary>
        ///     全てのParticleSystemを指定した方法で止める。
        /// </summary>
        /// <param name="stopBehavior"> 残った粒子の扱い。 </param>
        private void StopParticles(ParticleSystemStopBehavior stopBehavior)
        {
            for (int i = 0; i < _particleSystems.Length; i++)
            {
                _particleSystems[i].Stop(false, stopBehavior);
            }
        }
    }
}
