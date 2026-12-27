using System;
using UnityEngine;

namespace KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     スキルの効果が続いている間の表示を出し入れするインターフェース。
    /// </summary>
    public interface IStatusVisualSpawner
    {
        /// <summary>
        ///     続く表示を出す。
        /// </summary>
        /// <param name="ownerId"> 効果を受けているキャラクターのID。 </param>
        /// <param name="type"> 表示の種類。 </param>
        /// <param name="position"> 表示する位置（足元）。 </param>
        void Show(Guid ownerId, StatusVisualType type, Vector3 position);

        /// <summary>
        ///     続く表示を消す。
        /// </summary>
        /// <param name="ownerId"> 効果を受けていたキャラクターのID。 </param>
        /// <param name="type"> 表示の種類。 </param>
        void Hide(Guid ownerId, StatusVisualType type);

        /// <summary>
        ///     一度だけの表示を再生する。
        /// </summary>
        /// <param name="ownerId"> 表示が追従するキャラクターのID。 </param>
        /// <param name="type"> 表示の種類。 </param>
        /// <param name="position"> 表示する位置（足元）。 </param>
        /// <param name="direction"> 表示を向ける水平方向。向きを持たない表示ではゼロ。 </param>
        void PlayOnce(Guid ownerId, StatusVisualType type, Vector3 position, Vector3 direction);

        /// <summary>
        ///     キャラクターに付いている表示をまとめて動かす。
        /// </summary>
        /// <param name="ownerId"> 動かすキャラクターのID。 </param>
        /// <param name="position"> キャラクターの現在位置（足元）。 </param>
        void MoveOwner(Guid ownerId, Vector3 position);

        /// <summary>
        ///     全ての表示をすぐに消す。
        /// </summary>
        void Clear();
    }
}
