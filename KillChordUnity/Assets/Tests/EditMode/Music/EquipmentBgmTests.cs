using KillChord.Runtime.Application.InGame.Music;
using KillChord.Runtime.Domain.InGame.Music;
using NUnit.Framework;
using System.Collections.Generic;

namespace KillChord.Tests.EditMode.Music
{
    /// <summary>
    ///     装備したスキルに合わせたBGMの並びと、切り替えの時期を検証します。
    /// </summary>
    public sealed class EquipmentBgmTests
    {
        /// <summary>
        ///     装備の数ごとに、仕様どおりの順番で並べることを確認します。
        /// </summary>
        /// <param name="skillIds"> 装備しているスキルです。 </param>
        /// <param name="expected"> 期待する並びです。 </param>
        [TestCase(new[] { 1 }, "原曲,S1")]
        [TestCase(new[] { 1, 2 }, "原曲,S1,原曲,S2")]
        [TestCase(new[] { 1, 2, 3 }, "原曲,S1,S2,S3")]
        public void CreateSequence_OrdersByEquippedCount(int[] skillIds, string expected)
        {
            BgmSelectorSequence sequence = CreateTable().CreateSequence(skillIds, out IReadOnlyList<int> unmapped);

            Assert.That(JoinLabels(sequence), Is.EqualTo(expected));
            Assert.That(unmapped, Is.Empty);
        }

        /// <summary>
        ///     フレーズの無いスキルは外し、残った数で並べることを確認します。
        /// </summary>
        [Test]
        public void CreateSequence_ExcludesUnmappedSkills()
        {
            BgmSelectorSequence sequence = CreateTable().CreateSequence(
                new[] { 1, 99, 3 }, out IReadOnlyList<int> unmapped);

            Assert.That(JoinLabels(sequence), Is.EqualTo("原曲,S1,原曲,S3"));
            Assert.That(unmapped, Is.EqualTo(new[] { 99 }));
        }

        /// <summary>
        ///     切り替えるスキルが無いときは、並びを作らず原曲のままにすることを確認します。
        /// </summary>
        /// <param name="skillIds"> 装備しているスキルです。 </param>
        [TestCase(null)]
        [TestCase(new int[0])]
        [TestCase(new[] { 99 })]
        public void CreateSequence_WithoutMappedSkill_HasNoLabels(int[] skillIds)
        {
            EquipmentBgmService service = new(CreateTable().CreateSequence(skillIds, out _), MEASURES_PER_DIVISION);

            Assert.That(service.HasSequence, Is.False);
            Assert.That(service.TryResolveLabel(0, out string label), Is.False);
            Assert.That(label, Is.Empty);
        }

        /// <summary>
        ///     4小節ごとに1回だけ切り替え、最後まで流したら最初に戻ることを確認します。
        /// </summary>
        [Test]
        public void TryResolveLabel_ChangesEveryDivisionAndLoops()
        {
            EquipmentBgmService service = new(
                CreateTable().CreateSequence(new[] { 1, 2 }, out _), MEASURES_PER_DIVISION);
            List<string> changes = new();

            for (int measure = 0; measure < MEASURES_PER_DIVISION * 5; measure++)
            {
                if (service.TryResolveLabel(measure, out string label))
                {
                    changes.Add($"{measure}:{label}");
                }
            }

            Assert.That(changes, Is.EqualTo(new[] { "0:原曲", "4:S1", "8:原曲", "12:S2", "16:原曲" }));
        }

        /// <summary>
        ///     曲の始まりより前の小節でも、範囲外にならず並びの末尾を返すことを確認します。
        /// </summary>
        [Test]
        public void TryResolveLabel_BeforeFirstMeasure_UsesLastDivision()
        {
            EquipmentBgmService service = new(
                CreateTable().CreateSequence(new[] { 1, 2, 3 }, out _), MEASURES_PER_DIVISION);

            Assert.That(service.TryResolveLabel(-1, out string label), Is.True);
            Assert.That(label, Is.EqualTo("S3"));
            Assert.That(service.TryResolveLabel(-4, out _), Is.False);
            Assert.That(service.TryResolveLabel(0, out label), Is.True);
            Assert.That(label, Is.EqualTo("原曲"));
        }

        private const int MEASURES_PER_DIVISION = 4;

        /// <summary>
        ///     スキル1〜3にフレーズを割り当てた対応表を生成します。
        /// </summary>
        /// <returns> 対応表です。 </returns>
        private static SkillBgmSelectorTable CreateTable()
        {
            return new SkillBgmSelectorTable(
                "原曲",
                new Dictionary<int, string> { { 1, "S1" }, { 2, "S2" }, { 3, "S3" } });
        }

        /// <summary>
        ///     1周分の並びを、比べやすいように1つの文字列へつなげます。
        /// </summary>
        /// <param name="sequence"> 対象の並びです。 </param>
        /// <returns> カンマ区切りの並びです。 </returns>
        private static string JoinLabels(BgmSelectorSequence sequence)
        {
            string[] labels = new string[sequence.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = sequence.ResolveLabel(i);
            }

            return string.Join(",", labels);
        }
    }
}
