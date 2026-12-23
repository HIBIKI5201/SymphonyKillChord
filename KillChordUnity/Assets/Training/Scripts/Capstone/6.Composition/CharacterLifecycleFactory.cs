using System;
using System.Collections.Generic;
using KillChord.Training.Capstone.Adaptor;
using KillChord.Training.Capstone.Domain;
using KillChord.Training.Capstone.View;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     戦闘中に増減するミニオンの、View・ViewModel・Presenter の生成と破棄をまとめて行う。
    /// </summary>
    public sealed class CharacterLifecycleFactory : ICharacterLifecycle
    {
        /// <summary>
        ///     必要な依存を受け取る。
        /// </summary>
        /// <param name="spawner"> ミニオンの表示を作るクラス。 </param>
        /// <param name="registry"> ミニオンの対応表。 </param>
        /// <param name="positionSignal"> 位置を伝える通知。 </param>
        public CharacterLifecycleFactory(
            CharacterViewSpawner spawner,
            CharacterRegistry registry,
            ICharacterPositionSignal positionSignal)
        {
            _spawner = spawner != null ? spawner : throw new ArgumentNullException(nameof(spawner));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _positionSignal = positionSignal ?? throw new ArgumentNullException(nameof(positionSignal));
        }

        /// <inheritdoc />
        public void Create(CharacterEntity character)
        {
            CharacterViewModel viewModel = new();
            CharacterView view = _spawner.Spawn(character.Position.X, character.Position.Z);
            view.Bind(character.Id.Value, viewModel, _positionSignal);
            _registry.Register(character.Id, new CharacterPresenter(character, viewModel));
            _instances.Add(character.Id, new Instance(view, viewModel));
        }

        /// <inheritdoc />
        public void Remove(CharacterId id)
        {
            if (_instances.Remove(id, out Instance instance))
            {
                Release(id, instance);
            }
        }

        /// <inheritdoc />
        public void RemoveAll()
        {
            foreach (KeyValuePair<CharacterId, Instance> pair in _instances)
            {
                Release(pair.Key, pair.Value);
            }

            _instances.Clear();
        }

        private readonly CharacterViewSpawner _spawner;
        private readonly CharacterRegistry _registry;
        private readonly ICharacterPositionSignal _positionSignal;
        private readonly Dictionary<CharacterId, Instance> _instances = new();

        /// <summary>
        ///     ミニオン1体分を片付ける。
        /// </summary>
        /// <param name="id"> ミニオンの識別子。 </param>
        /// <param name="instance"> 生成したもの。 </param>
        private void Release(CharacterId id, Instance instance)
        {
            _registry.Unregister(id);
            _spawner.Despawn(instance.View);
            instance.ViewModel.Dispose();
        }

        /// <summary>
        ///     ミニオン1体分として生成したもの。
        /// </summary>
        private readonly struct Instance
        {
            /// <summary>
            ///     生成したものを受け取る。
            /// </summary>
            /// <param name="view"> 表示。 </param>
            /// <param name="viewModel"> 表示状態。 </param>
            public Instance(CharacterView view, CharacterViewModel viewModel)
            {
                View = view;
                ViewModel = viewModel;
            }

            /// <summary> 表示。 </summary>
            public CharacterView View { get; }

            /// <summary> 表示状態。 </summary>
            public CharacterViewModel ViewModel { get; }
        }
    }
}
