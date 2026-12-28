using KillChord.Runtime.Adaptor.Persistent.Achievement;
using KillChord.Runtime.View.OutGame.Navigation;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.Achievement
{
    /// <summary>
    ///     実績画面の一覧に並べる、実績1件分のカード。
    /// </summary>
    public sealed class AchievementCardElement : VisualElement
    {
        /// <summary>
        ///     表示内容からカードを作る。
        /// </summary>
        /// <param name="item"> 実績1件分の表示内容。 </param>
        public AchievementCardElement(AchievementItemDto item)
        {
            AddToClassList(USS_CLASS_NAME);
            EnableInClassList(UNLOCKED_CLASS_NAME, item.IsUnlocked);

            Add(new TrophyIconElement());

            VisualElement body = new() { pickingMode = PickingMode.Ignore };
            body.AddToClassList(BODY_CLASS_NAME);
            body.Add(CreateLabel(item.DisplayName, NAME_CLASS_NAME));
            body.Add(CreateLabel(item.ConditionText, CONDITION_CLASS_NAME));
            if (item.IsProgressVisible)
            {
                body.Add(CreateProgress(item.CurrentCount, item.TargetCount));
            }

            Add(body);
            Add(CreateLabel(item.StateText, STATE_CLASS_NAME));

            // コントローラーで下の行までスクロールできるよう、フォーカスの対象にする。
            this.MakeNavigable();
        }

        private const string USS_CLASS_NAME = "achievement-card";
        private const string UNLOCKED_CLASS_NAME = "achievement-card--unlocked";
        private const string BODY_CLASS_NAME = "achievement-card-body";
        private const string NAME_CLASS_NAME = "achievement-card-name";
        private const string CONDITION_CLASS_NAME = "achievement-card-condition";
        private const string STATE_CLASS_NAME = "achievement-card-state";
        private const string PROGRESS_ROW_CLASS_NAME = "achievement-card-progress-row";
        private const string PROGRESS_LABEL_CLASS_NAME = "achievement-card-progress-label";
        private const string BAR_CLASS_NAME = "achievement-bar";
        private const string BAR_FILL_CLASS_NAME = "achievement-bar-fill";

        /// <summary>
        ///     マウス操作を受け取らないラベルを作る。
        /// </summary>
        /// <param name="text"> 表示する文。 </param>
        /// <param name="className"> 付けるUSSクラス名。 </param>
        /// <returns> 作ったラベル。 </returns>
        private static Label CreateLabel(string text, string className)
        {
            Label label = new(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        /// <summary>
        ///     段階型の実績の、進み具合のバーと数を作る。
        /// </summary>
        /// <param name="currentCount"> 現在の値。 </param>
        /// <param name="targetCount"> 目標値。 </param>
        /// <returns> バーと数を並べた要素。 </returns>
        private static VisualElement CreateProgress(int currentCount, int targetCount)
        {
            VisualElement row = new() { pickingMode = PickingMode.Ignore };
            row.AddToClassList(PROGRESS_ROW_CLASS_NAME);

            VisualElement bar = new() { pickingMode = PickingMode.Ignore };
            bar.AddToClassList(BAR_CLASS_NAME);
            VisualElement fill = new() { pickingMode = PickingMode.Ignore };
            fill.AddToClassList(BAR_FILL_CLASS_NAME);
            fill.style.width = Length.Percent(100f * currentCount / targetCount);
            bar.Add(fill);

            row.Add(bar);
            row.Add(CreateLabel($"{currentCount} / {targetCount}", PROGRESS_LABEL_CLASS_NAME));
            return row;
        }
    }
}
