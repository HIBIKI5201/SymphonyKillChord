using Cysharp.Threading.Tasks;
using KillChord.Runtime.Adaptor.InGame.Animation;
using System;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.View.InGame.Enemy
{
    /// <summary>
    ///     敵の死亡演出（ワンショットアニメーション待機と死体消滅のマテリアル演出）を再生するビュー。
    /// </summary>
    public sealed class EnemyDeathSequenceView
    {
        /// <summary>
        ///     死体消滅演出を再生するビューを受け取って初期化する。
        /// </summary>
        /// <param name="destroyEffectView"> 死体消滅演出。未設定の場合はマテリアル演出を行いません。 </param>
        public EnemyDeathSequenceView(EnemyDestroyEffectView destroyEffectView)
        {
            _destroyEffectView = destroyEffectView;
        }

        /// <summary>
        ///     死亡ワンショットアニメーションの再生時間だけ待機してから、死体消滅のマテリアル演出を再生する。
        /// </summary>
        /// <param name="animationContext"> ワンショットアニメーションの要求先です。未設定の場合は既定秒数だけ待機します。 </param>
        /// <param name="deathAnimationKey"> 死亡時に再生するワンショットアニメーションキーです。 </param>
        /// <param name="destroyAnimationKey"> 死体消滅時のワンショットアニメーションキーです。 </param>
        /// <param name="fallbackSeconds"> 死亡アニメーションキーが見つからない場合の待機秒数です。 </param>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        public async UniTask PlayAsync(
            ICharacterAnimationViewContext animationContext,
            string deathAnimationKey,
            string destroyAnimationKey,
            float fallbackSeconds,
            CancellationToken cancellationToken)
        {
            //TODO 拡張性をもたせた設計にする。
            float waitSeconds = fallbackSeconds;

            if (animationContext != null
                && animationContext.Signal.TryRequestOneShot(deathAnimationKey, out float deathDuration))
            {
                waitSeconds = deathDuration;
                animationContext.ViewModel.SetVelocity(Vector2.zero);
            }

            if (waitSeconds > 0f)
            {
                //TODO ボイス処理を追加する。
                await UniTask.Delay(TimeSpan.FromSeconds(waitSeconds), cancellationToken: cancellationToken);
            }

            if (animationContext != null)
            {
                animationContext.Signal.TryRequestOneShot(destroyAnimationKey, out _);
            }

            await PlayDeathMaterialEffectAsync();
        }

        private readonly EnemyDestroyEffectView _destroyEffectView;

        /// <summary>
        ///     死体消滅演出を再生する。演出Viewが未設定の場合は何もしない。
        /// </summary>
        private async UniTask PlayDeathMaterialEffectAsync()
        {
            if (_destroyEffectView == null)
            {
                return;
            }

            await _destroyEffectView.PlayDeathMaterialEffectAsync();
        }
    }
}
