using KillChord.Runtime.Adaptor.InGame.Skill;
using KillChord.Runtime.Adaptor.InGame.StatusEffect;
using KillChord.Runtime.View.InGame.Sequence;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Skill
{
    /// <summary>
    ///     連撃スキルのヒット適用と、状態効果の残り時間を毎フレーム進めるViewクラス。
    /// </summary>
    [AddComponentMenu("KillChord/View/Skill/SkillHitLoopView")]
    public sealed class SkillHitLoopView : MonoBehaviour, IGameplayControllable
    {
        /// <summary>
        ///     初期化処理を行います。
        /// </summary>
        /// <param name="skillHitController"> 連撃の進行を扱うControllerです。 </param>
        /// <param name="statusEffectTickController"> 状態効果の残り時間を扱うControllerです。 </param>
        public void Initialize(
            SkillHitController skillHitController,
            StatusEffectTickController statusEffectTickController)
        {
            _skillHitController = skillHitController;
            _statusEffectTickController = statusEffectTickController;
        }

        /// <summary> ゲームプレイを開始します。 </summary>
        public void StartGameplay() => _isPlaying = true;

        /// <summary> ゲームプレイを停止します。 </summary>
        public void StopGameplay() => _isPlaying = false;

        /// <summary>
        ///     経過時間をControllerへ伝えます。
        /// </summary>
        private void Update()
        {
            if (!_isPlaying)
            {
                return;
            }

            // 先に期限切れを片付け、同じフレームの連撃に切れた効果を乗せない。
            _statusEffectTickController?.Tick(Time.deltaTime);
            _skillHitController?.Tick(Time.deltaTime);
        }

        private SkillHitController _skillHitController;
        private StatusEffectTickController _statusEffectTickController;
        private bool _isPlaying;
    }
}
