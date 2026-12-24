using KillChord.Runtime.Adaptor.InGame.Enemy;
using KillChord.Runtime.Application.InGame.Buff;
using KillChord.Runtime.Composition.InGame.Enemy;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using SymphonyFramework.PartituraModule;
using System;
using UnityEditor;
using static KillChord.Editor.AIDebugPlay.AIDebugJson;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Editor.AIDebugPlay
{
    /// <summary>
    ///     検証を続けやすくするため、Play中のプレイヤーと敵へ無敵などの状態を付け外しする。
    ///     付与した状態は現在のプレイヤーだけに効き、ステージの読み直しやPlayの終了で消える。
    /// </summary>
    [InitializeOnLoad]
    [NoAutoStaticsCleanup]
    internal static partial class AIDebugStateOverrides
    {
        /// <summary>
        ///     Play Modeの切り替わりの監視を始める。
        /// </summary>
        static AIDebugStateOverrides()
        {
            EditorApplication.playModeStateChanged += PlayModeChangedHandler;
        }

        /// <summary>
        ///     プレイヤーの無敵を切り替える。
        /// </summary>
        internal static string SetPlayerInvincible(bool isEnabled)
        {
            return Apply(() =>
            {
                CharacterEntity player = AcquirePlayer();
                if (isEnabled) { AddInvincible(player); }
                else { RemoveInvincible(); }
            });
        }

        /// <summary>
        ///     出現中の敵と、これから出現する敵の無敵を切り替える。
        /// </summary>
        internal static string SetEnemyInvincible(bool isEnabled)
        {
            return Apply(() =>
            {
                RequireEnemyRegistry().SetInvincible(isEnabled);
                _isEnemyInvincibleApplied = isEnabled;
            });
        }

        /// <summary>
        ///     プレイヤーの現在HPを変える。死亡や蘇生には使えない。
        /// </summary>
        internal static string SetPlayerHealth(float value)
        {
            return Apply(() =>
            {
                CharacterEntity player = AcquirePlayer();
                if (!float.IsFinite(value) || value <= 0f || value > player.MaxHealth.Value)
                {
                    throw new ArgumentException($"HPは0より大きく{player.MaxHealth.Value}以下で指定してください。");
                }

                float difference = value - player.CurrentHealth.Value;
                if (difference > 0f) { player.Heal(new Health(difference)); }
                else if (difference < 0f) { player.ConsumeHealth(new Health(-difference), value); }
            });
        }

        /// <summary>
        ///     プレイヤーのバリア量を変える。最大HPを超えた分は切り捨てられる。
        /// </summary>
        internal static string SetPlayerBarrier(float value)
        {
            return Apply(() =>
            {
                CharacterEntity player = AcquirePlayer();
                if (!float.IsFinite(value) || value < 0f) { throw new ArgumentException("バリアは0以上で指定してください。"); }

                player.ClearBarrier();
                if (value > 0f) { player.AddBarrier(value); }
            });
        }

        /// <summary>
        ///     プレイヤーの与ダメージ倍率を変える。1を指定すると元に戻す。
        /// </summary>
        internal static string SetPlayerAttackMultiplier(float value)
        {
            return Apply(() =>
            {
                CharacterEntity player = AcquirePlayer();
                if (!float.IsFinite(value) || value < 0f || value > MAX_ATTACK_MULTIPLIER)
                {
                    throw new ArgumentException($"与ダメージ倍率は0以上{MAX_ATTACK_MULTIPLIER}以下で指定してください。");
                }

                RemoveAttackMultiplier();
                if (value == 1f) { return; }

                // ゲーム側の同じ種類のバフを上書きしないよう、別枠で重ねる。
                _attackMultiplierEffect = new AttackPowerMultiplierBuff(value, StatusEffectReapplyPolicy.Stack);
                player.StatusEffectSystem.Add(_attackMultiplierEffect);
                _attackMultiplier = value;
            });
        }

        /// <summary>
        ///     付与した無敵と与ダメージ倍率を外す。HPとバリアは戻さない。
        /// </summary>
        internal static string Clear()
        {
            return Apply(() =>
            {
                RemovePlayerEffects();
                // ミッションの手順が付けた敵の無敵は外さない。
                if (_isEnemyInvincibleApplied) { FindEnemyRegistry()?.SetInvincible(false); }
                _isEnemyInvincibleApplied = false;
            });
        }

        /// <summary>
        ///     付与中の状態と、このPlayで一度でも使ったかを取得する。
        /// </summary>
        internal static object Read()
        {
            DropReplacedPlayer();
            return Object(("usedInThisPlay", _isUsed), ("playerInvincible", _invincibleEffect != null),
                ("playerAttackMultiplier", _attackMultiplier), ("enemyInvincible", FindEnemyRegistry()?.IsInvincible));
        }

        private const float MAX_ATTACK_MULTIPLIER = 1000f;

        private static CharacterEntity _player;
        private static IStatusEffect _invincibleEffect;
        private static IStatusEffect _attackMultiplierEffect;
        private static float _attackMultiplier = 1f;
        private static bool _isEnemyInvincibleApplied;
        private static bool _isUsed;

        /// <summary>
        ///     操作を行い、結果の状態をJSONで返す。操作できないときは理由を返す。
        /// </summary>
        private static string Apply(Action change)
        {
            try
            {
                if (!EditorApplication.isPlaying) { throw new InvalidOperationException("Play Modeで実行してください。"); }
                change();
                _isUsed = true;
                return Serialize(Object(("schemaVersion", 1), ("success", true), ("debugStates", Read()),
                    ("player", Observe(AIDebugCombatSnapshot.ReadPlayer))));
            }
            catch (Exception exception)
            {
                return Serialize(Object(("success", false), ("state", "Rejected"), ("message", exception.Message)));
            }
        }

        /// <summary>
        ///     生存中のプレイヤーを取得し、付与先として覚える。
        /// </summary>
        private static CharacterEntity AcquirePlayer()
        {
            CharacterEntity player = AIDebugCombatSnapshot.Require<PlayerModuleContainer>().PlayerEntity;
            if (player == null || player.IsDead) { throw new InvalidOperationException("生存中のプレイヤーがいません。"); }

            DropReplacedPlayer();
            _player = player;
            return player;
        }

        /// <summary>
        ///     ステージの読み直しでプレイヤーが入れ替わっていたら、前のプレイヤーの記録を捨てる。
        /// </summary>
        private static void DropReplacedPlayer()
        {
            if (_player == null) { return; }
            bool isCurrent = Partitura.TryGet(out PlayerModuleContainer module) && module != null
                && ReferenceEquals(module.PlayerEntity, _player);
            if (!isCurrent) { RemovePlayerEffects(); }
        }

        /// <summary>
        ///     無敵を付け、回避の終了で解除されないよう監視を始める。
        /// </summary>
        private static void AddInvincible(CharacterEntity player)
        {
            player.SetInvincible(true);
            if (_invincibleEffect != null) { return; }

            // 回避の終了から次の更新までのダメージも、状態効果の側で防ぐ。
            _invincibleEffect = new InvincibleBuff(StatusEffectReapplyPolicy.Stack);
            player.StatusEffectSystem.Add(_invincibleEffect);
            EditorApplication.update += KeepInvincible;
        }

        /// <summary>
        ///     回避の終了などで外れた無敵を付け直す。
        /// </summary>
        private static void KeepInvincible()
        {
            DropReplacedPlayer();
            _player?.SetInvincible(true);
        }

        /// <summary>
        ///     付与した無敵を外す。
        /// </summary>
        private static void RemoveInvincible()
        {
            if (_invincibleEffect == null) { return; }

            EditorApplication.update -= KeepInvincible;
            _player.StatusEffectSystem.Remove(_invincibleEffect);
            _player.SetInvincible(false);
            _invincibleEffect = null;
        }

        /// <summary>
        ///     付与した与ダメージ倍率を外す。
        /// </summary>
        private static void RemoveAttackMultiplier()
        {
            if (_attackMultiplierEffect != null) { _player.StatusEffectSystem.Remove(_attackMultiplierEffect); }
            _attackMultiplierEffect = null;
            _attackMultiplier = 1f;
        }

        /// <summary>
        ///     プレイヤーへ付与した状態をすべて外し、付与先を忘れる。
        /// </summary>
        private static void RemovePlayerEffects()
        {
            RemoveInvincible();
            RemoveAttackMultiplier();
            _player = null;
        }

        /// <summary>
        ///     敵の無敵を管理する登録簿を取得する。
        /// </summary>
        private static EnemyInvincibilityRegistry RequireEnemyRegistry()
        {
            return FindEnemyRegistry() ?? throw new InvalidOperationException("敵モジュールが初期化されていません。");
        }

        /// <summary>
        ///     敵の無敵を管理する登録簿を探す。戦闘中でなければnullを返す。
        /// </summary>
        private static EnemyInvincibilityRegistry FindEnemyRegistry()
        {
            return Partitura.TryGet(out EnemyModuleContainer module) ? module?.EnemyInvincibilityRegistry : null;
        }

        /// <summary>
        ///     Playの開始前と終了時に、前のPlayの記録を消す。
        /// </summary>
        private static void PlayModeChangedHandler(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode && change != PlayModeStateChange.ExitingPlayMode) { return; }

            RemovePlayerEffects();
            _isEnemyInvincibleApplied = false;
            _isUsed = false;
        }
    }
}
