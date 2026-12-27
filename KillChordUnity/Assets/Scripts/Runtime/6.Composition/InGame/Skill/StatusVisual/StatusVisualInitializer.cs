using KillChord.Runtime.Adaptor.InGame.Skill.StatusVisual;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Player;
using KillChord.Runtime.Composition.InGame.Target;
using KillChord.Runtime.View.InGame.Skill.StatusVisual;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.Skill.StatusVisual
{
    /// <summary>
    ///     スキルの効果が続いている間の表示（バリア・強化・弱体化）を組み立てるモジュール。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Skill/StatusVisualInitializer")]
    public sealed class StatusVisualInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(StatusVisualInitializer);

        /// <summary> 実行順です。プレイヤーとターゲットのモジュールより後に組み立てます。 </summary>
        public override int Order => MODULE_ORDER;

        /// <summary>
        ///     プレイヤーと敵の状態を見るPresenterを組み立て、更新を始める。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (_spawner == null || _loopView == null)
            {
                Debug.LogError(
                    $"[{nameof(StatusVisualInitializer)}] {nameof(_spawner)} または {nameof(_loopView)} が未設定です。",
                    this);
                return false;
            }

            PlayerModuleContainer playerModuleContainer = ServiceLookup.GetOrNull<PlayerModuleContainer>();
            if (playerModuleContainer == null)
            {
                Debug.LogError($"[{nameof(StatusVisualInitializer)}] {nameof(PlayerModuleContainer)} が見つかりません。", this);
                return false;
            }

            TargetSystemModuleContainer targetSystemContainer = ServiceLookup.GetOrNull<TargetSystemModuleContainer>();
            if (targetSystemContainer == null)
            {
                Debug.LogError($"[{nameof(StatusVisualInitializer)}] {nameof(TargetSystemModuleContainer)} が見つかりません。", this);
                return false;
            }

            Transform playerTransform = playerModuleContainer.PlayerView.transform;
            _presenter = new StatusVisualPresenter(
                playerModuleContainer.PlayerEntity,
                () => playerTransform.position,
                targetSystemContainer.TargetSystemViewModel,
                targetSystemContainer.TargetEntityRegistry,
                _spawner);
            _loopView.Initialize(_presenter);
            return true;
        }

        /// <summary>
        ///     更新を止め、表示を全て消す。
        /// </summary>
        public override void Shutdown()
        {
            if (_loopView != null)
            {
                _loopView.Initialize(null);
            }

            _presenter?.Dispose();
            _presenter = null;
        }

        private const int MODULE_ORDER = 510;

        [SerializeField, Tooltip("表示の生成と追従を行うSpawnerです。")]
        private StatusVisualSpawner _spawner;

        [SerializeField, Tooltip("表示を毎フレーム更新するViewです。")]
        private StatusVisualLoopView _loopView;

        private StatusVisualPresenter _presenter;
    }
}
