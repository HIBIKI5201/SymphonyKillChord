using KillChord.Runtime.Adaptor.OutGame.Skill;
using KillChord.Runtime.Adaptor.OutGame.SkillBuild;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.SkillBuild;
using KillChord.Runtime.Domain.Player;
using NUnit.Framework;
using System;

namespace KillChord.Tests.EditMode.Skill
{
    /// <summary>
    ///     改造画面のスキル一覧の並び順（解放済みを番号順、続けて未開放を番号順）を確認するテストです。
    /// </summary>
    public sealed class SkillBuildPresenterOrderTests
    {
        /// <summary>
        ///     表示名に番号が無く、登録順もばらばらでも、スキル番号順に並ぶことを確認します。
        /// </summary>
        [Test]
        public void Push_SortsBySkillNumber_UnlockedFirst()
        {
            SkillTemplate skill02 = CreateTemplate(id: 50, skillNumber: 2, displayName: "デミニッシュ・ブレイク");
            SkillTemplate skill01 = CreateTemplate(id: 90, skillNumber: 1, displayName: "スキル99");
            SkillTemplate skill13 = CreateTemplate(id: -70, skillNumber: 13, displayName: "スキル0");
            SkillTemplate skill04 = CreateTemplate(id: 10, skillNumber: 4, displayName: "レガート・イージス");
            RecordingViewModel viewModel = new();
            SkillBuildPresenter presenter = new(
                viewModel,
                new SkillDisplayTextFormatter(new SkillEffectDescriptionFormatter()),
                null);

            presenter.Push(
                Array.Empty<EquippedSkill>(),
                new[] { skill13, skill02 },
                new[] { skill02, skill01, skill13, skill04 },
                0,
                null);

            Assert.That(viewModel.SkillIds, Is.EqualTo(new[] { 50, -70, 90, 10 }));
        }

        /// <summary>
        ///     並び順の確認に使うスキルテンプレートを生成します。
        /// </summary>
        /// <param name="id"> スキルIDです。 </param>
        /// <param name="skillNumber"> スキル番号です。 </param>
        /// <param name="displayName"> 表示名です。 </param>
        /// <returns> スキルテンプレートです。 </returns>
        private static SkillTemplate CreateTemplate(int id, int skillNumber, string displayName)
        {
            return new SkillTemplate(
                new SkillId(id),
                new[] { BeatType.Four },
                new[] { SkillType.Attack },
                new SkillLevel(1),
                1,
                1,
                new SkillEffectSpec(SkillEffectType.Skill00, SkillTargetingType.None),
                null,
                null,
                string.Empty,
                displayName,
                string.Empty,
                string.Empty,
                null,
                SkillEffectDisplayMode.FullDescription,
                new AttackRecoveryBeats(0f),
                skillNumber: skillNumber);
        }

        /// <summary>
        ///     反映されたスキルIDの並びを記録するテスト用ViewModelです。
        /// </summary>
        private sealed class RecordingViewModel : ISkillBuildViewModelWriter
        {
            /// <summary> 最後に反映されたスキルIDの並びです。 </summary>
            public int[] SkillIds { get; private set; } = Array.Empty<int>();

            /// <inheritdoc/>
            public void Apply(in SkillBuildViewDTO dto)
            {
                SkillIds = new int[dto.Skills.Length];
                for (int i = 0; i < dto.Skills.Length; i++)
                {
                    SkillIds[i] = dto.Skills[i].SkillId;
                }
            }
        }
    }
}
