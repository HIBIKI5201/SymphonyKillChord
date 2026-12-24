using KillChord.Runtime.Application.Persistent.Savedata;
using KillChord.Runtime.Composition.Persistent.Bootstrap;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

namespace KillChord.Runtime.Composition.Persistent.Savedata
{
    /// <summary>
    ///     セーブデータを読み込むクラス。旧IDが含まれている場合の統一IDへの移行は、読み込み元のInfra層側で行う。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Savedata/SavedataSystemInitializer")]
    public sealed class SavedataSystemInitializer : PersistentInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(SavedataSystemInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 10;

        /// <summary>
        ///     保存済みデータを読み込む。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークン。 </param>
        /// <returns> 成功した場合はtrue。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(CancellationToken cancellationToken)
        {
            ISaveDataStore saveDataStore = new ManuscriptSaveDataStore();
            await saveDataStore.LoadAsync(cancellationToken);
            return true;
        }
    }
}
