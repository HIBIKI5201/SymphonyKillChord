using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.StatusEffect;
using KillChord.Runtime.Utility.Diagnostics;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Application.InGame.StatusEffect
{
    /// <summary>
    ///     キャラクターへ付与された状態効果を管理するシステムの実装。
    /// </summary>
    public class StatusEffectSystem : IStatusEffectSystem
    {
        /// <inheritdoc />
        public void Add(IStatusEffect statusEffect)
        {
            if (statusEffect == null)
            {
                throw new ArgumentNullException(nameof(statusEffect));
            }

            // 別効果なら状態効果と時間を追加する
            if (statusEffect.ReapplyPolicy == StatusEffectReapplyPolicy.Stack)
            {
                _statusEffects.Add(new StatusEffectRuntimeEntity(statusEffect));
                DevLog.Log($"{statusEffect.Id}を重複で付与" +
                          $"{statusEffect.ReapplyPolicy}で処理" +
                          $"{statusEffect.Duration.Seconds}秒の継続時間");
                return;
            }

            // 同じ効果が存在する場合は、再付与ポリシーに従って処理する。
            int index = FindEffectIndex(statusEffect.Id);
            if (index < 0)
            {
                _statusEffects.Add(new StatusEffectRuntimeEntity(statusEffect));
                DevLog.Log($"{statusEffect.Id}を新規で付与" +
                          $"{statusEffect.ReapplyPolicy}で処理" +
                          $"{statusEffect.Duration.Seconds}秒の継続時間");
                return;
            }

            StatusEffectRuntimeEntity runtime = _statusEffects[index];
            float beforeDuration = runtime.RemainingSeconds;

            // 状態効果がIAccumulatingStatusEffectを実装している場合、再付与ポリシーに従って状態効果を累積する。
            if (runtime.Effect is IAccumulatingStatusEffect accumulatingStatusEffect &&
                statusEffect.ReapplyPolicy != StatusEffectReapplyPolicy.Replace &&
                statusEffect.ReapplyPolicy != StatusEffectReapplyPolicy.Ignore)
            {
                accumulatingStatusEffect.Accumulate(statusEffect);
            }

            // 再付与ポリシーに従って処理する。
            switch (statusEffect.ReapplyPolicy)
            {
                case StatusEffectReapplyPolicy.ExtendDuration:
                    runtime.ExtendDuration(statusEffect.Duration);
                    break;

                case StatusEffectReapplyPolicy.RefreshDuration:
                    runtime.RefreshDuration(statusEffect.Duration);
                    break;

                case StatusEffectReapplyPolicy.Replace:
                    runtime.Replace(statusEffect);
                    break;

                case StatusEffectReapplyPolicy.Ignore:
                    DevLog.Log($"{statusEffect.Id}の再付与を無視" +
                              $"Until removed {beforeDuration}");
                    return;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(statusEffect),
                        statusEffect.ReapplyPolicy,
                        "未対応の状態再付与ルールです。");
            }

            float afterDuration = runtime.RemainingSeconds;
            DevLog.Log($"{statusEffect.Id}の再付与を処理" +
                      $"Before: {beforeDuration}, After: {afterDuration}");
        }

        /// <inheritdoc />
        public void Remove(IStatusEffect statusEffect)
        {
            if (statusEffect == null)
            {
                return;
            }

            for (int i = _statusEffects.Count - 1; i >= 0; i--)
            {
                // 参照が同じかどうかを確認するためにReferenceEqualsを使用して、
                // 同じインスタンスの状態効果のみを削除する
                if (!ReferenceEquals(_statusEffects[i].Effect, statusEffect))
                {
                    continue;
                }

                _statusEffects.RemoveAt(i);
                return;
            }
        }

        /// <inheritdoc />
        public void Clear()
        {
            _statusEffects.Clear();
        }

        /// <inheritdoc />
        public void Tick(float deltaTime)
        {
            List<IStatusEffectExpiredHandler> expiredHandlers = null;

            for (int i = _statusEffects.Count - 1; i >= 0; i--)
            {
                StatusEffectRuntimeEntity runtime = _statusEffects[i];
                runtime.Advance(deltaTime);
                if (!runtime.IsExpired)
                {
                    continue;
                }

                DevLog.Log($"{runtime.Effect.Id}の状態効果が期限切れのため削除されました。");

                if (runtime.Effect is IStatusEffectExpiredHandler handler)
                {
                    expiredHandlers ??= new List<IStatusEffectExpiredHandler>();
                    expiredHandlers.Add(handler);
                }

                _statusEffects.RemoveAt(i);
            }

            if (expiredHandlers == null)
            {
                return;
            }

            // 通知先がこのシステムを参照しても一覧が崩れないよう、削除を終えてから通知する。
            for (int i = 0; i < expiredHandlers.Count; i++)
            {
                expiredHandlers[i].OnExpired();
            }
        }

        /// <inheritdoc />
        public AttackResult ApplyIncomingDamageModifiers(
            IAttacker attacker,
            IDefender defender,
            AttackResult attackResult)
        {
            AttackResult modifiedResult = attackResult;

            // 状態効果のリストをループして、各実装しているかどうかを確認する
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (_statusEffects[i].IsExpired || _statusEffects[i].Effect is not IIncomingDamageModifier modifier)
                {
                    continue;
                }

                // 実装している場合,メソッドを呼び出してダメージを修正する
                modifiedResult = modifier.ModifyIncomingDamage(attacker, defender, modifiedResult);
            }

            return modifiedResult;
        }

        /// <inheritdoc />
        public AttackResult ApplyOutgoingDamageModifiers(
            IAttacker attacker,
            IDefender defender,
            AttackResult attackResult)
        {
            AttackResult modifiedResult = attackResult;

            // incomingと同様に、状態効果のリストをループして、各実装しているかどうかを確認する
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (_statusEffects[i].IsExpired || _statusEffects[i].Effect is not IOutgoingDamageModifier modifier)
                {
                    continue;
                }

                modifiedResult = modifier.ModifyOutgoingDamage(attacker, defender, modifiedResult);
            }

            return modifiedResult;
        }

        /// <summary>
        ///     Idが同じ、期限の切れていない状態効果をリストから検索し、インデックスを返す。
        ///     見つからない場合は-1を返す。
        /// </summary>
        /// <param name="id"> 検索する状態効果のID。 </param>
        /// <returns> 状態効果のインデックス、見つからない場合は-1。 </returns>
        private int FindEffectIndex(StatusEffectId id)
        {
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (!_statusEffects[i].IsExpired && _statusEffects[i].Effect.Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <inheritdoc />
        public void NotifyDamageDealt(in DamageDealtContext context)
        {
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (!_statusEffects[i].IsExpired && _statusEffects[i].Effect is IDamageDealtHandler handler)
                {
                    handler.OnDamageDealt(context);
                }
            }
        }

        /// <inheritdoc />
        public void NotifyDamageTaken(in DamageTakenContext context)
        {
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (!_statusEffects[i].IsExpired && _statusEffects[i].Effect is IDamageTakenHandler handler)
                {
                    handler.OnDamageTaken(context);
                }
            }

            RemoveConsumedEffects();
        }

        /// <inheritdoc />
        public bool TryGet(StatusEffectId id, out IStatusEffect statusEffect)
        {
            int index = FindEffectIndex(id);
            if (index >= 0)
            {
                statusEffect = _statusEffects[index].Effect;
                return true;
            }

            statusEffect = null;
            return false;
        }

        /// <inheritdoc />
        public float ApplyCriticalDamageMultiplierModifiers(
            IAttacker attacker, IDefender defender, float criticalDamageMultiplier)
        {
            float modifiedMultiplier = criticalDamageMultiplier;

            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (!_statusEffects[i].IsExpired && _statusEffects[i].Effect is ICriticalDamageMultiplierModifier modifier)
                {
                    modifiedMultiplier = modifier.ModifyCriticalDamageMultiplier(attacker, defender, modifiedMultiplier);
                }
            }

            return modifiedMultiplier;
        }

        /// <inheritdoc />
        public CriticalChance ApplyCriticalChanceModifiers(
            IAttacker attacker, IDefender defender, CriticalChance criticalChance)
        {
            CriticalChance modifiedChance = criticalChance;

            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (!_statusEffects[i].IsExpired && _statusEffects[i].Effect is ICriticalChanceModifier modifier)
                {
                    modifiedChance = modifier.ModifyCriticalChance(attacker, defender, modifiedChance);
                }
            }

            return modifiedChance;
        }

        /// <inheritdoc />
        public Damage ApplyAttackPowerModifiers(IAttacker attacker, IDefender defender, Damage attackPower)
        {
            Damage modifiedPower = attackPower;

            for (int i = 0; i < _statusEffects.Count; i++)
            {
                if (!_statusEffects[i].IsExpired && _statusEffects[i].Effect is IAttackPowerModifier modifier)
                {
                    modifiedPower = modifier.ModifyAttackPower(attacker, defender, modifiedPower);
                }
            }
            return modifiedPower;
        }

        private readonly List<StatusEffectRuntimeEntity> _statusEffects = new();

        /// <summary>
        ///     消費された状態効果を削除する。
        /// </summary>
        private void RemoveConsumedEffects()
        {
            for (int i = _statusEffects.Count - 1; i >= 0; i--)
            {
                if (_statusEffects[i].Effect is IConsumableStatusEffect consumable && consumable.IsConsumed)
                {
                    DevLog.Log($"{_statusEffects[i].Effect.Id}の状態効果が消費されたため削除されました。");
                    _statusEffects.RemoveAt(i);
                }
            }
        }
    }
}
