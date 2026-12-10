using UnityEngine;

namespace KillChord.Training.Basics.Starters.Ch04
{
    /// <summary>
    ///     【悪い例】BadRotationGameManager.Instance を直接参照して回転する第4章の観察用コード。
    ///     <para> interface も DI も使わず具象クラスの静的参照に強結合している。意図的なアンチパターンのため [AddComponentMenu] を付けない。 </para>
    /// </summary>
    public class BadSingletonRotator : MonoBehaviour
    {
        private void Update()
        {
            if (BadRotationGameManager.Instance == null)
            {
                return;
            }

            float deltaAngle = BadRotationGameManager.Instance.RotationSpeed * Time.deltaTime;
            transform.Rotate(Vector3.up, deltaAngle, Space.Self);
        }
    }
}
