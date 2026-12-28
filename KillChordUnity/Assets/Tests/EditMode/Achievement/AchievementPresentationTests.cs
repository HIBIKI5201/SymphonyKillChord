using KillChord.Runtime.Adaptor.Persistent.Achievement;
using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using KillChord.Runtime.View.OutGame.Achievement;
using NUnit.Framework;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Tests.EditMode.Achievement
{
    /// <summary>
    ///     実績画面と解除バナーの表示内容のテスト。
    /// </summary>
    public sealed class AchievementPresentationTests
    {
        /// <summary>
        ///     隠し実績が、解除するまで名前・条件・進み具合を伏せることを確認する。
        /// </summary>
        [Test]
        public void PresentItems_HiddenAchievement_IsMaskedUntilUnlocked()
        {
            AchievementProgressService service = CreateService();
            AchievementPresenter presenter = new(service, null, null);
            AchievementListViewModel viewModel = new();

            presenter.PresentItems(viewModel, AchievementFilterKind.Rhythm);
            Assert.That(viewModel.Items[0].DisplayName, Is.EqualTo("？？？"));
            Assert.That(viewModel.Items[0].ConditionText, Is.EqualTo("条件非公開"));
            Assert.That(viewModel.Items[0].IsProgressVisible, Is.False);

            service.AddCount(AchievementConditionKind.JustDodgeCount, 2);
            presenter.PresentItems(viewModel, AchievementFilterKind.Rhythm);
            Assert.That(viewModel.Items[0].DisplayName, Is.EqualTo("隠し実績"));
            Assert.That(viewModel.Items[0].IsProgressVisible, Is.True);
            Assert.That(viewModel.Items[0].IsUnlocked, Is.True);
        }

        /// <summary>
        ///     一覧が分類で絞り込まれ、達成状況は全体の数で出ることを確認する。
        /// </summary>
        [Test]
        public void Present_FiltersItems_ButSummarizesAll()
        {
            AchievementProgressService service = CreateService();
            service.RecordValue(AchievementConditionKind.MaxCombo, 1);
            AchievementPresenter presenter = new(service, null, null);
            AchievementListViewModel viewModel = new();

            presenter.PresentSummary(viewModel);
            presenter.PresentItems(viewModel, AchievementFilterKind.Story);
            Assert.That(viewModel.Items, Has.Count.EqualTo(1));
            Assert.That(viewModel.UnlockedCount, Is.EqualTo(1));
            Assert.That(viewModel.TotalCount, Is.EqualTo(2));
            Assert.That(viewModel.CompletionRate, Is.EqualTo(0.5f));

            presenter.PresentItems(viewModel, AchievementFilterKind.All);
            Assert.That(viewModel.Items, Has.Count.EqualTo(2));
        }

        /// <summary>
        ///     表示を止めている間は積むだけで、再開後に積んだ順で1件ずつ表示することを確認する。
        /// </summary>
        [Test]
        public async Task FlushAsync_ShowsInOrder_OnlyAfterResume()
        {
            AchievementProgressService service = CreateService();
            StubBannerViewModel viewModel = new();
            AchievementBannerCoordinator coordinator = new(new AchievementPresenter(service, null, null), viewModel);
            coordinator.Enqueue(service.Progresses[0]);
            coordinator.Enqueue(service.Progresses[1]);

            await coordinator.FlushAsync(CancellationToken.None);
            Assert.That(viewModel.ShownNames, Is.Empty);

            coordinator.SetSuspended(false);
            await coordinator.FlushAsync(CancellationToken.None);
            await coordinator.FlushAsync(CancellationToken.None);
            Assert.That(viewModel.ShownNames, Is.EqualTo(new[] { "通常の実績", "隠し実績" }));
        }

        /// <summary>
        ///     通常の実績と隠し実績を1件ずつ持つサービスを作る。
        /// </summary>
        /// <returns> 読み込み済みのサービス。 </returns>
        private static AchievementProgressService CreateService()
        {
            AchievementProgressService service = new(
                new[]
                {
                    new AchievementDefinition(
                        new AchievementId("ACH_A"), AchievementCategory.Story, "通常の実績", "条件",
                        AchievementConditionKind.MaxCombo, 0, 1, false, false),
                    new AchievementDefinition(
                        new AchievementId("ACH_B"), AchievementCategory.Rhythm, "隠し実績", "条件",
                        AchievementConditionKind.JustDodgeCount, 0, 2, true, true),
                },
                new InMemoryAchievementProgressStore());
            service.LoadAsync().GetAwaiter().GetResult();
            return service;
        }

        /// <summary>
        ///     表示した実績名を記録するバナーの表示先。
        /// </summary>
        private sealed class StubBannerViewModel : IAchievementBannerViewModel
        {
            /// <summary> 表示した実績名。 </summary>
            public List<string> ShownNames { get; } = new();

            /// <summary>
            ///     表示した実績名を記録する。
            /// </summary>
            /// <param name="banner"> 表示内容。 </param>
            /// <param name="cancellationToken"> キャンセルトークン。 </param>
            public ValueTask ShowAsync(AchievementBannerDto banner, CancellationToken cancellationToken)
            {
                ShownNames.Add(banner.DisplayName);
                return default;
            }
        }
    }
}
