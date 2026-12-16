using KillChord.Runtime.Adaptor;
using KillChord.Runtime.Adaptor.InGame.Battle;
using KillChord.Runtime.Adaptor.InGame.Player;
using KillChord.Runtime.Application.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Character;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.SkillTree;
using KillChord.Runtime.View;
using KillChord.Runtime.View.InGame.Character;
using KillChord.Runtime.View.InGame.Player;
using KillChord.Runtime.View.InGame.Skill;
using System;
using System.Collections.Generic;
using KillChord.Runtime.View.InGame.Animation;

namespace KillChord.Runtime.Composition.InGame.Player
{
    /// <summary>
    ///     プレイヤーモジュールの公開物を保持するContainerです。
    /// </summary>
    public sealed class PlayerModuleContainer
    {
        /// <summary>
        ///     Containerを生成します。
        /// </summary>
        /// <param name="playerView"> プレイヤーViewです。 </param>
        /// <param name="playerEntity"> プレイヤーEntityです。 </param>
        /// <param name="playerStatusBonus"> プレイヤーステータスボーナスです。 </param>
        /// <param name="damageEffectView"> 被弾エフェクトViewです。 </param>
        /// <param name="playerAttackSignal"> 攻撃成立を表示側へ伝えるSignalです。 </param>
        /// <param name="justSlowMotionViewModel"> ジャスト成立時のアニメーションのスローモーションです。 </param>
        /// <param name="justDodgeJudge"> 攻撃範囲の外へ出た回避のジャスト判定です。 </param>
        /// <param name="equippedSkillIds"> Player側のテスト用装備スキルID一覧です。 </param>
        /// <param name="skillVisuals"> プレイヤーViewが持つスキル演出View一覧です。 </param>
        /// <param name="skillRecoveryBeatsRate"> スキルの攻撃硬直に掛ける倍率です。裏世界で攻撃硬直を変えたときだけ1以外になります。 </param>
        public PlayerModuleContainer(
            PlayerView playerView,
            CharacterEntity playerEntity,
            PlayerStatusBonus playerStatusBonus,
            ReusableParticleSystemView damageEffectView,
            IPlayerAttackSignal playerAttackSignal,
            JustSlowMotionViewModel justSlowMotionViewModel,
            JustDodgeJudge justDodgeJudge,
            IReadOnlyList<SkillId> equippedSkillIds,
            IReadOnlyList<SkillView> skillVisuals,
            float skillRecoveryBeatsRate = 1f)
        {
            PlayerView = playerView;
            PlayerEntity = playerEntity;
            PlayerStatusBonus = playerStatusBonus;
            DamageEffectView = damageEffectView;
            PlayerAttackSignal = playerAttackSignal;
            JustSlowMotionViewModel = justSlowMotionViewModel;
            JustDodgeJudge = justDodgeJudge;
            EquippedSkillIds = equippedSkillIds ?? Array.Empty<SkillId>();
            SkillVisuals = skillVisuals ?? Array.Empty<SkillView>();
            SkillRecoveryBeatsRate = skillRecoveryBeatsRate;
        }

        /// <summary> プレイヤーViewです。 </summary>
        public PlayerView PlayerView { get; }

        /// <summary> プレイヤーEntityです。 </summary>
        public CharacterEntity PlayerEntity { get; }

        /// <summary> キャラクター共通の被弾エフェクトViewです。 </summary>
        public ReusableParticleSystemView DamageEffectView { get; }

        /// <summary> プレイヤーステータスボーナスです。 </summary>
        public PlayerStatusBonus PlayerStatusBonus { get; }

        /// <summary> プレイヤー行動制限状態です。 </summary>
        public PlayerActionRestrictionState PlayerActionRestrictionState { get; private set; }

        /// <summary> プレイヤー攻撃Controllerです。 </summary>
        public PlayerAttackController PlayerAttackController { get; private set; }

        /// <summary> 攻撃成立を表示側へ伝えるSignalです。 </summary>
        public IPlayerAttackSignal PlayerAttackSignal { get; }

        /// <summary> ジャスト成立時のアニメーションのスローモーションです。敵のアニメーションも参照します。 </summary>
        public JustSlowMotionViewModel JustSlowMotionViewModel { get; }

        /// <summary> 攻撃範囲の外へ出た回避のジャスト判定です。敵と砲弾の攻撃が外れたときに使います。 </summary>
        public JustDodgeJudge JustDodgeJudge { get; }

        /// <summary> Player側のテスト用装備スキルID一覧です。改造画面のビルドがない場合の代替に使います。 </summary>
        public IReadOnlyList<SkillId> EquippedSkillIds { get; }

        /// <summary> プレイヤーViewが持つスキル演出View一覧です。 </summary>
        public IReadOnlyList<SkillView> SkillVisuals { get; }

        /// <summary> スキルの攻撃硬直に掛ける倍率です。裏世界で攻撃硬直を変えたときだけ1以外になります。 </summary>
        public float SkillRecoveryBeatsRate { get; }

        /// <summary> プレイヤー移動Controllerです。 </summary>
        public PlayerController PlayerController { get; private set; }

        /// <summary> プレイヤー入力の抑制状態です。 </summary>
        public PlayerInputSuppressionState InputSuppressionState { get; private set; }

        /// <summary>
        ///     他モジュールへ公開する攻撃Controllerを設定します。
        /// </summary>
        /// <param name="playerAttackController"> 公開する攻撃Controllerです。 </param>
        public void SetPlayerAttackController(PlayerAttackController playerAttackController)
        {
            PlayerAttackController = playerAttackController;
        }

        /// <summary>
        ///     他モジュールへ公開する移動Controllerを設定します。
        /// </summary>
        /// <param name="playerController"> 公開する移動Controllerです。 </param>
        public void SetPlayerController(PlayerController playerController)
        {
            PlayerController = playerController;
        }

        /// <summary>
        ///     他モジュールへ公開する入力抑制状態を設定します。
        /// </summary>
        /// <param name="inputSuppressionState"> 公開する入力抑制状態です。 </param>
        public void SetInputSuppressionState(PlayerInputSuppressionState inputSuppressionState)
        {
            InputSuppressionState = inputSuppressionState;
        }

        /// <summary>
        ///     プレイヤーの行動制限状態を設定する。
        /// </summary>
        public void SetActionRestrictionState(PlayerActionRestrictionState actionRestrictionState)
        {
            PlayerActionRestrictionState = actionRestrictionState;
        }
    }
}
