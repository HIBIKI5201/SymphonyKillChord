using System;
using KillChord.Training.Capstone.Adaptor;
using R3;
using UnityEngine;
using UnityEngine.AI;

namespace KillChord.Training.Capstone.View
{
    /// <summary>
    ///     ミニオン1体の表示。NavMesh の上を動き、動いた結果の位置を伝える。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(CharacterView))]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CharacterView : MonoBehaviour
    {
        /// <summary>
        ///     表示を始める。
        /// </summary>
        /// <param name="characterId"> ミニオンの識別番号。 </param>
        /// <param name="viewModel"> 表示状態。 </param>
        /// <param name="positionSignal"> 位置を伝える通知。 </param>
        public void Bind(int characterId, CharacterViewModel viewModel, ICharacterPositionSignal positionSignal)
        {
            Unbind();
            _characterId = characterId;
            _positionSignal = positionSignal ?? throw new ArgumentNullException(nameof(positionSignal));
            _subscriptions = new CompositeDisposable();

            viewModel.MoveSpeed.Subscribe(speed => _agent.speed = speed).AddTo(_subscriptions);
            viewModel.IsMoving.Subscribe(isMoving => _agent.isStopped = !isMoving).AddTo(_subscriptions);
            viewModel.Destination
                .Where(_ => viewModel.IsMoving.CurrentValue)
                .Subscribe(SetDestination)
                .AddTo(_subscriptions);
        }

        /// <summary>
        ///     表示状態の購読をやめる。
        /// </summary>
        public void Unbind()
        {
            _subscriptions?.Dispose();
            _subscriptions = null;
            _positionSignal = null;
        }

        /// <summary>
        ///     指定した位置に表示する。
        /// </summary>
        /// <param name="position"> 表示する位置。 </param>
        /// <param name="config"> 見た目の設定。 </param>
        public void Show(Vector3 position, CharacterVisualConfig config)
        {
            transform.position = position;
            _renderer.sharedMaterial = config.FighterMaterial;
            _agent.acceleration = config.Acceleration;
            gameObject.SetActive(true);

            // NavMesh の上に置いてから有効にしないと、NavMeshAgent が登録に失敗する。
            _agent.enabled = true;
        }

        /// <summary>
        ///     表示をやめる。
        /// </summary>
        public void Hide()
        {
            Unbind();
            _agent.enabled = false;
            gameObject.SetActive(false);
        }

        private const float SAMPLE_DISTANCE = 2f;

        [SerializeField, Tooltip("移動に使う NavMeshAgent。Prefab では無効にしておく。")]
        private NavMeshAgent _agent;

        [SerializeField, Tooltip("種類ごとのマテリアルを付ける Renderer。")]
        private Renderer _renderer;

        private CompositeDisposable _subscriptions;
        private ICharacterPositionSignal _positionSignal;
        private int _characterId;

        private void Update()
        {
            if (_positionSignal == null)
            {
                return;
            }

            Vector3 position = transform.position;
            CharacterPositionDto dto = new(_characterId, position.x, position.z);
            _positionSignal.Report(in dto);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        /// <summary>
        ///     移動先を決める。城の表面など NavMesh の外の位置は、近くの歩ける位置に直す。
        /// </summary>
        /// <param name="destination"> 移動先。 </param>
        private void SetDestination(Vector3 destination)
        {
            if (NavMesh.SamplePosition(destination, out NavMeshHit hit, SAMPLE_DISTANCE, _agent.areaMask))
            {
                _agent.SetDestination(hit.position);
            }
        }
    }
}
