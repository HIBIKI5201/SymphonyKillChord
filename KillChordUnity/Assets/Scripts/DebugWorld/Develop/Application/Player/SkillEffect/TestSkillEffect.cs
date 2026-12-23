using KillChord.Runtime.Domain.Player;
using UnityEngine;

namespace KillChord.Runtime.Application.Player.SkillEffect
{
    /// <summary>
    ///     スキルの効果をテストするためのクラス。
    /// </summary>
    public class TestSkillEffect : SkillBase
    {
        /// <summary>
        ///     テスト用にスキルの実行をログへ出す。
        /// </summary>
        /// <param name="context"> スキル効果の実行情報です。 </param>
        public override void Execute(in SkillEffectContext context)
        {
            Debug.Log("TestSkillEffect executed!");
            // ここにスキルの効果を実装する
        }
    }
}
