using KillChord.Runtime.Domain.InGame.Enemy;
using NUnit.Framework;

namespace KillChord.Tests.EditMode.Enemy
{
    /// <summary>
    ///     敵の事前生成に使う、1回のWaveで出る最大数の数え方を検証します。
    /// </summary>
    public sealed class EnemyWavesTests
    {
        /// <summary>
        ///     全Waveのうち、最も多く出るWaveの数を返すことを確認します。
        /// </summary>
        [Test]
        public void GetMaxSpawnCountPerWave_ReturnsLargestWave()
        {
            EnemyWaves waves = CreateWaves(
                new[] { new EnemyWaveDetail(INFANTRY_ID, 2), new EnemyWaveDetail(ARTILLERY_ID, 6) },
                new[] { new EnemyWaveDetail(INFANTRY_ID, 10), new EnemyWaveDetail(ARTILLERY_ID, 4) });

            Assert.AreEqual(10, waves.GetMaxSpawnCountPerWave(INFANTRY_ID));
            Assert.AreEqual(6, waves.GetMaxSpawnCountPerWave(ARTILLERY_ID));
        }

        /// <summary>
        ///     同じ敵が1つのWaveに複数の行で書かれていれば、合計することを確認します。
        /// </summary>
        [Test]
        public void GetMaxSpawnCountPerWave_SameEnemyInSeveralRows_SumsRows()
        {
            EnemyWaves waves = CreateWaves(
                new[] { new EnemyWaveDetail(INFANTRY_ID, 2), new EnemyWaveDetail(INFANTRY_ID, 3) },
                new[] { new EnemyWaveDetail(INFANTRY_ID, 4) });

            Assert.AreEqual(5, waves.GetMaxSpawnCountPerWave(INFANTRY_ID));
        }

        /// <summary>
        ///     登場しない敵は0になることを確認します。
        /// </summary>
        [Test]
        public void GetMaxSpawnCountPerWave_UnknownEnemy_ReturnsZero()
        {
            EnemyWaves waves = CreateWaves(new[] { new EnemyWaveDetail(INFANTRY_ID, 2) });

            Assert.AreEqual(0, waves.GetMaxSpawnCountPerWave(ARTILLERY_ID));
        }

        private static readonly EnemyDefinitionId INFANTRY_ID = new(1);
        private static readonly EnemyDefinitionId ARTILLERY_ID = new(2);

        /// <summary>
        ///     ループしない敵Waveを生成します。
        /// </summary>
        /// <param name="waveDetails"> Waveごとの敵の一覧です。 </param>
        /// <returns> 敵Waveです。 </returns>
        private static EnemyWaves CreateWaves(params EnemyWaveDetail[][] waveDetails)
        {
            EnemyWaveDefinition[] waves = new EnemyWaveDefinition[waveDetails.Length];
            for (int i = 0; i < waveDetails.Length; i++)
            {
                waves[i] = new EnemyWaveDefinition(waveDetails[i], 30f);
            }

            return new EnemyWaves(waves, false, 0);
        }
    }
}
