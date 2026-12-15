using KillChord.Runtime.Domain.InGame.Enemy;
using KillChord.Runtime.Domain.InGame.Music;
using System.Collections.Generic;

namespace KillChord.Runtime.InfraStructure.InGame.Enemy
{
    /// <summary>
    ///     ScriptableObjectから砲弾エンティティを生成する。
    /// </summary>
    public static class ShellFactory
    {
        /// <summary>
        ///     砲弾の攻撃情報を生成する。
        /// </summary>
        /// <param name="attackData"></param>
        /// <returns></returns>
        public static ShellAttackSpec CreateAttackSpec(ShellAttackSpecAsset attackData)
        {
            return new ShellAttackSpec(attackData.ExplosionRadius);
        }

        /// <summary>
        ///     砲弾の音楽同期タイミング情報を生成する。
        /// </summary>
        /// <param name="musicData"></param>
        /// <returns></returns>
        public static MusicSyncSpec CreateMusicSpec(EnemyMusicSpecAsset musicData)
        {
            return new MusicSyncSpec(musicData.BarFlag, musicData.TimeSignature, musicData.TargetBeat);
        }

        /// <summary>
        ///     砲弾ごとの着弾タイミングを生成する。未設定の要素は無視する。
        /// </summary>
        /// <param name="musicDataList"> 敵定義やボスの攻撃エントリに設定された着弾タイミング。 </param>
        /// <returns> 砲弾ごとの着弾タイミング。 </returns>
        public static MusicSyncSpec[] CreateMusicSpecs(IReadOnlyList<EnemyMusicSpecAsset> musicDataList)
        {
            if (musicDataList == null)
            {
                return System.Array.Empty<MusicSyncSpec>();
            }

            List<MusicSyncSpec> specs = new List<MusicSyncSpec>(musicDataList.Count);
            for (int i = 0; i < musicDataList.Count; i++)
            {
                if (musicDataList[i] != null)
                {
                    specs.Add(CreateMusicSpec(musicDataList[i]));
                }
            }

            return specs.ToArray();
        }
    }
}
