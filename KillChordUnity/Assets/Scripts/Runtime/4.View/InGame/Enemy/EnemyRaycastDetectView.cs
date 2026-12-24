using KillChord.Runtime.Adaptor.InGame.Enemy;
using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using KillChord.Runtime.Adaptor.InGame.Enemy.Boss;

namespace KillChord.Runtime.View.InGame.Enemy
{
    /// <summary>
    /// 敵の攻撃用レイキャストと警告ライン表示を担当するViewです。
    /// </summary>
    [AddComponentMenu("KillChord/View/Enemy/EnemyRaycastDetectView")]
    public partial class EnemyRaycastDetectView : MonoBehaviour, IEnemyRaycastDetectViewModel, IRaycastDetectView
    {

        /// <summary>
        /// レイキャスト対象と警告ラインの初期設定を行います。
        /// </summary>
        /// <param name="targetTransform"> レイキャスト対象です。 </param>
        /// <param name="attackRange"> 攻撃の射程です。 </param>
        /// <param name="attackHitRadius"> 攻撃判定の半径(m)です。0なら太さのないレイで判定します。 </param>
        /// <param name="justOffsetProvider">
        /// 攻撃タイミングとなるターゲット拍への接近進捗(0〜1)を返す供給元です。
        /// nullの場合は警告デカールへ拍情報を渡しません。
        /// </param>
        public void Initialize(
            Transform targetTransform,
            float attackRange,
            float attackHitRadius,
            Func<float> justOffsetProvider = null)
        {
            _hitResults = new RaycastHit[_resultArraySize];
            _targetTransform = targetTransform;
            _attackRange = attackRange;
            _attackHitRadius = Mathf.Max(0f, attackHitRadius);
            _justOffsetProvider = justOffsetProvider;

            if (targetTransform == null)
            {
                Debug.LogError($"[{nameof(EnemyRaycastDetectView)}] Target transform is null.");
                return;
            }

            if (!targetTransform.TryGetComponent(out _targetCollider))
            {
                Debug.LogError($"[{nameof(EnemyRaycastDetectView)}] Target collider is missing.");
                return;
            }

            InitializeWarningDecal();
            HideWarningInternal();

#if UNITY_EDITOR
            _initializedFlg = true;
#endif
        }

        /// <summary>
        /// 現在の敵位置からの攻撃レイがターゲットに届くかを返します。
        /// </summary>
        public bool IsTargetHitByRaycast => CheckCurrentAttackRaycastHitTarget();

        /// <summary> 対象が攻撃範囲を出た時刻（秒）。予告の開始から一度も範囲に入っていなければnull。 </summary>
        public float? TargetExitTime => _rangeExitTracker.GetExitTime(Time.time);
        /// <summary> 攻撃インジケーターのデカールが実際に表示中か。 </summary>
        public bool IsWarningVisible => _warningDisplayState != WarningDisplayState.Hidden
            && _attackWarningDecal != null && _attackWarningDecal.isActiveAndEnabled;

        /// <summary>
        /// 指定位置からの自由なレイがターゲットに届くかを返します。
        /// 探索用途を想定しており、固定済みの警告方向は使用しません。
        /// </summary>
        public bool CheckCanRaycastHitTarget(Vector3 sourcePosition)
        {
            return CheckRaycastHitTarget(sourcePosition, _attackRange);
        }

        /// <summary>
        /// 指定位置から指定距離までの自由なレイがターゲットに届くかを返します。
        /// 索敵など、攻撃射程と異なる距離での視線判定に使用します。
        /// </summary>
        public bool CheckCanRaycastHitTargetAtRange(Vector3 sourcePosition, float maxDistance)
        {
            return CheckRaycastHitTarget(sourcePosition, maxDistance);
        }

        /// <summary>
        /// 警告ラインのターゲット追従を開始します。
        /// </summary>
        public void StartTrackingWarning()
        {
            if (!IsReadyForLineUpdate()) return;

            _rangeExitTracker.Reset();
            _warningDisplayState = WarningDisplayState.Tracking;
            _currentLineColor = Color.yellow;
            UpdateWarningLine();
        }

        /// <summary>
        /// 現在の警告方向を固定し、ラインの長さを維持します。
        /// </summary>
        public void LockWarningDirection()
        {
            if (!IsReadyForLineUpdate()) return;

            if (!FreezeCurrentRayDirection())
            {
                _warningDisplayState = WarningDisplayState.Hidden;
                return;
            }

            _warningDisplayState = WarningDisplayState.Locked;
            _currentLineColor = Color.red;
            UpdateWarningLine();
        }

        /// <summary>
        /// 警告ラインを非表示にし、固定方向を解除します。
        /// </summary>
        public void HideWarning()
        {
            HideWarningInternal();
        }


        [SerializeField, Tooltip("Maximum number of raycast hits stored per query.")]
        private int _resultArraySize = 8;
        [SerializeField, Tooltip("Layers that block or receive the enemy attack ray.")]
        private LayerMask _hitLayers;
        [SerializeField, Tooltip("攻撃の射線を予告するデカール。")]
        private DecalProjector _attackWarningDecal;
        private Material _decalMaterial;

        private readonly AttackRangeExitTracker _rangeExitTracker = new();
        private RaycastHit[] _hitResults;
        private Collider _targetCollider;
        private Transform _targetTransform;
        private float _attackRange;
        private float _attackHitRadius;
        private WarningDisplayState _warningDisplayState;
        private Vector3 _lockedRayDirection;
        private Color _currentLineColor;
        private Func<float> _justOffsetProvider;
        private static readonly int DECAL_RATIO = Shader.PropertyToID("_Ratio");
        private static readonly int DECAL_COLOR = Shader.PropertyToID("_BaseColor");
        private static readonly int DECAL_EMISSION = Shader.PropertyToID("_BaseEmission");

#if UNITY_EDITOR
        private bool _initializedFlg;
#endif

        /// <summary>
        /// 現在の敵位置からの攻撃レイがターゲットに命中するかを判定します。
        /// </summary>
        private bool CheckCurrentAttackRaycastHitTarget()
        {
            return CheckRaycastHitTarget(transform.position, _attackRange);
        }

        /// <summary>
        /// 指定位置から飛ばしたレイが、指定距離以内で最初にターゲットへ到達するかを判定します。
        /// </summary>
        private bool CheckRaycastHitTarget(Vector3 sourcePosition, float maxDistance)
        {
            if (!IsReadyForRaycast())
            {
                return false;
            }

            int hitCount = CastAndGetHitCount(sourcePosition, maxDistance);
            if (hitCount <= 0)
            {
                return false;
            }

            RaycastHit hit = FindClosestHit(hitCount);
            return hit.colliderEntityId == _targetCollider.GetEntityId();
        }

        /// <summary>
        /// 指定位置から指定距離までレイ（半径があれば球）を飛ばし、記録されたヒット数を返します。
        /// </summary>
        private int CastAndGetHitCount(Vector3 sourcePosition, float maxDistance)
        {
            Ray ray = CreateRay(sourcePosition);
            if (ray.direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return 0;
            }

            // 半径があれば太さのある球で判定し、照準が少しずれても当たるようにする。
            return _attackHitRadius > 0f
                ? Physics.SphereCastNonAlloc(ray, _attackHitRadius, _hitResults, maxDistance, _hitLayers)
                : Physics.RaycastNonAlloc(ray, _hitResults, maxDistance, _hitLayers);
        }

        /// <summary>
        /// 現在のレイキャスト結果から最も近いヒットを取得します。
        /// </summary>
        private RaycastHit FindClosestHit(int hitCount)
        {
            if (hitCount == 0)
            {
                return default;
            }

            int closestIndex = 0;
            float minDistance = _hitResults[0].distance;

            for (int i = 1; i < hitCount; i++)
            {
                float distance = _hitResults[i].distance;
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestIndex = i;
                }
            }

            return _hitResults[closestIndex];
        }

        /// <summary>
        /// ターゲット追従中は毎フレーム警告ラインを更新し、
        /// 方向固定中も拍への接近進捗だけを更新し続けます。
        /// </summary>
        private void LateUpdate()
        {
            if (_warningDisplayState == WarningDisplayState.Hidden) return;
            RecordTargetInRange();
            if (!IsReadyForLineUpdate()) return;

            if (_warningDisplayState == WarningDisplayState.Tracking)
            {
                UpdateWarningLine();
                return;
            }

            ApplyWarningDecalJustOffset();
        }

        /// <summary>
        ///     対象が今の攻撃範囲にいるかを記録する。
        /// </summary>
        private void RecordTargetInRange()
        {
            if (!IsReadyForRaycast())
            {
                return;
            }

            _rangeExitTracker.Record(CheckCurrentAttackRaycastHitTarget(), Time.time);
        }

        /// <summary>
        ///     実行時に複製したデカールのマテリアルを破棄する。
        /// </summary>
        private void OnDestroy()
        {
            if (_decalMaterial != null)
            {
                Destroy(_decalMaterial);
                _decalMaterial = null;
            }
        }

        /// <summary>
        ///     警告デカールがあれば専用マテリアルを初期化します。
        /// </summary>
        private void InitializeWarningDecal()
        {
            if (_attackWarningDecal == null)
            {
                Debug.LogWarning($"[{nameof(EnemyRaycastDetectView)}] Attack warning decal is not assigned. Warning display is disabled.", this);
                return;
            }

            if (_attackWarningDecal.material == null)
            {
                Debug.LogWarning($"[{nameof(EnemyRaycastDetectView)}] Attack warning decal material is not assigned. Warning display is disabled.", this);
                _attackWarningDecal.enabled = false;
                return;
            }

            _decalMaterial = new Material(_attackWarningDecal.material);
            _attackWarningDecal.material = _decalMaterial;
            ApplyWarningDecalColor(Color.clear);
            _attackWarningDecal.fadeFactor = 1f;
            _attackWarningDecal.enabled = false;
            _attackWarningDecal.gameObject.SetActive(true);
        }

        /// <summary>
        /// 現在のレイ情報をもとに警告ラインの位置と色を更新します。
        /// </summary>
        private void UpdateWarningLine()
        {
            Ray ray = CreateRay(transform.position);
            if (ray.direction.sqrMagnitude <= Mathf.Epsilon)
            {
                _attackWarningDecal.enabled = false;
                return;
            }

            _attackWarningDecal.gameObject.SetActive(true);
            _attackWarningDecal.enabled = true;
            _attackWarningDecal.fadeFactor = 1f;
            ApplyWarningDecalColor(_currentLineColor);
            Vector3 size = _attackWarningDecal.size;
            size.y = _attackRange;
            _attackWarningDecal.transform.rotation = Quaternion.Euler(90, Quaternion.LookRotation(ray.direction, Vector3.up).eulerAngles.y, 0);
            _attackWarningDecal.size = size;
            _attackWarningDecal.pivot = new Vector3(0, _attackRange * 0.5f, 0);
            ApplyWarningDecalJustOffset();
        }

        /// <summary>
        ///     ターゲット拍への接近進捗を警告デカールのシェーダープロパティへ適用します。
        /// </summary>
        private void ApplyWarningDecalJustOffset()
        {
            if (_decalMaterial == null || _justOffsetProvider == null)
            {
                return;
            }

            if (!_decalMaterial.HasProperty(DECAL_RATIO))
            {
                return;
            }

            _decalMaterial.SetFloat(DECAL_RATIO, _justOffsetProvider.Invoke());
        }

        /// <summary>
        /// 現在のターゲット位置、または固定方向に向かうレイを生成します。
        /// </summary>
        private Ray CreateRay(Vector3 sourcePosition)
        {
            if (ShouldUseLockedDirection(sourcePosition))
            {
                return new Ray(sourcePosition, _lockedRayDirection);
            }

            Vector3 targetPoint = GetRayTargetPoint(sourcePosition);
            Vector3 direction = targetPoint - sourcePosition;
            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return new Ray(sourcePosition, Vector3.zero);
            }

            return new Ray(sourcePosition, direction.normalized);
        }

        /// <summary>
        /// 警告ラインが固定済み方向を再利用すべきかを返します。
        /// </summary>
        private bool ShouldUseLockedDirection(Vector3 sourcePosition)
        {
            return _warningDisplayState == WarningDisplayState.Locked
                && IsEnemyOrigin(sourcePosition);
        }

        /// <summary>
        /// 警告ラインを固定表示するために現在のレイ方向を保存します。
        /// </summary>
        private bool FreezeCurrentRayDirection()
        {
            Vector3 targetPoint = GetRayTargetPoint(transform.position);
            Vector3 direction = targetPoint - transform.position;
            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                _lockedRayDirection = Vector3.zero;
                _warningDisplayState = WarningDisplayState.Hidden;
                return false;
            }

            _lockedRayDirection = direction.normalized;
            return true;
        }

        /// <summary>
        /// 警告ラインを非表示にし、保持している状態をリセットします。
        /// </summary>
        private void HideWarningInternal()
        {
            _rangeExitTracker.Reset();
            _warningDisplayState = WarningDisplayState.Hidden;
            _lockedRayDirection = Vector3.zero;

            if (_attackWarningDecal != null)
            {
                _attackWarningDecal.enabled = false;
            }
        }

        /// <summary>
        ///     警告デカールの色をシェーダープロパティへ適用します。
        /// </summary>
        /// <param name="color"> 適用色です。 </param>
        private void ApplyWarningDecalColor(Color color)
        {
            if (_decalMaterial == null)
            {
                return;
            }

            Color appliedColor = color;
            if (appliedColor.a <= 0f && color != Color.clear)
            {
                appliedColor.a = 1f;
            }
            _decalMaterial.SetColor(DECAL_COLOR, appliedColor);
            _decalMaterial.SetColor(DECAL_EMISSION, appliedColor);
        }

        /// <summary>
        /// 指定した始点がこの敵自身の位置かを返します。
        /// </summary>
        private bool IsEnemyOrigin(Vector3 sourcePosition)
        {
            return EnemyAimOriginUtility.IsEnemyOrigin(sourcePosition, transform.position);
        }

        /// <summary>
        /// レイキャストに必要な参照が初期化済みかを返します。
        /// </summary>
        private bool IsReadyForRaycast()
        {
            return _targetTransform != null && _targetCollider != null && _hitResults != null;
        }

        /// <summary>
        /// 警告ラインを更新できる状態かを返します。
        /// </summary>
        private bool IsReadyForLineUpdate()
        {
            return IsReadyForRaycast() && _attackWarningDecal != null;
        }

        /// <summary>
        /// レイの到達先として使うターゲットコライダー上の最近接点を取得します。
        /// </summary>
        private Vector3 GetRayTargetPoint(Vector3 sourcePosition)
        {
            return _targetCollider.ClosestPoint(sourcePosition);
        }

#if UNITY_EDITOR
        /// <summary>
        /// 現在の敵レイがターゲットへ届くかをデバッグ用 Gizmo で描画します。
        /// </summary>
        private void OnDrawGizmos()
        {
            if (!_initializedFlg || _targetCollider == null) return;

            Gizmos.color = CheckCurrentAttackRaycastHitTarget() ? Color.red : Color.green;
            Gizmos.DrawLine(transform.position, GetRayTargetPoint(transform.position));
        }

        /// <summary>
        /// 指定位置からターゲット位置までのデバッグ用 Gizmo 線を描画します。
        /// </summary>
        public void DrawGizmoLineToTarget(Vector3 source)
        {
            if (_targetCollider == null) return;

            Gizmos.color = Color.green;
            Gizmos.DrawLine(source, GetRayTargetPoint(source));
        }
#endif

        /// <summary>
        /// このコンポーネントが無効化された際に警告ラインを非表示にします。
        /// </summary>
        private void OnDisable()
        {
            HideWarningInternal();
        }
    }
}
