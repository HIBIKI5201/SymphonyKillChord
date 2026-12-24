using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.Domain.InGame.Mission
{
    /// <summary>
    ///     ミッション進行を保持するEntityクラス。
    /// </summary>
    public class MissionProgress
    {
        /// <summary>
        ///     MissionProgress クラスの新しいインスタンスを初期化します。
        /// </summary>
        public MissionProgress()
        {
            _elapsedTime = new MissionElapsedTime(0f);
            _enemyKillRecord = new EnemyKillRecord();
            _actionRecord = new MissionActionRecord();
            _damageTaken = new MissionDamageTaken(0f);
            _movedDistance = new MissionMovedDistance(0f);
            _maxCombo = new MissionMaxCombo(0);
            _usedWeaponIds = new HashSet<string>(System.StringComparer.Ordinal);
            _endReason = MissionEndReason.None;
        }

        /// <summary> 経過時間を取得します。 </summary>
        public MissionElapsedTime ElapsedTime => _elapsedTime;
        /// <summary> 敵撃破記録を取得します。 </summary>
        public EnemyKillRecord EnemyKillRecord => _enemyKillRecord;
        /// <summary> プレイヤー行動の発動記録を取得します。 </summary>
        public MissionActionRecord ActionRecord => _actionRecord;
        /// <summary> 累計被ダメージを取得します。 </summary>
        public MissionDamageTaken DamageTaken => _damageTaken;
        /// <summary> プレイヤーが移動した距離の合計を取得します。 </summary>
        public MissionMovedDistance MovedDistance => _movedDistance;
        /// <summary> 使用した武器種類数を取得します。 </summary>
        public MissionWeaponVariety WeaponVariety => new(_usedWeaponIds.Count);
        /// <summary> 最大コンボ数を取得します。 </summary>
        public MissionMaxCombo MaxCombo => _maxCombo;
        /// <summary> コンボ数を取得します。 </summary>
        public ComboCount ComboCount => _comboCount;
        /// <summary> プレイヤーが死亡したかどうかを取得します。 </summary>
        public bool IsPlayerDead => _isPlayerDead;
        /// <summary> ミッションが終了したかどうかを取得します。 </summary>
        public bool IsFinished => _endReason != MissionEndReason.None;
        /// <summary> ミッションの終了理由を取得します。 </summary>
        public MissionEndReason EndReason => _endReason;
        /// <summary> 最終Waveまでのすべての敵を撃破したかどうかを取得します。 </summary>
        public bool HasClearedAllEnemyWaves => _hasClearedAllEnemyWaves;

        /// <summary>
        ///     すべての敵Waveの撃破完了を記録します。
        /// </summary>
        public void RecordAllEnemyWavesCleared()
        {
            _hasClearedAllEnemyWaves = true;
        }

        /// <summary>
        ///     経過時間を進めます。
        /// </summary>
        /// <param name="deltaTime">進める時間。</param>
        public void AdvanceTime(float deltaTime)
        {
            _elapsedTime = _elapsedTime.AdvanceTime(deltaTime);
        }

        /// <summary>
        ///     プレイヤー死亡フラグを立てます。
        /// </summary>
        public void MarkPlayerDead()
        {
            _isPlayerDead = true;
        }

        /// <summary>
        ///     プレイヤーが受けたダメージを記録します。
        /// </summary>
        /// <param name="damage"> 受けたダメージです。 </param>
        public void RecordDamageTaken(float damage)
        {
            _damageTaken = _damageTaken.Add(damage);
        }

        /// <summary>
        ///     プレイヤーが移動した距離を記録します。
        /// </summary>
        /// <param name="distance"> 移動した距離（m）です。 </param>
        public void RecordMovedDistance(float distance)
        {
            _movedDistance = _movedDistance.Add(distance);
        }

        /// <summary>
        ///     使用した武器を記録します。
        /// </summary>
        /// <param name="weaponId"> 武器を識別するIDです。 </param>
        public void RecordWeaponUse(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId))
            {
                return;
            }

            _usedWeaponIds.Add(weaponId.Trim());
        }

        /// <summary>
        ///     プレイヤー行動の発動を記録します。
        /// </summary>
        /// <param name="actionKind"> 発動した行動の種別です。 </param>
        public void RecordActionPerformed(MissionActionKind actionKind)
        {
            _actionRecord.RecordAction(actionKind);
        }

        /// <summary> 
        ///     現在コンボ数を1増やし、最大コンボを必要に応じて更新します。 
        /// </summary>
        public void IncrementCombo()
        {
            _comboCount = new ComboCount(_comboCount.Value + 1);
            if (_comboCount.Value > _maxCombo.Value)
            {
                _maxCombo = new MissionMaxCombo(_comboCount.Value);
            }
        }

        /// <summary> 
        ///     現在コンボ数を0にリセットします。 
        /// </summary>
        public void ResetCombo()
        {
            _comboCount = new ComboCount(0);
        }
        /// <summary>
        ///     ミッションを終了させます。
        /// </summary>
        /// <param name="reason">終了理由。</param>
        public void Finish(MissionEndReason reason)
        {
            if (reason == MissionEndReason.None)
            {
                Debug.LogWarning($"[{nameof(MissionProgress)}] Mission cannot be finished with None reason.");
                return;
            }
            _endReason = reason;
        }

        /// <summary> 目標シーケンスの現在のステップIndexを取得します。 </summary>
        public int ObjectiveStepIndex => _objectiveStepIndex;

        /// <summary>
        ///     目標シーケンスの現在ステップを次へ進めます。
        /// </summary>
        public void AdvanceObjectiveStep()
        {
            _objectiveStepIndex++;
        }

        /// <summary> 経過時間。 </summary>
        private MissionElapsedTime _elapsedTime;
        /// <summary> 敵撃破記録。 </summary>
        private readonly EnemyKillRecord _enemyKillRecord;
        /// <summary> プレイヤー行動の発動記録。 </summary>
        private readonly MissionActionRecord _actionRecord;
        private readonly HashSet<string> _usedWeaponIds;
        private MissionDamageTaken _damageTaken;
        /// <summary> 移動した距離の合計。 </summary>
        private MissionMovedDistance _movedDistance;
        private MissionMaxCombo _maxCombo;
        private ComboCount _comboCount;

        /// <summary> プレイヤー死亡フラグ。 </summary>
        private bool _isPlayerDead;
        /// <summary> 最終Waveまでの敵の撃破完了状態。 </summary>
        private bool _hasClearedAllEnemyWaves;
        /// <summary> 終了理由。 </summary>
        private MissionEndReason _endReason;
        /// <summary> 目標シーケンスの現在ステップIndex。 </summary>
        private int _objectiveStepIndex;
    }
}
