using KillChord.Runtime.Adaptor.InGame.UI;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Target;
using KillChord.Runtime.View.InGame.UI;
using KillChord.Runtime.Composition.Bootstrap;
using SymphonyFramework.PartituraModule;
using UnityEngine;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     ロックオン中の敵HP HUDに関するクラスの生成と依存関係の解決を行う初期化クラス。
    /// </summary>
    [AddComponentMenu("KillChord/Composition/UI/HUDEnemyHealthInitializer")]
    public sealed class HUDEnemyHealthInitializer : InGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(HUDEnemyHealthInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 650;

        /// <summary>
        ///     ターゲットモジュールへ結合して敵HP HUDを構築する。
        /// </summary>
        /// <returns> 成功した場合はtrue。 </returns>
        public override bool Ready()
        {
            if (_view == null)
            {
                Debug.LogError($"[{nameof(HUDEnemyHealthInitializer)}] {nameof(_view)} がアサインされていません。", this);
                return false;
            }

            TargetSystemModuleContainer targetSystemModuleContainer = ServiceLookup.GetOrNull<TargetSystemModuleContainer>();
            if (targetSystemModuleContainer == null)
            {
                Debug.LogError($"[{nameof(HUDEnemyHealthInitializer)}] {nameof(TargetSystemModuleContainer)} が見つかりません。", this);
                return false;
            }

            // HUDの位置計算には、シーンの依存として登録されたメインカメラを使う。
            SceneDependencyModuleContainer sceneDependencyContainer = ServiceLookup.GetOrNull<SceneDependencyModuleContainer>();
            if (sceneDependencyContainer == null || sceneDependencyContainer.MainCamera == null)
            {
                Debug.LogError($"[{nameof(HUDEnemyHealthInitializer)}] メインカメラを取得できません。", this);
                return false;
            }

            _viewModel = new HUDEnemyHealthViewModel(sceneDependencyContainer.MainCamera);
            _view.Bind(_viewModel);
            _presenter = new HUDEnemyHealthPresenter(targetSystemModuleContainer.TargetSystemController, _viewModel);
            _view.OnUpdate += _presenter.Update;

            return true;
        }

        /// <summary>
        ///     ビューの更新イベントからプレゼンターの購読を解除し、ViewModelを破棄する。
        /// </summary>
        public override void Shutdown()
        {
            if (_view != null && _presenter != null)
            {
                _view.OnUpdate -= _presenter.Update;
            }

            _viewModel?.Dispose();
            _viewModel = null;
            _presenter = null;
        }

        [SerializeField, Tooltip("ロックオン中の敵HPを表示する View コンポーネント。")]
        private HUDEnemyHealthView _view;

        private HUDEnemyHealthViewModel _viewModel;
        private HUDEnemyHealthPresenter _presenter;

        /// <summary>
        ///     終了処理を経ずに破棄された場合も、購読を残さないよう終了する。
        /// </summary>
        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
