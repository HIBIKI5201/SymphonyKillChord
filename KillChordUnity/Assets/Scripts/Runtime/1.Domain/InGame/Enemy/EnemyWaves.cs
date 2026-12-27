using System;
using System.Collections.Generic;

namespace KillChord.Runtime.Domain.InGame.Enemy
{
    /// <summary>
    ///     1ステージ分の敵Wave定義を保持するエンティティ。
    /// </summary>
    public class EnemyWaves
    {
        /// <summary>
        ///     ウェーブ定義の配列とループ設定を指定して生成する。
        ///     ループ開始位置が範囲外の場合は例外を投げる。
        /// </summary>
        public EnemyWaves(EnemyWaveDefinition[] waves, bool loopFlg, int loopStart)
        {
            if (waves == null) throw new ArgumentNullException(nameof(waves));
            if (loopFlg && (waves.Length == 0 || loopStart < 0 || loopStart >= waves.Length))
            {
                throw new ArgumentOutOfRangeException(nameof(loopStart));
            }
            _waves = waves;
            _loopFlg = loopFlg;
            _loopStart = loopStart;
            _currentIndex = 0;
        }

        /// <summary> 最後のウェーブに到達しているか。ループする場合は常に false。 </summary>
        public bool IsLastWave => (!_loopFlg) && (_currentIndex >= _waves.Length);

        /// <summary>
        ///     次のWave定義とインデックスを取得します。
        /// </summary>
        /// <param name="waveIndex"> 取得したWaveインデックスです。 </param>
        /// <param name="waveDefinition"> 取得したWave定義です。 </param>
        /// <returns> 次のWaveが存在する場合はtrueです。 </returns>
        public bool TryGetNextWave(
            out int waveIndex,
            out EnemyWaveDefinition waveDefinition)
        {
            if (_currentIndex >= _waves.Length)
            {
                waveIndex = -1;
                waveDefinition = null;
                return false;
            }

            waveIndex = _currentIndex;
            waveDefinition = _waves[_currentIndex];
            _currentIndex++;

            // ループ設定がある場合、ループ開始のindexに戻る
            if (_currentIndex >= _waves.Length && _loopFlg)
            {
                _currentIndex = _loopStart;
            }

            return true;
        }

        /// <summary>
        ///     全Waveに登場する敵定義IDを重複なく取得します。
        /// </summary>
        /// <returns> 敵定義IDの一覧です。 </returns>
        public IReadOnlyList<EnemyDefinitionId> GetAllEnemyDefinitionIds()
        {
            List<EnemyDefinitionId> ids = new();
            HashSet<EnemyDefinitionId> seen = new();
            for (int i = 0; i < _waves.Length; i++)
            {
                EnemyWaveDetail[] details = _waves[i].Details;
                for (int j = 0; j < details.Length; j++)
                {
                    EnemyDefinitionId id = details[j].EnemyDefinitionId;
                    if (seen.Add(id))
                    {
                        ids.Add(id);
                    }
                }
            }

            return ids;
        }

        /// <summary>
        ///     指定した敵が1回のWaveで出る最大数を取得します。
        /// </summary>
        /// <param name="enemyDefinitionId"> 調べる敵定義IDです。 </param>
        /// <returns> 1回のWaveで出る最大数です。登場しない場合は0です。 </returns>
        public int GetMaxSpawnCountPerWave(EnemyDefinitionId enemyDefinitionId)
        {
            int maxCount = 0;
            for (int i = 0; i < _waves.Length; i++)
            {
                // 同じ敵が1つのWaveに複数の行で書かれることがあるため、合計してから比べる。
                int waveCount = 0;
                EnemyWaveDetail[] details = _waves[i].Details;
                for (int j = 0; j < details.Length; j++)
                {
                    if (details[j].EnemyDefinitionId.Equals(enemyDefinitionId))
                    {
                        waveCount += details[j].EnemyAmount;
                    }
                }

                maxCount = Math.Max(maxCount, waveCount);
            }

            return maxCount;
        }

        private readonly EnemyWaveDefinition[] _waves;
        private readonly bool _loopFlg;
        private readonly int _loopStart;
        private int _currentIndex;
    }
}
