using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Application;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Infrastructure
{
    /// <summary>
    ///     ミニオンのマスタデータをアセットから取得する。
    /// </summary>
    public sealed class MasterCharacterRepository : ICharacterMasterRepository
    {
        /// <summary>
        ///     アセットの内容を読み込む。
        /// </summary>
        /// <param name="assets"> ミニオンのマスタデータ。 </param>
        public MasterCharacterRepository(IReadOnlyList<CharacterMasterAsset> assets)
        {
            if (assets == null)
            {
                throw new ArgumentNullException(nameof(assets));
            }

            foreach (CharacterMasterAsset asset in assets)
            {
                _specs.Add(asset.Kind, asset.ToSpec());
            }
        }

        /// <inheritdoc />
        public bool TryGet(CharacterKind kind, out CharacterSpec spec)
        {
            return _specs.TryGetValue(kind, out spec);
        }

        private readonly Dictionary<CharacterKind, CharacterSpec> _specs = new();
    }
}
