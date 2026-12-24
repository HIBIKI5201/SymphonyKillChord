using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Domain;

namespace KillChord.Training.Capstone.Adaptor
{
    /// <summary>
    ///     戦場のミニオンと、その表示を受け持つ Presenter の対応表。
    ///     <para> 生成と破棄は行わない（LifecycleFactory の仕事）。 </para>
    /// </summary>
    public sealed class CharacterRegistry
    {
        /// <summary> 登録されている数。 </summary>
        public int Count => _presenters.Count;

        /// <summary>
        ///     対応を登録する。
        /// </summary>
        /// <param name="id"> ミニオンの識別子。 </param>
        /// <param name="presenter"> 表示を受け持つ Presenter。 </param>
        public void Register(CharacterId id, CharacterPresenter presenter)
        {
            _presenters.Add(id, presenter ?? throw new ArgumentNullException(nameof(presenter)));
        }

        /// <summary>
        ///     対応を外す。
        /// </summary>
        /// <param name="id"> ミニオンの識別子。 </param>
        /// <returns> 登録されていたならtrue。 </returns>
        public bool Unregister(CharacterId id)
        {
            return _presenters.Remove(id);
        }

        /// <summary>
        ///     登録されているすべてのミニオンの表示を更新する。
        /// </summary>
        public void PresentAll()
        {
            foreach (CharacterPresenter presenter in _presenters.Values)
            {
                presenter.Present();
            }
        }

        private readonly Dictionary<CharacterId, CharacterPresenter> _presenters = new();
    }
}
