using KillChord.Runtime.Application.Persistent.Achievement;
using KillChord.Runtime.Domain.Persistent.Achievement;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace KillChord.Runtime.Adaptor.Persistent.Achievement
{
    /// <summary>
    ///     ゲーム内の出来事を実績へ伝え、保存・プラットフォームへの送信・解除バナーの表示につなぐ。
    ///     <para> 実績の処理で起きた例外はログに出し、ゲームの進行は止めない。 </para>
    /// </summary>
    public sealed class AchievementController : IDisposable
    {
        /// <summary>
        ///     委譲先を受け取って初期化する。
        /// </summary>
        /// <param name="progressService"> 実績の進み具合のサービス。 </param>
        /// <param name="evaluateUseCase"> セーブデータから実績を評価するユースケース。 </param>
        /// <param name="syncUseCase"> 解除をプラットフォームへ送るユースケース。 </param>
        /// <param name="bannerCoordinator"> 解除バナーの表示順を決めるCoordinator。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        public AchievementController(
            AchievementProgressService progressService,
            EvaluateAchievementUseCase evaluateUseCase,
            SyncAchievementUseCase syncUseCase,
            AchievementBannerCoordinator bannerCoordinator)
        {
            _progressService = progressService ?? throw new ArgumentNullException(nameof(progressService));
            _evaluateUseCase = evaluateUseCase ?? throw new ArgumentNullException(nameof(evaluateUseCase));
            _syncUseCase = syncUseCase ?? throw new ArgumentNullException(nameof(syncUseCase));
            _bannerCoordinator = bannerCoordinator ?? throw new ArgumentNullException(nameof(bannerCoordinator));
        }

        /// <summary> 新しく実績を解除したときに発火します。 </summary>
        public event Action OnUnlocked;

        /// <summary>
        ///     戦闘を始めるときに呼び、解除バナーの表示を止める。
        /// </summary>
        public void BeginBattle()
        {
            _bannerCoordinator.SetSuspended(true);
        }

        /// <summary>
        ///     累計で数える条件へ足す。
        /// </summary>
        /// <param name="conditionKind"> 条件に使う値の種類。 </param>
        /// <param name="amount"> 足す値。 </param>
        public void AddCount(AchievementConditionKind conditionKind, int amount = 1)
        {
            PublishUnlocked(_progressService.AddCount(conditionKind, amount));
        }

        /// <summary>
        ///     最大値で判定する条件へ値を記録する。
        /// </summary>
        /// <param name="conditionKind"> 条件に使う値の種類。 </param>
        /// <param name="value"> 記録する値。 </param>
        public void RecordValue(AchievementConditionKind conditionKind, int value)
        {
            PublishUnlocked(_progressService.RecordValue(conditionKind, value));
        }

        /// <summary>
        ///     セーブデータから実績を評価し、変化を保存する。
        /// </summary>
        public async ValueTask EvaluateSaveDataAsync()
        {
            try
            {
                PublishUnlocked(await _evaluateUseCase.ExecuteAsync(_cancellationTokenSource.Token));
                await _progressService.SaveIfChangedAsync();
            }
            catch (OperationCanceledException)
            {
                // 終了処理による中断は正常系として扱う。
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        /// <summary>
        ///     リザルトやホームなど、通知を出してよい画面に移ったときに呼ぶ。
        ///     <para> セーブデータから評価し直した後、未送信の解除を送り、溜まっている解除バナーを順に表示する。 </para>
        /// </summary>
        public async ValueTask ResumeNotificationAsync()
        {
            _bannerCoordinator.SetSuspended(false);
            await EvaluateSaveDataAsync();
            await SyncAndFlushAsync();
        }

        /// <summary>
        ///     まだ保存していない進み具合を保存する。
        /// </summary>
        public async ValueTask SaveAsync()
        {
            try
            {
                await _progressService.SaveIfChangedAsync();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        /// <summary>
        ///     実行中の表示と送信を止める。
        /// </summary>
        public void Dispose()
        {
            _cancellationTokenSource.Cancel();
        }

        private readonly AchievementProgressService _progressService;
        private readonly EvaluateAchievementUseCase _evaluateUseCase;
        private readonly SyncAchievementUseCase _syncUseCase;
        private readonly AchievementBannerCoordinator _bannerCoordinator;
        private readonly CancellationTokenSource _cancellationTokenSource = new();

        /// <summary>
        ///     新しく解除した実績のバナーを積み、すぐに保存する。通知を出してよい画面なら、送信と表示も行う。
        /// </summary>
        /// <param name="unlocked"> 新しく解除した実績。 </param>
        private void PublishUnlocked(IReadOnlyList<AchievementProgressEntity> unlocked)
        {
            if (unlocked.Count == 0)
            {
                return;
            }

            for (int i = 0; i < unlocked.Count; i++)
            {
                _bannerCoordinator.Enqueue(unlocked[i]);
            }

            OnUnlocked?.Invoke();
            _ = SaveAsync();
            if (!_bannerCoordinator.IsSuspended)
            {
                _ = SyncAndFlushAsync();
            }
        }

        /// <summary>
        ///     未送信の解除を送り、溜まっている解除バナーを表示する。
        /// </summary>
        private async ValueTask SyncAndFlushAsync()
        {
            try
            {
                await _syncUseCase.ExecuteAsync(_cancellationTokenSource.Token);
                await _progressService.SaveIfChangedAsync();
                await _bannerCoordinator.FlushAsync(_cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                // 終了処理による中断は正常系として扱う。
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
