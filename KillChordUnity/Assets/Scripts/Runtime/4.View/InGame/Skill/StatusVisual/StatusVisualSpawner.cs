using KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace KillChord.Runtime.View.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     スキルの効果が続いている間の表示をプールから出し、対象のキャラクターへ追従させるSpawner。
    /// </summary>
    [AddComponentMenu("KillChord/View/Skill/StatusVisualSpawner")]
    public sealed class StatusVisualSpawner : MonoBehaviour, IStatusVisualSpawner
    {
        /// <inheritdoc />
        public void Show(Guid ownerId, StatusVisualType type, Vector3 position)
        {
            Spawn(ownerId, type, position, Quaternion.identity, false);
        }

        /// <inheritdoc />
        public void Hide(Guid ownerId, StatusVisualType type)
        {
            for (int i = 0; i < _activeVisuals.Count; i++)
            {
                ActiveVisual visual = _activeVisuals[i];
                if (visual.IsStopping || visual.OwnerId != ownerId || visual.Type != type)
                {
                    continue;
                }

                // 粒子が消えきるまで残し、消えたものはLateUpdateでプールへ返す。
                visual.Instance.Stop();
                visual.IsStopping = true;
                _activeVisuals[i] = visual;
                return;
            }
        }

        /// <inheritdoc />
        public void PlayOnce(Guid ownerId, StatusVisualType type, Vector3 position, Vector3 direction)
        {
            Quaternion rotation = direction == Vector3.zero
                ? Quaternion.identity
                : Quaternion.LookRotation(direction, Vector3.up);
            Spawn(ownerId, type, position, rotation, true);
        }

        /// <inheritdoc />
        public void MoveOwner(Guid ownerId, Vector3 position)
        {
            for (int i = 0; i < _activeVisuals.Count; i++)
            {
                if (_activeVisuals[i].OwnerId == ownerId)
                {
                    _activeVisuals[i].Instance.transform.position = position;
                }
            }
        }

        /// <inheritdoc />
        public void Clear()
        {
            for (int i = _activeVisuals.Count - 1; i >= 0; i--)
            {
                Release(i);
            }
        }

        private const int DEFAULT_EFFECT_LAYER = 9;

        [SerializeField, Tooltip("表示の種類とプレハブの対応表です。")]
        private StatusVisualCatalogConfig _catalog;

        [SerializeField, Tooltip("生成した表示へ設定するレイヤーです。スキルエフェクトと同じく、Volumeの適用対象から除外されます。")]
        private int _effectLayer = DEFAULT_EFFECT_LAYER;

        private readonly Dictionary<StatusVisualType, ObjectPool<StatusVisualInstance>> _pools = new();
        private readonly List<ActiveVisual> _activeVisuals = new();

        /// <summary>
        ///     インスペクター参照の設定漏れを検知する。
        /// </summary>
        private void Awake()
        {
            if (_catalog == null)
            {
                Debug.LogError($"[{nameof(StatusVisualSpawner)}] {nameof(_catalog)} が未設定です。", this);
            }
        }

        /// <summary>
        ///     再生し終わった表示をプールへ返す。
        /// </summary>
        private void LateUpdate()
        {
            for (int i = _activeVisuals.Count - 1; i >= 0; i--)
            {
                if (_activeVisuals[i].IsStopping && !_activeVisuals[i].Instance.IsPlaying)
                {
                    Release(i);
                }
            }
        }

        /// <summary>
        ///     プールから表示を取り出して再生する。
        /// </summary>
        /// <param name="ownerId"> 表示が追従するキャラクターのID。 </param>
        /// <param name="type"> 表示の種類。 </param>
        /// <param name="position"> 表示する位置。 </param>
        /// <param name="rotation"> 表示の向き。 </param>
        /// <param name="isOneShot"> 再生が終わったら自動で返す場合はtrue。 </param>
        private void Spawn(Guid ownerId, StatusVisualType type, Vector3 position, Quaternion rotation, bool isOneShot)
        {
            if (!TryGetPool(type, out ObjectPool<StatusVisualInstance> pool))
            {
                return;
            }

            StatusVisualInstance instance = pool.Get();
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.Play();
            _activeVisuals.Add(new ActiveVisual
            {
                OwnerId = ownerId,
                Type = type,
                Instance = instance,
                IsStopping = isOneShot,
            });
        }

        /// <summary>
        ///     表示の種類に対応するプールを取得する。無ければ作る。
        /// </summary>
        /// <param name="type"> 表示の種類。 </param>
        /// <param name="pool"> 取得したプール。 </param>
        /// <returns> プレハブが設定されている場合はtrue。 </returns>
        private bool TryGetPool(StatusVisualType type, out ObjectPool<StatusVisualInstance> pool)
        {
            if (_pools.TryGetValue(type, out pool))
            {
                return true;
            }

            if (_catalog == null || !_catalog.TryGetPrefab(type, out StatusVisualInstance prefab))
            {
                Debug.LogError($"[{nameof(StatusVisualSpawner)}] プレハブが設定されていない表示です。 Type: {type}", this);
                return false;
            }

            pool = new ObjectPool<StatusVisualInstance>(
                createFunc: () => CreateInstance(prefab),
                actionOnGet: instance => instance.gameObject.SetActive(true),
                actionOnRelease: instance => instance.gameObject.SetActive(false));
            _pools.Add(type, pool);
            return true;
        }

        /// <summary>
        ///     プレハブから表示を生成する。
        /// </summary>
        /// <param name="prefab"> 生成元のプレハブ。 </param>
        /// <returns> 生成した表示。 </returns>
        private StatusVisualInstance CreateInstance(StatusVisualInstance prefab)
        {
            StatusVisualInstance instance = Instantiate(prefab, transform);
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = _effectLayer;
            }

            return instance;
        }

        /// <summary>
        ///     再生中の表示をすぐに消し、プールへ返す。
        /// </summary>
        /// <param name="index"> 再生中の一覧での位置。 </param>
        private void Release(int index)
        {
            ActiveVisual visual = _activeVisuals[index];
            _activeVisuals.RemoveAt(index);

            // シーンの破棄中は、先に破棄された表示を触らない。
            if (visual.Instance == null)
            {
                return;
            }

            visual.Instance.StopImmediately();
            _pools[visual.Type].Release(visual.Instance);
        }

        /// <summary>
        ///     再生中の表示1つ分の状態。
        /// </summary>
        private struct ActiveVisual
        {
            /// <summary> 表示が追従するキャラクターのID。 </summary>
            public Guid OwnerId;

            /// <summary> 表示の種類。 </summary>
            public StatusVisualType Type;

            /// <summary> 再生中の表示。 </summary>
            public StatusVisualInstance Instance;

            /// <summary> 粒子が消えたらプールへ返す場合は true。 </summary>
            public bool IsStopping;
        }
    }
}
