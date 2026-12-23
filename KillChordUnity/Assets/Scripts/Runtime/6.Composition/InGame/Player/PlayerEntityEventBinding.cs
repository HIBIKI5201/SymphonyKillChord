using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Utility.Persistent;
using KillChord.Runtime.View.InGame.Animation;
using KillChord.Runtime.View.InGame.Player;
using KillChord.Runtime.View.Persistent.Music;
using System;

namespace KillChord.Runtime.Composition.InGame.Player
{
    /// <summary>
    ///     プレイヤーEntityのイベント（回避成功・HP変化・死亡・被弾）を演出や通知へつなぐクラスです。
    ///     <para> 破棄すると、購読をすべて解除します。 </para>
    /// </summary>
    public sealed class PlayerEntityEventBinding : IDisposable
    {
        /// <summary>
        ///     回避成功とHP変化の購読を始めます。
        /// </summary>
        /// <param name="playerEntity"> 購読するプレイヤーEntityです。 </param>
        /// <param name="playerView"> 回避成功の演出を出すプレイヤーViewです。 </param>
        /// <param name="justSlowMotionViewModel"> ジャスト回避のスローを出すViewModelです。 </param>
        public PlayerEntityEventBinding(
            CharacterEntity playerEntity,
            PlayerView playerView,
            JustSlowMotionViewModel justSlowMotionViewModel)
        {
            _playerEntity = playerEntity;
            _playerView = playerView;
            _justSlowMotionViewModel = justSlowMotionViewModel;
            _playerEntity.OnDamageAvoided += HandleDamageAvoided;
            _playerEntity.OnHealthChanged += HandlePlayerHealthChanged;
        }

        /// <summary>
        ///     プレイヤーの死亡をミッションへ通知します。
        /// </summary>
        /// <param name="missionEventController"> 通知先です。nullなら通知しません。 </param>
        public void BindMissionEvents(MissionEventController missionEventController)
        {
            if (missionEventController == null)
            {
                return;
            }

            _missionEventController = missionEventController;
            _playerEntity.OnDied -= HandlePlayerDied;
            _playerEntity.OnDied += HandlePlayerDied;
        }

        /// <summary>
        ///     被弾したときに、リズムの入力履歴をタイムアウトと同じ扱いで破棄します。
        /// </summary>
        /// <param name="musicSyncService"> 入力履歴を破棄する音楽同期サービスです。 </param>
        public void BindRhythmTimeoutOnDamage(IMusicSyncService musicSyncService)
        {
            _musicSyncService = musicSyncService;
            _playerEntity.OnDamageTaken -= HandlePlayerDamageTaken;
            _playerEntity.OnDamageTaken += HandlePlayerDamageTaken;
        }

        /// <summary>
        ///     購読をすべて解除します。
        /// </summary>
        public void Dispose()
        {
            if (_playerEntity == null)
            {
                return;
            }

            _playerEntity.OnDied -= HandlePlayerDied;
            _playerEntity.OnDamageAvoided -= HandleDamageAvoided;
            _playerEntity.OnHealthChanged -= HandlePlayerHealthChanged;
            _playerEntity.OnDamageTaken -= HandlePlayerDamageTaken;
            _playerEntity = null;
            _missionEventController = null;
            _musicSyncService = null;
        }

        /// <summary> ジャスト回避時にBGMへローパスをかける時間（実時間・秒）。 </summary>
        private const float JUST_DODGE_LOW_PASS_SECONDS = 0.2f;
        /// <summary> ジャスト回避時のBGMローパスのカットオフ（24Hz〜24kHzの対数軸を0〜1に正規化。0.45で約540Hz）。 </summary>
        private const float JUST_DODGE_LOW_PASS_CUTOFF = 0.45f;

        private readonly PlayerView _playerView;
        private readonly JustSlowMotionViewModel _justSlowMotionViewModel;
        private CharacterEntity _playerEntity;
        private MissionEventController _missionEventController;
        private IMusicSyncService _musicSyncService;

        /// <summary>
        ///     回避成功時の演出を再生します。
        /// </summary>
        /// <param name="damage"> 回避したダメージです。 </param>
        private void HandleDamageAvoided(Damage damage)
        {
            // 回避中に攻撃が当たったか、回避で範囲を出た直後に攻撃が来た＝ジャスト回避として、演出と短いスローを出す。
            if (_playerView != null)
            {
                _playerView.PlayDodgeSuccessFeedback();
            }

            _justSlowMotionViewModel?.PlayJustDodgeSlowMotion();
            // 一瞬BGMをこもらせて集中感を作る（統合レビュー 4.2）。
            ServiceLookup.GetOrNull<MusicPlayer>()?.PlayLowPassPulse(
                JUST_DODGE_LOW_PASS_SECONDS,
                JUST_DODGE_LOW_PASS_CUTOFF);
        }

        /// <summary>
        ///     プレイヤー死亡をミッションへ通知します。
        /// </summary>
        /// <param name="player"> 死亡したプレイヤーです。 </param>
        private void HandlePlayerDied(CharacterEntity player)
        {
            _missionEventController?.NotifyPlayerDead();
        }

        /// <summary>
        ///     プレイヤーのHP変化を受け取り、被弾時のみ演出用イベントを通知します。
        /// </summary>
        /// <param name="currentHealth"> 変化後の現在HPです。 </param>
        /// <param name="maxHealth"> 最大HPです。 </param>
        /// <param name="amountChanged"> HPの変化量です。ダメージは負、回復は正になります。 </param>
        private void HandlePlayerHealthChanged(float currentHealth, float maxHealth, float amountChanged)
        {
            // 回復では演出を出さないため、減少時のみ通知する。
            if (amountChanged >= 0f)
            {
                return;
            }

            // 被弾演出用に、プレイヤーの被弾を正の値へ直して通知する。
            EventBus<EOnPlayerTakeDamage>.Raise(new EOnPlayerTakeDamage(-amountChanged));
        }

        /// <summary>
        ///     プレイヤーの被弾を受け取り、リズムの入力履歴をタイムアウトと同じ扱いで破棄します。
        /// </summary>
        /// <param name="damage"> 実際に減ったHPです。 </param>
        private void HandlePlayerDamageTaken(Damage damage)
        {
            _musicSyncService?.ForceRhythmTimeout();
        }
    }
}
