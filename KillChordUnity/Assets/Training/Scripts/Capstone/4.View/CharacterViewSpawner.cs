using UnityEngine;
using UnityEngine.Pool;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     ミニオンの表示を作り、使い終わったものを再利用する。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(CharacterViewSpawner))]
    public sealed class CharacterViewSpawner : MonoBehaviour
    {
        /// <summary>
        ///     ミニオンを表示する。
        /// </summary>
        /// <param name="x"> 横方向の位置。 </param>
        /// <param name="z"> 縦方向の位置。 </param>
        /// <returns> 表示したミニオン。 </returns>
        public CharacterView Spawn(float x, float z)
        {
            _pool ??= new ObjectPool<CharacterView>(CreateView);
            CharacterView view = _pool.Get();
            view.Show(new Vector3(x, transform.position.y, z), _config);
            return view;
        }

        /// <summary>
        ///     ミニオンの表示をやめ、次に使えるように戻す。
        /// </summary>
        /// <param name="view"> 表示をやめるミニオン。 </param>
        public void Despawn(CharacterView view)
        {
            // シーンの終了中は、先に破棄されていることがある。
            if (view == null)
            {
                return;
            }

            view.Hide();
            _pool.Release(view);
        }

        [SerializeField, Tooltip("ミニオンの Prefab。")]
        private CharacterView _prefab;

        [SerializeField, Tooltip("ミニオンの見た目の設定。")]
        private CharacterVisualConfig _config;

        private ObjectPool<CharacterView> _pool;

        /// <summary>
        ///     表示を1つ作る。
        /// </summary>
        /// <returns> 作成した表示。 </returns>
        private CharacterView CreateView()
        {
            return Instantiate(_prefab, transform);
        }
    }
}
