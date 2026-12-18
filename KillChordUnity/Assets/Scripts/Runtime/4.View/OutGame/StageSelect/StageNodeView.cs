using KillChord.Runtime.Adaptor.OutGame.StageSelect;
using KillChord.Runtime.View.OutGame.Navigation;
using KillChord.Runtime.View.OutGame.Screen;
using System;
using UnityEngine.UIElements;

namespace KillChord.Runtime.View.OutGame.StageSelect
{
    /// <summary>
    ///     ステージツリー上の1ノードを表す View クラス。
    ///     クリック時に OutGameUIEvent へ選択イベントを通知します。
    /// </summary>
    public sealed class StageNodeView : IStageNodeViewModel, IDisposable
    {
        /// <summary>
        ///     StageNodeView を初期化します。
        /// </summary>
        /// <param name="root"> このノードに対応する VisualElement。</param>
        /// <param name="nodeIndex"> ノードの ID。クリック時の通知に使用。</param>
        /// <param name="outGameUIEvent"> UI イベント管理クラス。</param>
        public StageNodeView(VisualElement root, int nodeIndex, OutGameUIEvent outGameUIEvent)
        {
            _root = root;
            _nodeId = nodeIndex;
            _outGameUIEvent = outGameUIEvent;

            _root.AddToClassList(CLASS_SELECT_SOUND);
            _root.MakeNavigable();
            _activationRegistration = _root.RegisterActivation(HandleActivationHandler);
        }

        /// <summary>
        ///     ノードの解放状態に合わせて表示を更新します。
        /// </summary>
        /// <param name="status"> View 向けのステージ状態。</param>
        public void UpdateStatus(StageStatusView status)
        {
            _root.RemoveFromClassList(CLASS_LOCKED);
            _root.RemoveFromClassList(CLASS_UNLOCKED);
            _root.RemoveFromClassList(CLASS_CLEARED);
            _root.RemoveFromClassList(CLASS_DEMO_LOCKED);

            // 状態に応じた USS クラスを適用する
            switch (status)
            {
                case StageStatusView.Locked:
                    _root.AddToClassList(CLASS_LOCKED);
                    _root.SetEnabled(false);
                    break;
                case StageStatusView.Unlocked:
                    _root.AddToClassList(CLASS_UNLOCKED);
                    _root.SetEnabled(true);
                    break;
                case StageStatusView.Cleared:
                    _root.AddToClassList(CLASS_CLEARED);
                    _root.SetEnabled(true);
                    break;
                case StageStatusView.DemoLocked:
                    _root.AddToClassList(CLASS_DEMO_LOCKED);
                    // 体験版範囲外でもステージ情報の閲覧（タップして詳細表示）は許可し、出撃側で制限する。
                    _root.SetEnabled(true);
                    break;
            }
        }

        /// <summary>
        ///     リソースを解放します。
        /// </summary>
        public void Dispose()
        {
            _activationRegistration.Dispose();
        }

        /// <summary> このノードの要素を取得します。初期フォーカスの設定に使用します。 </summary>
        public VisualElement RootElement => _root;

        /// <summary>
        ///     ノードが作動したときの処理。
        /// </summary>
        private void HandleActivationHandler()
        {
            _outGameUIEvent.OnStageNodeSelected?.Invoke(_nodeId);
        }

        private const string CLASS_LOCKED = "stage-node--locked";
        private const string CLASS_UNLOCKED = "stage-node--unlocked";
        private const string CLASS_CLEARED = "stage-node--cleared";
        private const string CLASS_DEMO_LOCKED = "stage-node--demo-locked";
        private const string CLASS_SELECT_SOUND = "ui-se-select";

        private readonly VisualElement _root;
        private readonly int _nodeId;
        private readonly OutGameUIEvent _outGameUIEvent;
        private readonly IDisposable _activationRegistration;
    }
}
