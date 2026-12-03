using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Music;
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
        /// <param name="isJustOnlyCombo"> Justのときだけコンボを増やし、Justを外すとコンボを終える場合はtrueです。 </param>
        /// <param name="clockState">
        ///     時計型のリズムUIの状態です。時計型のUIを出している間は、曲の小節の目印で攻撃の拍子を判定します。使わない場合はnull。
        /// </param>
        public MissionProgressRecorderController(
            MissionProgress missionProgress,
            MissionEventController missionEventController,
            ComboHudPresenter comboHudPresenter,
            bool isJustOnlyCombo = false,
            RhythmClockState clockState = null)
        {
            _isJustOnlyCombo = isJustOnlyCombo;
            _clockState = clockState;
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
            _playerController.OnMoved += HandleMoved;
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
            _pendingAttackBeatKind = null;
            _isPendingAttackJust = false;

            if (_playerEntity != null)
            {
                _playerEntity.OnDamageTaken -= HandleDamageTaken;
            }

            if (_attackController != null)
            {
                _attackController.OnAttackExecuted -= HandleAttackExecuted;
                _attackController.OnAttackBeatExecuted -= HandleAttackBeatExecuted;
            }

            if (_playerController != null)
            {
                _playerController.OnMoved -= HandleMoved;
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

        /// <summary> 時計型のUIで目印を出す拍子です。3拍子と6拍子は使いません。 </summary>
        private static readonly BeatType[] CLOCK_MARK_BEATS =
        {
            BeatType.One, BeatType.Two, BeatType.Four, BeatType.Eight,
        };

        private readonly MissionProgress _missionProgress;
        private readonly MissionEventController _missionEventController;
        private CharacterEntity _playerEntity;
        private PlayerAttackController _attackController;
        private SkillController _skillController;
        private PlayerController _playerController;
        private TargetSystemController _targetSystemController;
        private IMusicSyncService _musicSyncService;
        private ComboHudPresenter _comboHudPresenter;
        private readonly bool _isJustOnlyCombo;
        private readonly RhythmClockState _clockState;
        /// <summary> <see cref="HandleAttackExecuted"/>と一緒に通知する、保留中の拍子攻撃です。 </summary>
        private MissionActionKind? _pendingAttackBeatKind;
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

        /// <summary> プレイヤー移動をMissionへ通知します。 </summary>
        private void HandleMoved()
        {
            _missionEventController.NotifyActionPerformed(MissionActionKind.Move);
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
            _pendingAttackBeatKind = ToAttackBeatKind(beatType);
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

            // Justのときだけコンボを増やす案では、Justを外した攻撃でコンボを終える。
            if (!hasHit || (_isJustOnlyCombo && !isJust))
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

            // 時計型のUIを出している間は、間隔ではなく曲の小節の目印で拍子を判定し、Justは数えない。
            if (_clockState != null && _clockState.IsClockMode)
            {
                AddClockMarkActions();
                _pendingAttackBeatKind = null;
                _isPendingAttackJust = false;
                _attackActionBuffer.Add(MissionActionKind.Attack);
                _missionEventController.NotifyActionsPerformed(_attackActionBuffer);
                return;
            }

            if (_pendingAttackBeatKind.HasValue
                && _pendingAttackBeatKind.Value != MissionActionKind.Attack)
            {
                _attackActionBuffer.Add(_pendingAttackBeatKind.Value);
            }

            // Just攻撃は拍子の色を問わずに数える。
            if (_isPendingAttackJust)
            {
                _attackActionBuffer.Add(MissionActionKind.JustAttack);
            }

            _pendingAttackBeatKind = null;
            _isPendingAttackJust = false;
            _attackActionBuffer.Add(MissionActionKind.Attack);
            _missionEventController.NotifyActionsPerformed(_attackActionBuffer);
        }

        /// <summary>
        ///     針が目印のジャスト範囲に入っている拍子の攻撃を、通知する行動に加えます。
        /// </summary>
        private void AddClockMarkActions()
        {
            for (int i = 0; i < CLOCK_MARK_BEATS.Length; i++)
            {
                BeatType beatType = CLOCK_MARK_BEATS[i];
                if (_clockState.IsOnMark((int)beatType))
                {
                    _attackActionBuffer.Add(ToAttackBeatKind(beatType));
                }
            }
        }

        /// <summary>
        ///     拍子を、その拍子の攻撃の行動に変換します。
        /// </summary>
        /// <param name="beatType"> 攻撃の拍子です。 </param>
        /// <returns> 拍子の攻撃の行動です。対応がない場合は<see cref="MissionActionKind.Attack"/>です。 </returns>
        private static MissionActionKind ToAttackBeatKind(BeatType beatType)
        {
            return beatType switch
            {
                BeatType.One => MissionActionKind.AttackOneBeat,
                BeatType.Two => MissionActionKind.AttackTwoBeat,
                BeatType.Three => MissionActionKind.AttackThreeBeat,
                BeatType.Four => MissionActionKind.AttackFourBeat,
                BeatType.Six => MissionActionKind.AttackSixBeat,
                BeatType.Eight => MissionActionKind.AttackEightBeat,
                _ => MissionActionKind.Attack,
            };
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
