using KillChord.Runtime.Domain.Persistent.Savedata;
using System;
using UnityEngine;

namespace KillChord.Runtime.InfraStructure.Persistent.Savedata
{
    /// <summary>
    ///     保存に失敗した場合にキャッシュを戻すための、セーブデータの変更前状態。
    ///     <para>
    ///         対象は進行・報酬・スキルのデータ。音量と環境設定は各リポジトリが自分で戻すため含めない。
    ///     </para>
    ///     <para>
    ///         各データのインスタンスを保ったままJSONで上書きして戻す。
    ///         インスタンスを差し替えないのは、参照を保持している呼び出し元が古いインスタンスを見続けることを防ぐため。
    ///     </para>
    /// </summary>
    internal sealed class SaveDataSnapshot
    {
        /// <summary>
        ///     セーブデータの現在の内容を複製して保持する。
        /// </summary>
        /// <param name="saveData"> 複製元のセーブデータ。 </param>
        private SaveDataSnapshot(SaveData saveData)
        {
            _resourceInventoryJson = JsonUtility.ToJson(saveData.ResourceInventory);
            _stageProgressJson = JsonUtility.ToJson(saveData.StageProgress);
            _tutorialJson = JsonUtility.ToJson(saveData.Tutorial);
            _skillBuildJson = JsonUtility.ToJson(saveData.SkillBuild);
            _skillUnlockJson = JsonUtility.ToJson(saveData.SkillUnlock);
        }

        /// <summary>
        ///     セーブデータの現在の内容を複製する。
        /// </summary>
        /// <param name="saveData"> 複製元のセーブデータ。 </param>
        /// <returns> 変更前状態。 </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="saveData"/> がnullの場合。 </exception>
        public static SaveDataSnapshot Capture(SaveData saveData)
        {
            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            return new SaveDataSnapshot(saveData);
        }

        /// <summary>
        ///     保持している内容をセーブデータへ書き戻す。
        /// </summary>
        /// <param name="saveData"> 書き戻す先のセーブデータ。 </param>
        public void Restore(SaveData saveData)
        {
            JsonUtility.FromJsonOverwrite(_resourceInventoryJson, saveData.ResourceInventory);
            JsonUtility.FromJsonOverwrite(_stageProgressJson, saveData.StageProgress);
            JsonUtility.FromJsonOverwrite(_tutorialJson, saveData.Tutorial);
            JsonUtility.FromJsonOverwrite(_skillBuildJson, saveData.SkillBuild);
            JsonUtility.FromJsonOverwrite(_skillUnlockJson, saveData.SkillUnlock);
        }

        private readonly string _resourceInventoryJson;
        private readonly string _stageProgressJson;
        private readonly string _tutorialJson;
        private readonly string _skillBuildJson;
        private readonly string _skillUnlockJson;
    }
}
