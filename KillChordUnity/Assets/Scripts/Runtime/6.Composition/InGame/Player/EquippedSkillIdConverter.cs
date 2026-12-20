using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Utility.Identity;
using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Composition.InGame.Player
{
    /// <summary>
    ///     インスペクターで指定した装備スキルのDataIDを、スキルIDへ変換する静的クラスです。
    /// </summary>
    public static class EquippedSkillIdConverter
    {
        /// <summary>
        ///     DataID配列をSkillId配列へ変換します。IDが0の要素は飛ばします。
        /// </summary>
        /// <param name="dataIds"> 変換元のDataID配列です。 </param>
        /// <returns> 変換後のSkillId配列です。 </returns>
        public static SkillId[] Convert(DataID[] dataIds)
        {
            if (dataIds == null || dataIds.Length == 0)
            {
                return Array.Empty<SkillId>();
            }

            List<SkillId> ids = new List<SkillId>(dataIds.Length);
            for (int i = 0; i < dataIds.Length; i++)
            {
                if (dataIds[i].Id == 0)
                {
                    continue;
                }

                ids.Add(new SkillId(dataIds[i].Id));
            }

            return ids.ToArray();
        }
    }
}
