using KillChord.Runtime.Adaptor.Persistent.Achievement;
using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.Persistent.Achievement;
using KillChord.Runtime.Utility.Persistent;
using SymphonyFramework.PartituraModule;
using System;

namespace KillChord.Runtime.Composition.InGame.Achievement
{
    /// <summary>
    ///     1回の戦闘の出来事（ジャスト回避・撃破・スキル発動・コンボ・ノーダメージ）を実績へつなぐクラスです。
    ///     <para> 破棄すると、購読をすべて解除します。 </para>
    /// </summary>
    public sealed class AchievementBattleBinding : IDisposable
    {
        /// <summary>
        ///     戦闘の開始を実績へ伝え、出来事の購読を始めます。
        /// </summary>
        /// <param name="controller"> 実績のControllerです。 </param>
        /// <param name="missionProgress"> この戦闘のミッションの進行です。 </param>
        /// <param name="playerEntity"> プレイヤーEntityです。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合に発生します。 </exception>
        public AchievementBattleBinding(
            AchievementController controller,
            MissionProgress missionProgress,
            CharacterEntity playerEntity)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
            _missionProgress = missionProgress ?? throw new ArgumentNullException(nameof(missionProgress));
            _playerEntity = playerEntity ?? throw new ArgumentNullException(nameof(playerEntity));

            _controller.BeginBattle();
            _playerEntity.OnDamageAvoided += HandleDamageAvoided;
            EventBus<EOnEnemyDefeated>.Register(HandleEnemyDefeated);
            EventBus<EOnSkillExecuted>.Register(HandleSkillExecuted);
        }

        /// <summary>
        ///     戦闘のクリアを実績へ記録します。
        /// </summary>
        /// <param name="isTutorial"> チュートリアルステージの場合はtrueです。 </param>
        public void RecordClear(bool isTutorial)
        {
            // チュートリアルは敵が出ないため、ノーダメージの実績の対象から外す。
            if (!isTutorial && !IsRecordingSuppressed && _missionProgress.DamageTaken.Value <= 0f)
            {
                _controller.RecordValue(AchievementConditionKind.NoDamageClear, 1);
            }
        }

        /// <summary>
        ///     リザルトが表示されたことを伝え、溜まっている解除バナーを表示します。
        /// </summary>
        public void NotifyResultShown()
        {
            RecordMaxCombo();
            _ = _controller.ResumeNotificationAsync();
        }

        /// <summary>
        ///     途中でやめた戦闘の分も含めて記録を保存し、購読をすべて解除します。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _playerEntity.OnDamageAvoided -= HandleDamageAvoided;
            EventBus<EOnEnemyDefeated>.Unregister(HandleEnemyDefeated);
            EventBus<EOnSkillExecuted>.Unregister(HandleSkillExecuted);
            RecordMaxCombo();
            _ = _controller.SaveAsync();
        }

        private readonly AchievementController _controller;
        private readonly MissionProgress _missionProgress;
        private readonly CharacterEntity _playerEntity;
        private bool _isDisposed;

        /// <summary> セーブを止めている検証用のプレイで、実績も記録しない場合はtrueです。 </summary>
        private static bool IsRecordingSuppressed =>
            Partitura.TryGet(out ISaveSuppression saveSuppression) && saveSuppression.IsSaveSuppressed;

        /// <summary>
        ///     ジャスト回避を数えます。
        /// </summary>
        /// <param name="avoidedDamage"> 無効にした攻撃のダメージです。 </param>
        private void HandleDamageAvoided(Damage avoidedDamage)
        {
            AddCount(AchievementConditionKind.JustDodgeCount);
        }

        /// <summary>
        ///     敵の撃破を数えます。
        /// </summary>
        /// <param name="defeated"> 撃破の通知です。 </param>
        private void HandleEnemyDefeated(EOnEnemyDefeated defeated)
        {
            AddCount(AchievementConditionKind.EnemyDefeatCount);
        }

        /// <summary>
        ///     スキルの発動を数えます。
        /// </summary>
        /// <param name="executed"> スキル発動の通知です。 </param>
        private void HandleSkillExecuted(EOnSkillExecuted executed)
        {
            AddCount(AchievementConditionKind.SkillExecutionCount);
        }

        /// <summary>
        ///     記録を止めていなければ、累計へ1を足します。
        /// </summary>
        /// <param name="conditionKind"> 条件に使う値の種類です。 </param>
        private void AddCount(AchievementConditionKind conditionKind)
        {
            if (!IsRecordingSuppressed)
            {
                _controller.AddCount(conditionKind);
            }
        }

        /// <summary>
        ///     この戦闘の最大コンボ数を記録します。
        /// </summary>
        private void RecordMaxCombo()
        {
            if (!IsRecordingSuppressed)
            {
                _controller.RecordValue(AchievementConditionKind.MaxCombo, _missionProgress.MaxCombo.Value);
            }
        }
    }
}
