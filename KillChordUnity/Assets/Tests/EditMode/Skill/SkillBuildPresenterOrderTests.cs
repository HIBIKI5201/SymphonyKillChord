using KillChord.Runtime.Adaptor.OutGame.Skill;
using KillChord.Runtime.Adaptor.OutGame.SkillBuild;
using KillChord.Runtime.Adaptor.Persistent.Localization;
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
    ///     改造画面のスキル一覧の並び順（解放済みを番号順、続けて未開放を番号順）と、言語を切り替えた後の文を確認するテストです。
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
        ///     言語を切り替えた後にもう一度表示すると、前の言語のスキル名や説明が残らないことを確認します。
        /// </summary>
        [Test]
        public void Push_AfterLanguageChanged_UsesNewLanguage()
        {
            SkillTemplate skill = CreateTemplate(id: 1, skillNumber: 1, displayName: "名前", skillDetail: "説明");
            PrefixMasterTextProvider masterTextProvider = new() { Prefix = "ja:" };
            RecordingViewModel viewModel = new();
            SkillBuildPresenter presenter = new(
                viewModel,
                new SkillDisplayTextFormatter(
                    new SkillEffectDescriptionFormatter(), masterTextProvider: masterTextProvider),
                null);

            presenter.Push(Array.Empty<EquippedSkill>(), new[] { skill }, new[] { skill }, 0, null);
            Assert.That(viewModel.FirstSkillName, Is.EqualTo("ja:名前"));
            Assert.That(viewModel.FirstSkillDescription, Does.Contain("ja:説明"));

            masterTextProvider.Prefix = "en:";
            presenter.Push(Array.Empty<EquippedSkill>(), new[] { skill }, new[] { skill }, 0, null);
            Assert.That(viewModel.FirstSkillName, Is.EqualTo("en:名前"));
            Assert.That(viewModel.FirstSkillDescription, Does.Contain("en:説明"));
        }

        /// <summary>
        ///     確認に使うスキルテンプレートを生成します。
        /// </summary>
        /// <param name="id"> スキルIDです。 </param>
        /// <param name="skillNumber"> スキル番号です。 </param>
        /// <param name="displayName"> 表示名です。 </param>
        /// <param name="skillDetail"> スキルの説明です。 </param>
        /// <returns> スキルテンプレートです。 </returns>
        private static SkillTemplate CreateTemplate(
            int id, int skillNumber, string displayName, string skillDetail = "")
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
                skillDetail,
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

            /// <summary> 最後に反映された先頭のスキルの名前です。 </summary>
            public string FirstSkillName { get; private set; }

            /// <summary> 最後に反映された先頭のスキルの説明です。 </summary>
            public string FirstSkillDescription { get; private set; }

            /// <inheritdoc/>
            public void Apply(in SkillBuildViewDTO dto)
            {
                FirstSkillName = dto.Skills[0].DisplayName;
                FirstSkillDescription = dto.Skills[0].EffectDescription;
                SkillIds = new int[dto.Skills.Length];
                for (int i = 0; i < dto.Skills.Length; i++)
                {
                    SkillIds[i] = dto.Skills[i].SkillId;
                }
            }
        }

        /// <summary>
        ///     選択中の言語の代わりに、文の前へ印を付けて返すテスト用Providerです。
        /// </summary>
        private sealed class PrefixMasterTextProvider : IMasterTextProvider
        {
            /// <summary> 文の前へ付ける印です。 </summary>
            public string Prefix { get; set; }

            /// <inheritdoc/>
            public string GetText(string source)
            {
                return Prefix + source;
            }
        }
    }
}
