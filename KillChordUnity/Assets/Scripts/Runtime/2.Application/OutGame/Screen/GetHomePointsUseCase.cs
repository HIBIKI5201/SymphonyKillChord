using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Domain.OutGame.Resource;
using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using System.Threading.Tasks;

namespace KillChord.Runtime.Application.OutGame.Screen
{
    /// <summary>
    ///     ホーム画面のトップバーに表示するポイントを取得するユースケース。
    /// </summary>
    public sealed class GetHomePointsUseCase
    {
        /// <summary>
        ///     セーブデータの保存窓口を受け取って初期化します。
        /// </summary>
        /// <param name="saveDataStore"> セーブデータの保存窓口。 </param>
        /// <exception cref="ArgumentNullException"> <paramref name="saveDataStore"/> がnullの場合。 </exception>
        public GetHomePointsUseCase(ISaveDataStore saveDataStore)
        {
            _saveDataStore = saveDataStore ?? throw new ArgumentNullException(nameof(saveDataStore));
        }

        /// <summary>
        ///     現在の改造ポイント・解放ポイントを取得します。
        /// </summary>
        public async ValueTask<HomePoints> ExecuteAsync()
        {
            SaveData saveData = await _saveDataStore.LoadAsync();

            return new HomePoints(
                saveData.ResourceInventory.GetAmount(GameResourceIds.SkillLevelupPoint),
                saveData.ResourceInventory.GetAmount(GameResourceIds.ResearchPoint));
        }

        private readonly ISaveDataStore _saveDataStore;
    }
}
