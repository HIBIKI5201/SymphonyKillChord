using KillChord.Runtime.Domain.Persistent.Achievement;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.Persistent.Achievement
{
    /// <summary>
    ///     まだ送っていない実績の解除を、プラットフォームへ送信するユースケース。
    ///     <para> 送れなかった実績は未送信のまま残り、次に実行したときに送り直す。 </para>
    /// </summary>
    public sealed class SyncAchievementUseCase
    {
        /// <summary>
        ///     送信に使う窓口を受け取って初期化する。
        /// </summary>
        /// <param name="progressService"> 実績の進み具合のサービス。 </param>
        /// <param name="platformGateway"> プラットフォームの窓口。 </param>
        /// <exception cref="ArgumentNullException"> 引数がnullの場合。 </exception>
        public SyncAchievementUseCase(
            AchievementProgressService progressService,
            IAchievementPlatformGateway platformGateway)
        {
            _progressService = progressService ?? throw new ArgumentNullException(nameof(progressService));
            _platformGateway = platformGateway ?? throw new ArgumentNullException(nameof(platformGateway));
        }

        /// <summary>
        ///     未送信の解除を送信する。送信中に呼ばれた場合は何もしない。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 送信に成功した実績の数。 </returns>
        public async ValueTask<int> ExecuteAsync(CancellationToken cancellationToken = default)
        {
            if (_isRunning || !_platformGateway.IsAvailable)
            {
                return 0;
            }

            _isRunning = true;
            try
            {
                int syncedCount = 0;
                IReadOnlyList<AchievementProgressEntity> progresses = _progressService.Progresses;
                for (int i = 0; i < progresses.Count; i++)
                {
                    AchievementProgressEntity progress = progresses[i];
                    if (!progress.IsUnlocked || progress.IsSyncedToPlatform)
                    {
                        continue;
                    }

                    if (await _platformGateway.UnlockAsync(progress.Definition.Id, cancellationToken))
                    {
                        _progressService.MarkSynced(progress);
                        syncedCount++;
                    }
                }

                return syncedCount;
            }
            finally
            {
                _isRunning = false;
            }
        }

        private readonly AchievementProgressService _progressService;
        private readonly IAchievementPlatformGateway _platformGateway;
        private bool _isRunning;
    }
}
