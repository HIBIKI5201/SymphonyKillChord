using System;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Application
{
    /// <summary>
    ///     マスタデータからミニオンを作成し、重ならない識別子を付ける。
    /// </summary>
    public sealed class CharacterFactory
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="characterRepository"> ミニオンのマスタデータ。 </param>
        public CharacterFactory(ICharacterMasterRepository characterRepository)
        {
            _characterRepository = characterRepository ?? throw new ArgumentNullException(nameof(characterRepository));
        }

        /// <summary>
        ///     ミニオンを作成する。
        /// </summary>
        /// <param name="kind"> ミニオンの種類。 </param>
        /// <param name="side"> 所属する陣営。 </param>
        /// <param name="position"> 最初の位置。 </param>
        /// <returns> 作成したミニオン。 </returns>
        /// <exception cref="InvalidOperationException"> マスタデータに種類が無い場合に送出される。 </exception>
        public CharacterEntity Create(CharacterKind kind, BattleSide side, PositionValue position)
        {
            if (!_characterRepository.TryGet(kind, out CharacterSpec spec))
            {
                throw new InvalidOperationException($"[{nameof(CharacterFactory)}] {kind} のマスタデータがありません。");
            }

            _lastId++;
            return new CharacterEntity(new CharacterId(_lastId), side, in spec, position);
        }

        private readonly ICharacterMasterRepository _characterRepository;
        private int _lastId;
    }
}
