using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Player;
using KillChord.Runtime.Adaptor.InGame.Skill;
using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Music;
using System;
using System.Collections.Generic;
using KillChord.Runtime.Adaptor.InGame.Combo;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     戦闘モジュールのイベントをミッション実績値へ記録します。
    /// </summary>
    public sealed class MissionProgressRecorderController : IDisposable
    {
        /// <summary>
        ///     記録対象のミッション進行を設定します。
        /// </summary>
        /// <param name="missionProgress"> 記録対象です。 </param>
        /// <param name="missionEventController"> ミッション行動を通知するControllerです。 </param>
        /// <param name="comboHudPresenter"> コンボHUDへ現在のコンボ数を反映するPresenterです。 </param>
        /// <param name="attackActionClassifier">
        ///     1回の攻撃を、拍子の攻撃とJust攻撃の行動に分ける処理です。Composition から必ず渡します。
        /// </param>
        public MissionProgressRecorderController(
            MissionProgress missionProgress,
            MissionEventController missionEventController,
            ComboHudPresenter comboHudPresenter,
            IAttackActionClassifier attackActionClassifier)
        {
            _attackActionClassifier = attackActionClassifier
                ?? throw new ArgumentNullException(nameof(attackActionClassifier));
            _missionProgress = missionProgress
                ?? throw new ArgumentNullException(nameof(missionProgress));
            _missionEventController = missionEventController
                ?? throw new ArgumentNullException(nameof(missionEventController));
            _comboHudPresenter = comboHudPresenter
                ?? throw new ArgumentNullException(nameof(comboHudPresenter));
        }

        /// <summary>
        ///     プレイヤー、攻撃、スキルのイベントを購読します。
        /// </summary>
        /// <param name="playerEntity"> プレイヤーEntityです。 </param>
        /// <param name="playerController"> プレイヤー移動Controllerです。 </param>
        /// <param name="attackController"> プレイヤー攻撃Controllerです。 </param>
        /// <param name="skillController"> スキルControllerです。 </param>
        /// <param name="targetSystemController"> ターゲット選択Controllerです。 </param>
        /// <param name="musicSyncService"> リズムタイムアウトを通知するサービスです。 </param>
        public void Bind(
            CharacterEntity playerEntity,
            PlayerController playerController,
            PlayerAttackController attackController,
            SkillController skillController,
            TargetSystemController targetSystemController,
            IMusicSyncService musicSyncService)
        {
            // 以前の購読を解除してから、参照を差し替える。
            Unbind();

            _playerEntity = playerEntity
                ?? throw new ArgumentNullException(nameof(playerEntity));
            _attackController = attackController
                ?? throw new ArgumentNullException(nameof(attackController));
            _skillController = skillController
                ?? throw new ArgumentNullException(nameof(skillController));
            _playerController = playerController
                ?? throw new ArgumentNullException(nameof(playerController));
            _targetSystemController = targetSystemController
                ?? throw new ArgumentNullException(nameof(targetSystemController));
            _musicSyncService = musicSyncService
                ?? throw new ArgumentNullException(nameof(musicSyncService));

            // ミッションの進行に関わるイベントを購読する。
            _playerEntity.OnDamageTaken += HandleDamageTaken;
            _playerEntity.OnDamageAvoided += HandleJustDodged;
            _playerController.OnMoved += HandleMoved;
            _playerController.OnMovedDistance += HandleMovedDistance;
            _playerController.OnDodgeSucceeded += HandleDodgeSucceeded;
            _attackController.OnAttackExecuted += HandleAttackExecuted;
            _attackController.OnAttackBeatExecuted += HandleAttackBeatExecuted;
            _skillController.OnSkillAnimationRequested += HandleSkillAnimationRequested;
            _targetSystemController.OnLockOnInputPerformed += HandleLockOnInputPerformed;
            _musicSyncService.OnRhythmTimedOut += HandleRhythmTimedOutHandler;
        }

        /// <summary>
        ///     購読中の戦闘イベントを解除します。
        /// </summary>
        public void Unbind()
        {
            // 保留中の攻撃の種類を消し、各イベントの購読を解除する。
            _pendingAttackBeatType = null;
            _isPendingAttackJust = false;

            if (_playerEntity != null)
            {
                _playerEntity.OnDamageTaken -= HandleDamageTaken;
                _playerEntity.OnDamageAvoided -= HandleJustDodged;
            }

            if (_attackController != null)
            {
                _attackController.OnAttackExecuted -= HandleAttackExecuted;
                _attackController.OnAttackBeatExecuted -= HandleAttackBeatExecuted;
            }

            if (_playerController != null)
            {
                _playerController.OnMoved -= HandleMoved;
                _playerController.OnMovedDistance -= HandleMovedDistance;
                _playerController.OnDodgeSucceeded -= HandleDodgeSucceeded;
            }

            if (_skillController != null)
            {
                _skillController.OnSkillAnimationRequested -= HandleSkillAnimationRequested;
            }

            if (_targetSystemController != null)
            {
                _targetSystemController.OnLockOnInputPerformed -= HandleLockOnInputPerformed;
            }

            if (_musicSyncService != null)
            {
                _musicSyncService.OnRhythmTimedOut -= HandleRhythmTimedOutHandler;
            }

            // 参照を解除する。
            _playerEntity = null;
            _attackController = null;
            _skillController = null;
            _playerController = null;
            _targetSystemController = null;
            _musicSyncService = null;
        }

        /// <summary>
        ///     イベント購読を解除します。
        /// </summary>
        public void Dispose()
        {
            Unbind();
        }

        private readonly MissionProgress _missionProgress;
        private readonly MissionEventController _missionEventController;
        private CharacterEntity _playerEntity;
        private PlayerAttackController _attackController;
        private SkillController _skillController;
        private PlayerController _playerController;
        private TargetSystemController _targetSystemController;
        private IMusicSyncService _musicSyncService;
        private ComboHudPresenter _comboHudPresenter;
        private readonly IAttackActionClassifier _attackActionClassifier;
        /// <summary> <see cref="HandleAttackExecuted"/>と一緒に通知する、保留中の攻撃の拍子です。 </summary>
        private BeatType? _pendingAttackBeatType;
        /// <summary> 保留中の攻撃がJust攻撃だった場合はtrueです。 </summary>
        private bool _isPendingAttackJust;
        private readonly List<MissionActionKind> _attackActionBuffer = new();

        /// <summary>
        ///     リズム入力が途絶えたとき、コンボを破棄してHUDへ反映します。
        /// </summary>
        private void HandleRhythmTimedOutHandler()
        {
            _missionProgress.ResetCombo();
            _comboHudPresenter.Present(_missionProgress.ComboCount.Value);
        }

        /// <summary>
        ///     回避の実行をミッションへ通知します。敵の攻撃を実際に避けられたかどうかは問いません。
        /// </summary>
        private void HandleDodgeSucceeded()
        {
            _missionEventController.NotifyActionPerformed(MissionActionKind.Dodge);
        }

        /// <summary>
        ///     回避中に敵の攻撃が当たった（ジャスト回避）とき、コンボを1増やし、リズムタイムアウトまでの猶予を戻します。
        ///     プレイヤーの無敵は回避中だけなので、攻撃を無効にした回数がそのままジャスト回避の回数になります。
        ///     連撃を続けて避けた場合は、当たった攻撃の数だけ増えます。
        /// </summary>
        /// <param name="avoidedDamage"> 無効にした攻撃のダメージです。 </param>
        private void HandleJustDodged(Damage avoidedDamage)
        {
            _missionProgress.IncrementCombo();
            _comboHudPresenter.Present(_missionProgress.ComboCount.Value);
            _musicSyncService.ExtendRhythmTimeout();
        }

        /// <summary> プレイヤー移動をMissionへ通知します。 </summary>
        private void HandleMoved()
        {
            _missionEventController.NotifyActionPerformed(MissionActionKind.Move);
        }

        /// <summary> プレイヤーが移動した距離を記録します。 </summary>
        /// <param name="distance"> 移動した距離（m）です。 </param>
        private void HandleMovedDistance(float distance)
        {
            _missionProgress.RecordMovedDistance(distance);
        }

        /// <summary> ロックオン入力で対象を捉えたことをMissionへ通知します。攻撃時の自動ロックオンは数えません。 </summary>
        private void HandleLockOnInputPerformed()
        {
            _missionEventController.NotifyActionPerformed(MissionActionKind.LockOn);
        }

        /// <summary>
        ///     攻撃拍子を保留します。
        ///     <para>
        ///         1回の攻撃では拍子付きの行動が先に、汎用の<see cref="MissionActionKind.Attack"/>が後に発火します。
        ///         個別に通知すると、拍子側でミッションのステップが進んだ場合に
        ///         Attack側が次のステップへ計上されてしまうため、
        ///         ここでは通知せず<see cref="HandleAttackExecuted"/>でまとめて通知します。
        ///     </para>
        /// </summary>
        /// <param name="beatType"> 実行した攻撃の拍子です。 </param>
        /// <param name="isJustHit"> Just攻撃だった場合はtrueです。 </param>
        private void HandleAttackBeatExecuted(BeatType beatType, bool isJustHit)
        {
            _isPendingAttackJust = isJustHit;
            _pendingAttackBeatType = beatType;
        }

        /// <summary>
        ///     被弾によるダメージを記録し、コンボを破棄します。
        /// </summary>
        /// <remarks>
        ///     スキルのHP消費は被ダメージとして扱わないため、HP変化ではなく被弾のイベントを使います。
        /// </remarks>
        /// <param name="damage"> 実際に減ったHPです。 </param>
        private void HandleDamageTaken(Damage damage)
        {
            _missionProgress.RecordDamageTaken(damage.Value);
            _missionProgress.ResetCombo();
            _comboHudPresenter.Present(_missionProgress.ComboCount.Value);
        }

        /// <summary>
        ///     プレイヤー攻撃の武器種類とコンボを記録します。
        /// </summary>
        /// <param name="weaponId"> 使用した武器IDです。 </param>
        /// <param name="hasHit"> 攻撃が命中した場合はtrueです。 </param>
        private void HandleAttackExecuted(string weaponId, bool hasHit)
        {
            _missionProgress.RecordWeaponUse(weaponId);
            // 通知で保留中のJustの状態が消えるため、先に取っておく。
            bool isJust = _isPendingAttackJust;
            NotifyAttackActions();

            // コンボはJustのときだけ増やし、外れた攻撃やJustを外した攻撃でコンボを終える。
            if (!hasHit || !isJust)
            {
                _missionProgress.ResetCombo();
                _comboHudPresenter.Present(_missionProgress.ComboCount.Value);
                return;
            }
            _missionProgress.IncrementCombo();
            _comboHudPresenter.Present(_missionProgress.ComboCount.Value);
        }

        /// <summary>
        ///     1回の攻撃で発生した行動を、まとめてMissionへ通知します。
        /// </summary>
        private void NotifyAttackActions()
        {
            _attackActionBuffer.Clear();

            // 拍子の攻撃とJust攻撃のどれに当たるかは、Compositionで差し込んだ判定に任せる。
            if (_pendingAttackBeatType.HasValue)
            {
                _attackActionClassifier.Classify(
                    _pendingAttackBeatType.Value, _isPendingAttackJust, _attackActionBuffer);
            }

            _pendingAttackBeatType = null;
            _isPendingAttackJust = false;
            _attackActionBuffer.Add(MissionActionKind.Attack);
            _missionEventController.NotifyActionsPerformed(_attackActionBuffer);
        }

        /// <summary>
        ///     スキル発動をミッションへ通知します。
        /// </summary>
        /// <param name="animationKey"> 発動したスキルのアニメーションキーです。 </param>
        private void HandleSkillAnimationRequested(string animationKey)
        {
            _missionEventController.NotifyActionPerformed(MissionActionKind.Skill);
        }
    }
}
