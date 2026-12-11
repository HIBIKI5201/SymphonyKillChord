using KillChord.Runtime.Application.OutGame.SkillBuild;
using KillChord.Runtime.Domain.InGame.Battle;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.OutGame.SkillBuild;
using KillChord.Runtime.Domain.Player;
using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Skill
{
    /// <summary>
    ///     スキルのレベルアップの判定（上限・コスト・改造Pの残量）がユースケースで行われることを検証します。
    /// </summary>
    public sealed class SkillBuildUseCaseLevelUpTests
    {
        /// <summary>
        ///     改造Pが足りるときはレベルを1上げ、コスト分を引いた残りを保存することを確認します。
        /// </summary>
        [Test]
        public async Task LevelUpSkillAsync_EnoughPoint_SavesNextLevelAndRemainingPoint()
        {
            FakeSkillBuildRepository repository = new(level: 1, point: 5);
            SkillBuildUseCase useCase = new(new SkillBuildDefinition(), repository);

            bool result = await useCase.LevelUpSkillAsync(CreateTemplate());

            Assert.That(result, Is.True);
            Assert.That(repository.SavedLevel, Is.EqualTo(2));
            Assert.That(repository.SavedPoint, Is.EqualTo(3));
        }

        /// <summary>
        ///     改造Pが足りないときは保存しないことを確認します。
        /// </summary>
        [Test]
        public async Task LevelUpSkillAsync_NotEnoughPoint_DoesNotSave()
        {
            FakeSkillBuildRepository repository = new(level: 1, point: 1);
            SkillBuildUseCase useCase = new(new SkillBuildDefinition(), repository);

            bool result = await useCase.LevelUpSkillAsync(CreateTemplate());

            Assert.That(result, Is.False);
            Assert.That(repository.SaveCount, Is.Zero);
        }

        /// <summary>
        ///     レベル上限に達しているときは保存しないことを確認します。
        /// </summary>
        [Test]
        public async Task LevelUpSkillAsync_AtMaxLevel_DoesNotSave()
        {
            FakeSkillBuildRepository repository = new(level: 3, point: 99);
            SkillBuildUseCase useCase = new(new SkillBuildDefinition(), repository);

            bool result = await useCase.LevelUpSkillAsync(CreateTemplate());

            Assert.That(result, Is.False);
            Assert.That(repository.SaveCount, Is.Zero);
        }

        /// <summary>
        ///     基準レベル1・コスト2,3（上限3）のスキルテンプレートを生成します。
        /// </summary>
        /// <returns> スキルテンプレートです。 </returns>
        private static SkillTemplate CreateTemplate()
        {
            return new SkillTemplate(
                new SkillId(10),
                new[] { BeatType.Four },
                new[] { SkillType.Attack },
                new SkillLevel(1),
                1,
                1,
                new SkillEffectSpec(SkillEffectType.Skill00, SkillTargetingType.None),
                null,
                new[] { 2, 3 },
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                null,
                SkillEffectDisplayMode.FullDescription,
                new AttackRecoveryBeats(0f));
        }

        /// <summary>
        ///     レベルと改造Pをメモリ上で保持するテスト用リポジトリです。
        /// </summary>
        private sealed class FakeSkillBuildRepository : ISkillBuildRepository
        {
            public FakeSkillBuildRepository(int level, int point)
            {
                _level = level;
                _point = point;
            }

            /// <summary> 最後に保存したレベルです。 </summary>
            public int SavedLevel { get; private set; }

            /// <summary> 最後に保存した改造Pです。 </summary>
            public int SavedPoint { get; private set; }

            /// <summary> 保存した回数です。 </summary>
            public int SaveCount { get; private set; }

            public ValueTask<IReadOnlyList<EquippedSkill>> LoadSkillBuild()
            {
                return new ValueTask<IReadOnlyList<EquippedSkill>>(System.Array.Empty<EquippedSkill>());
            }

            public ValueTask<IReadOnlyList<EquippedSkill>> GetEquippedSkills()
            {
                return LoadSkillBuild();
            }

            public Task SaveSkillBuildAsync(IReadOnlyList<EquippedSkill> equippedSkills)
            {
                return Task.CompletedTask;
            }

            public ValueTask<IReadOnlyDictionary<int, int>> GetSkillLevelsAsync()
            {
                return new ValueTask<IReadOnlyDictionary<int, int>>(new Dictionary<int, int>());
            }

            public ValueTask<int> GetSkillLevelAsync(int skillId, int baseLevel)
            {
                return new ValueTask<int>(_level);
            }

            public ValueTask<int> GetSkillLevelupPointAsync()
            {
                return new ValueTask<int>(_point);
            }

            public Task SaveSkillLevelAsync(int skillId, int level, int remainingSkillLevelupPoint)
            {
                SavedLevel = level;
                SavedPoint = remainingSkillLevelupPoint;
                SaveCount++;
                return Task.CompletedTask;
            }

            private readonly int _level;
            private readonly int _point;
        }
    }
}
