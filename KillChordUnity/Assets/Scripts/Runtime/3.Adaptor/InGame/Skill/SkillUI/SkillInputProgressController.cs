using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Skill.SkillUI
{
    /// <summary>
    ///     スキル入力の進捗を管理するコントローラクラス。
    /// </summary>
    public class SkillInputProgressController
    {
        /// <summary>
        ///     コントローラーを初期化します。
        /// </summary>
        /// <param name="state"> 入力進捗状態です。 </param>
        /// <param name="presenter"> 入力進捗Presenterです。 </param>
        /// <param name="justBonus"> 表示に使うJustボーナスの設定です。Justボーナスを使わない場合はnullです。 </param>
        /// <param name="patternLength"> コマンドの拍の数です。Justボーナスの効果の割合を求めるのに使います。 </param>
        public SkillInputProgressController(
            SkillInputProgressState state,
            SkillInputProgressPresenter presenter,
            SkillJustBonus justBonus = null,
            int patternLength = 0)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            _justBonus = justBonus;
            _patternLength = patternLength;
        }

        /// <summary>
        ///     入力されたビートに基づいて、スキルの入力進捗を更新する。
        /// </summary>
        /// <param name="now"> 現在時刻です。 </param>
        /// <param name="skillReadyTimestamp"> スキル再使用可能時刻です。 </param>
        /// <param name="inputBeatType"> 入力ビートです。 </param>
        /// <param name="isJust"> Justで入力した場合はtrueです。 </param>
        public void UpdateProgress(float now, float skillReadyTimestamp, BeatType inputBeatType, bool isJust = false)
        {
            _state.CheckInputBeatType(inputBeatType, isJust);
            _presenter.UpdateRow(new SkillInputProgressUpdateDTO(
                _state.CurrentMachedCount, now, skillReadyTimestamp, false, _state.JustStepMask, CalculateCurrentEffectRate()));
        }

        /// <summary>
        ///     スキルを発動した場合の更新処理。
        /// </summary>
        /// <param name="now"> 現在時刻です。 </param>
        /// <param name="skillReadyTimestamp"> スキル再使用可能時刻です。 </param>
        /// <param name="justStepMask"> 発動したコマンドのうち、Justで入力した拍のビットです。 </param>
        /// <param name="justBonusEffectRate"> 発動したスキルのJustボーナスの効果の割合です。使わない場合は負の値です。 </param>
        public void SkillTriggered(
            float now,
            float skillReadyTimestamp,
            int justStepMask = 0,
            float justBonusEffectRate = SkillInputProgressUpdateDTO.NO_JUST_BONUS)
        {
            _state.ResetProgress();
            _presenter.UpdateRow(new SkillInputProgressUpdateDTO(
                _state.CurrentMachedCount, now, skillReadyTimestamp, true, justStepMask, justBonusEffectRate));
        }

        /// <summary>
        ///     入力進捗をリセットします。
        /// </summary>
        /// <param name="now"> 現在時刻です。 </param>
        /// <param name="skillReadyTimestamp"> スキル再使用可能時刻です。 </param>
        public void ResetProgress(float now, float skillReadyTimestamp)
        {
            _state.ResetProgress();
            _presenter.UpdateRow(new SkillInputProgressUpdateDTO(
                _state.CurrentMachedCount, now, skillReadyTimestamp, false, 0, CalculateCurrentEffectRate()));
        }

        private readonly SkillInputProgressState _state;
        private readonly SkillInputProgressPresenter _presenter;
        private readonly SkillJustBonus _justBonus;
        private readonly int _patternLength;

        /// <summary>
        ///     今までにJustで入力した数から、今の時点で確定しているJustボーナスの効果の割合を求めます。
        /// </summary>
        /// <returns> 効果の割合です。Justボーナスを使わない場合は負の値です。 </returns>
        private float CalculateCurrentEffectRate()
        {
            if (_justBonus == null || _patternLength <= 0)
            {
                return SkillInputProgressUpdateDTO.NO_JUST_BONUS;
            }

            return _justBonus.CalculateEffectRate(_state.JustCount, _patternLength);
        }
    }
}
