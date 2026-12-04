using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using System;

namespace KillChord.Runtime.Adaptor.InGame.Mission
{
    /// <summary>
    ///     目標ステップで個別に隠したインゲームのUIを持つStateです。最初はすべてのUIを出しています。
    /// </summary>
    public sealed class MissionHudVisibilityState
    {
        /// <summary> 出し入れするUIが変わったときに通知します。 </summary>
        public event Action OnVisibilityChanged;

        /// <summary>
        ///     UIを出しているか取得します。
        /// </summary>
        /// <param name="element"> 調べるUIです。複数を指定した場合は、すべて出しているときにtrueです。 </param>
        /// <returns> UIを出している場合はtrue。 </returns>
        public bool IsVisible(MissionHudElement element)
        {
            return (_hiddenElements & element) == MissionHudElement.None;
        }

        /// <summary>
        ///     UIを出すか隠すかを切り替えます。
        /// </summary>
        /// <param name="elements"> 切り替えるUIです。複数を組み合わせて指定できます。 </param>
        /// <param name="isVisible"> 出す場合はtrue、隠す場合はfalse。 </param>
        public void SetVisible(MissionHudElement elements, bool isVisible)
        {
            MissionHudElement next = isVisible ? _hiddenElements & ~elements : _hiddenElements | elements;
            if (next == _hiddenElements)
            {
                return;
            }

            _hiddenElements = next;
            OnVisibilityChanged?.Invoke();
        }

        /// <summary> 隠しているUI。 </summary>
        private MissionHudElement _hiddenElements;
    }
}
