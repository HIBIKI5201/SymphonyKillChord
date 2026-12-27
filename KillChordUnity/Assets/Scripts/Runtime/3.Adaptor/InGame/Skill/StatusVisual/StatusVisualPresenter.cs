using KillChord.Runtime.Adaptor.InGame.Target;
using KillChord.Runtime.Application.InGame.Buff;
using KillChord.Runtime.Application.InGame.SkillEffect;
using KillChord.Runtime.Application.InGame.StatusEffect;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using KillChord.Runtime.Utility.Persistent;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     プレイヤーのバリアと、プレイヤー・敵に付いている状態効果を見て、続いている間の表示を出し入れするPresenter。
    ///     状態効果は期限切れを通知しないため、毎フレーム状態を確かめて、変わったものだけを反映する。
    /// </summary>
    public sealed class StatusVisualPresenter : IDisposable
    {
        /// <summary>
        ///     表示対象と反映先を指定して生成し、バリアの吸収を購読する。
        /// </summary>
        /// <param name="player"> プレイヤーのエンティティ。 </param>
        /// <param name="getPlayerPosition"> プレイヤーの現在位置（足元）を返す関数。 </param>
        /// <param name="targetSystemViewModel"> 敵の一覧と位置の取得元。 </param>
        /// <param name="targetEntityRegistry"> 敵のエンティティの取得元。 </param>
        /// <param name="spawner"> 表示の反映先。 </param>
        public StatusVisualPresenter(
            CharacterEntity player,
            Func<Vector3> getPlayerPosition,
            ITargetSystemViewModel targetSystemViewModel,
            TargetEntityRegistry targetEntityRegistry,
            IStatusVisualSpawner spawner)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _getPlayerPosition = getPlayerPosition ?? throw new ArgumentNullException(nameof(getPlayerPosition));
            _targetSystemViewModel = targetSystemViewModel
                ?? throw new ArgumentNullException(nameof(targetSystemViewModel));
            _targetEntityRegistry = targetEntityRegistry
                ?? throw new ArgumentNullException(nameof(targetEntityRegistry));
            _spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));

            EventBus<EOnBarrierAbsorbed>.Register(HandleBarrierAbsorbed);
        }

        /// <summary>
        ///     現在の状態を確かめ、表示へ反映する。
        /// </summary>
        public void Tick()
        {
            _seenOwnerIds.Clear();

            // 一度だけの表示も追従させるため、プレイヤーの位置は続く表示の有無によらず伝える。
            Vector3 playerPosition = _getPlayerPosition();
            Apply(_player.Id, CollectPlayerVisuals(), playerPosition);
            _spawner.MoveOwner(_player.Id, playerPosition);

            _targetSystemViewModel.CopyRegisteredTargetsTo(_targets);
            for (int i = 0; i < _targets.Count; i++)
            {
                ApplyEnemy(_targets[i]);
            }

            HideMissingOwners();
        }

        /// <summary>
        ///     購読を解除し、全ての表示を消す。
        /// </summary>
        public void Dispose()
        {
            EventBus<EOnBarrierAbsorbed>.Unregister(HandleBarrierAbsorbed);
            _visibleFlags.Clear();
            _spawner.Clear();
        }

        /// <summary> プレイヤーに付く状態効果と表示の対応。 </summary>
        private readonly StatusVisualEntry[] _playerEntries =
        {
            new(LifeStealBuff.EffectId, StatusVisualType.LifeSteal),
            new(AttackPowerIncreaseBuff.EffectId, StatusVisualType.AttackPowerIncrease),
            new(CriticalDamageFieldBuff.EffectId, StatusVisualType.CriticalField),
            new(HitCountDamageReductionBuff.EffectId, StatusVisualType.DamageReduction),
        };

        /// <summary> 敵に付く状態効果と表示の対応。 </summary>
        private readonly StatusVisualEntry[] _enemyEntries =
        {
            new(DamageTakenIncreaseDebuff.EffectId, StatusVisualType.DamageTakenIncrease),
            new(AttackPowerReductionDebuff.EffectId, StatusVisualType.AttackPowerReduction),
            new(InfectionOnHitEffect.InfectionEffectId, StatusVisualType.Infection),
        };

        private readonly CharacterEntity _player;
        private readonly Func<Vector3> _getPlayerPosition;
        private readonly ITargetSystemViewModel _targetSystemViewModel;
        private readonly TargetEntityRegistry _targetEntityRegistry;
        private readonly IStatusVisualSpawner _spawner;
        private readonly List<ITargetableViewModel> _targets = new();
        private readonly Dictionary<Guid, int> _visibleFlags = new();
        private readonly HashSet<Guid> _seenOwnerIds = new();
        private readonly List<Guid> _missingOwnerIds = new();

        /// <summary>
        ///     プレイヤーのバリアが攻撃を防いだとき、攻撃を受けた方向へ防御の表示を出す。
        ///     バリアが残っていなければ、無くなったときの表示も出す。
        /// </summary>
        /// <param name="eventData"> バリアの吸収の内容。 </param>
        private void HandleBarrierAbsorbed(EOnBarrierAbsorbed eventData)
        {
            if (eventData.DefenderId != _player.Id)
            {
                return;
            }

            Vector3 playerPosition = _getPlayerPosition();
            if (TryGetDirectionToTarget(eventData.AttackerId, playerPosition, out Vector3 direction))
            {
                _spawner.PlayOnce(_player.Id, StatusVisualType.BarrierGuard, playerPosition, direction);
            }

            if (_player.CurrentBarrier <= 0f)
            {
                _spawner.PlayOnce(_player.Id, StatusVisualType.BarrierBreak, playerPosition, Vector3.zero);
            }
        }

        /// <summary>
        ///     プレイヤーから見た攻撃者の水平方向を求める。
        /// </summary>
        /// <param name="attackerId"> 攻撃者のID。 </param>
        /// <param name="playerPosition"> プレイヤーの現在位置。 </param>
        /// <param name="direction"> 攻撃者への水平方向。 </param>
        /// <returns> 攻撃者の位置が分かり、方向を決められた場合はtrue。 </returns>
        private bool TryGetDirectionToTarget(Guid attackerId, Vector3 playerPosition, out Vector3 direction)
        {
            _targetSystemViewModel.CopyRegisteredTargetsTo(_targets);
            for (int i = 0; i < _targets.Count; i++)
            {
                ITargetableViewModel target = _targets[i];
                if (target == null || !target.IsAlive || target.TargetId != attackerId)
                {
                    continue;
                }

                direction = target.Position - playerPosition;
                direction.y = 0f;
                direction.Normalize();
                return direction != Vector3.zero;
            }

            direction = Vector3.zero;
            return false;
        }

        /// <summary>
        ///     プレイヤーに今出すべき表示を集める。
        /// </summary>
        /// <returns> 表示の種類をビットで表した値。 </returns>
        private int CollectPlayerVisuals()
        {
            if (_player.IsDead)
            {
                return 0;
            }

            int flags = 0;

            // バリアの時間切れは効果の確認時に処理されるため、先に効果を確かめてからバリア量を見る。
            _player.StatusEffectSystem.TryGet(BarrierGainBuff.EffectId, out _);
            if (_player.CurrentBarrier > 0f)
            {
                flags |= ToFlag(StatusVisualType.Barrier);
            }

            return flags | CollectEffects(_player, _playerEntries);
        }

        /// <summary>
        ///     敵1体の状態を表示へ反映する。
        /// </summary>
        /// <param name="target"> 対象の敵。 </param>
        private void ApplyEnemy(ITargetableViewModel target)
        {
            if (target == null
                || !target.IsAlive
                || !_targetEntityRegistry.TryGetEntity(target.TargetId, out CharacterEntity entity)
                || entity.IsDead)
            {
                return;
            }

            int flags = CollectEffects(entity, _enemyEntries);
            Vector3 position = ResolveFootPosition(target);
            Apply(target.TargetId, flags, position);
            if (flags != 0)
            {
                _spawner.MoveOwner(target.TargetId, position);
            }
        }

        /// <summary>
        ///     敵の足元の位置を求める。敵の現在位置は体の中心を指すため、高さだけ表示範囲の下端に合わせる。
        /// </summary>
        /// <param name="target"> 対象の敵。 </param>
        /// <returns> 足元の位置。表示範囲を持たない対象では現在位置。 </returns>
        private static Vector3 ResolveFootPosition(ITargetableViewModel target)
        {
            Vector3 position = target.Position;
            if (target is ITargetBoundsViewModel boundsViewModel)
            {
                position.y = boundsViewModel.WorldBounds.min.y;
            }

            return position;
        }

        /// <summary>
        ///     付いている状態効果に対応する表示を集める。
        /// </summary>
        /// <param name="entity"> 対象のキャラクター。 </param>
        /// <param name="entries"> 状態効果と表示の対応。 </param>
        /// <returns> 表示の種類をビットで表した値。 </returns>
        private static int CollectEffects(CharacterEntity entity, StatusVisualEntry[] entries)
        {
            int flags = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entity.StatusEffectSystem.TryGet(entries[i].EffectId, out _))
                {
                    flags |= ToFlag(entries[i].Type);
                }
            }

            return flags;
        }

        /// <summary>
        ///     前回との差分だけ、表示を出し入れする。
        /// </summary>
        /// <param name="ownerId"> 対象のキャラクターのID。 </param>
        /// <param name="nextFlags"> 今出すべき表示。 </param>
        /// <param name="position"> 対象の現在位置。 </param>
        private void Apply(Guid ownerId, int nextFlags, Vector3 position)
        {
            _seenOwnerIds.Add(ownerId);
            _visibleFlags.TryGetValue(ownerId, out int previousFlags);
            int changedFlags = previousFlags ^ nextFlags;
            if (changedFlags == 0)
            {
                return;
            }

            for (int i = 0; changedFlags >> i != 0; i++)
            {
                int flag = 1 << i;
                if ((changedFlags & flag) == 0)
                {
                    continue;
                }

                if ((nextFlags & flag) != 0)
                {
                    _spawner.Show(ownerId, (StatusVisualType)i, position);
                }
                else
                {
                    _spawner.Hide(ownerId, (StatusVisualType)i);
                }
            }

            if (nextFlags == 0)
            {
                _visibleFlags.Remove(ownerId);
                return;
            }

            _visibleFlags[ownerId] = nextFlags;
        }

        /// <summary>
        ///     倒されたり登録を外れたりした敵の表示を消す。
        /// </summary>
        private void HideMissingOwners()
        {
            // 列挙中に辞書を書き換えないよう、対象を集めてから消す。
            _missingOwnerIds.Clear();
            foreach (KeyValuePair<Guid, int> pair in _visibleFlags)
            {
                if (!_seenOwnerIds.Contains(pair.Key))
                {
                    _missingOwnerIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < _missingOwnerIds.Count; i++)
            {
                Apply(_missingOwnerIds[i], 0, Vector3.zero);
            }
        }

        /// <summary>
        ///     表示の種類をビットへ変換する。
        /// </summary>
        /// <param name="type"> 表示の種類。 </param>
        /// <returns> 種類に対応するビット。 </returns>
        private static int ToFlag(StatusVisualType type)
        {
            return 1 << (int)type;
        }

        /// <summary>
        ///     状態効果と表示の対応1件。
        /// </summary>
        private readonly struct StatusVisualEntry
        {
            /// <summary>
            ///     状態効果のIDと表示の種類を指定して生成する。
            /// </summary>
            /// <param name="effectId"> 状態効果のID。 </param>
            /// <param name="type"> 表示の種類。 </param>
            public StatusVisualEntry(StatusEffectId effectId, StatusVisualType type)
            {
                EffectId = effectId;
                Type = type;
            }

            /// <summary> 状態効果のID。 </summary>
            public StatusEffectId EffectId { get; }

            /// <summary> 表示の種類。 </summary>
            public StatusVisualType Type { get; }
        }
    }
}
