using KillChord.Runtime.Adaptor.InGame.Mission;
using KillChord.Runtime.Application.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission;
using KillChord.Runtime.Domain.InGame.Mission.ClearCondition;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Mission
{
    /// <summary>
    ///     ミッション文に付ける進捗の表示を検証します。
    /// </summary>
    public sealed class MissionHudPresenterTests
    {
        /// <summary>
        ///     移動距離のステップでは、移動した距離を1m単位で切り捨てて表示することを確認します。
        /// </summary>
        /// <param name="movedDistance"> ステップを始めてから移動した距離です。 </param>
        /// <param name="expected"> 期待する表示文です。 </param>
        [TestCase(0f, "歩こう(0/5m)")]
        [TestCase(1.9f, "歩こう(1/5m)")]
        [TestCase(4.9f, "歩こう(4/5m)")]
        public void Present_ShowsMovedDistance(float movedDistance, string expected)
        {
            // 本番のデータと同じく、プレイヤーのバフの条件で包む。
            PlayerBuffClearCondition condition = new(new MovedDistanceClearCondition(REQUIRED_DISTANCE), null);
            ObjectiveSequenceClearCondition sequence = new(
                new[] { new ObjectiveSequenceStep(condition, "歩こう", null) });
            MissionDefinition definition = new(new MissionId(1), "Test", "Test", sequence, null, null, null);
            MissionProgress progress = new();
            MissionRuntimeService service = new(
                definition,
                progress,
                new MissionTimeAdvanceUseCase(),
                new MissionEnemyKilledUseCase(),
                new MissionActionPerformedUseCase(),
                new MissionPlayerDeadUseCase(),
                new MissionRuleRunner(definition),
                new MissionEvaluationRunner());
            FakeHudViewModel viewModel = new();
            MissionHudPresenter presenter = new(service, viewModel);

            progress.RecordMovedDistance(movedDistance);
            presenter.Present();

            Assert.That(viewModel.MainMissionText, Is.EqualTo(expected));
        }

        private const float REQUIRED_DISTANCE = 5f;

        /// <summary>
        ///     渡された表示文を控えるHUDです。
        /// </summary>
        private sealed class FakeHudViewModel : IMissionHudViewModel
        {
            /// <summary> 最後に渡されたミッション文です。 </summary>
            public string MainMissionText { get; private set; }

            /// <inheritdoc />
            public void Apply(in MissionHudDTO dto)
            {
                MainMissionText = dto.MainMissionText;
            }
        }
    }
}
