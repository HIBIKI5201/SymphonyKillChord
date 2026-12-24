using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     ミニオンの表示の生成と破棄を頼む契約。
    ///     <para> 複数の層にまたがる生成なので、実装は Composition 層の LifecycleFactory が持つ。 </para>
    /// </summary>
    public interface ICharacterLifecycle
    {
        /// <summary>
        ///     ミニオンの表示を作り、対応表に登録する。
        /// </summary>
        /// <param name="character"> 表示するミニオン。 </param>
        public void Create(CharacterEntity character);

        /// <summary>
        ///     ミニオンの表示を取り除き、対応表から外す。
        /// </summary>
        /// <param name="id"> 取り除くミニオンの識別子。 </param>
        public void Remove(CharacterId id);

        /// <summary>
        ///     すべてのミニオンの表示を取り除く。
        /// </summary>
        public void RemoveAll();
    }
}
