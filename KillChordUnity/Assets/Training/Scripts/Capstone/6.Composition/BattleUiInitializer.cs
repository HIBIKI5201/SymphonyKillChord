using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using KillChord.Training.Capstone.Adaptor;
using KillChord.Training.Capstone.View;
using SymphonyFramework.PartituraModule;
using UnityEngine;

namespace KillChord.Training.Capstone.Composition
{
    /// <summary>
    ///     画面（Adaptor・View）を組み立て、戦闘の処理とつないで動かし始める。
    /// </summary>
    [AddComponentMenu("KillChord/Training/Capstone/" + nameof(BattleUiInitializer))]
    public sealed class BattleUiInitializer : BattleInitializerBase
    {
        /// <inheritdoc />
        public override int Order => ORDER;

        /// <inheritdoc />
        public override UniTask<bool> InitializeAsync(CancellationToken cancellationToken)
        {
            // 戦闘の処理が無いと動かないため、取得できなければ初期化の失敗にする。
            if (!Partitura.TryGet(out BattleModuleContainer container))
            {
                Debug.LogError($"[{nameof(BattleUiInitializer)}] 戦闘の処理が登録されていません。", this);
                return UniTask.FromResult(false);
            }

            Build(container);
            _coordinator.ShowTitle();
            RunLoopAsync(cancellationToken).Forget();
            return UniTask.FromResult(true);
        }

        /// <inheritdoc />
        public override void Shutdown()
        {
            _lifecycle?.RemoveAll();

            while (_disposables.Count > 0)
            {
                _disposables.Pop().Dispose();
            }
        }

        private const int ORDER = 10;

        [SerializeField, Tooltip("戦闘画面の UI。")]
        private BattleHudView _hudView;

        [SerializeField, Tooltip("タイトルと勝利の画面。")]
        private ScreenOverlayView _overlayView;

        [SerializeField, Tooltip("プレイヤーの城の表示。")]
        private CastleView _playerCastleView;

        [SerializeField, Tooltip("敵の城の表示。")]
        private CastleView _enemyCastleView;

        [SerializeField, Tooltip("ミニオンの表示を作るクラス。")]
        private CharacterViewSpawner _characterSpawner;

        private readonly Stack<IDisposable> _disposables = new();
        private CharacterLifecycleFactory _lifecycle;
        private BattleScreenCoordinator _coordinator;

        /// <summary>
        ///     画面に必要なものを生成し、つなぐ。
        /// </summary>
        /// <param name="container"> 戦闘の処理。 </param>
        private void Build(BattleModuleContainer container)
        {
            UnitSpawnSignal spawnSignal = new();
            ScreenTransitionSignal transitionSignal = new();
            CharacterPositionSignal positionSignal = new();

            CharacterRegistry registry = new();
            _lifecycle = new CharacterLifecycleFactory(_characterSpawner, registry, positionSignal);

            BattleHudAssembler hudAssembler = new(_hudView, _playerCastleView, _enemyCastleView);
            _disposables.Push(hudAssembler);
            BattleHudPresenter hudPresenter = hudAssembler.Build(container.QueryService, spawnSignal);

            ScreenStateViewModel screenViewModel = new();
            _disposables.Push(screenViewModel);
            _overlayView.Bind(screenViewModel, transitionSignal);

            _disposables.Push(new UnitSpawnController(spawnSignal, container.SpawnUnitUseCase, _lifecycle));
            _disposables.Push(new CharacterPositionController(positionSignal, container.UpdatePositionUseCase));

            _coordinator = new BattleScreenCoordinator(
                transitionSignal,
                screenViewModel,
                new GameFlowController(container.StartBattleUseCase, _lifecycle),
                hudPresenter,
                registry,
                _lifecycle,
                container.TickSystem,
                container.QueryService);
            _disposables.Push(_coordinator);
        }

        /// <summary>
        ///     シーンが終わるまで、毎フレーム画面の進行を呼ぶ。
        /// </summary>
        /// <param name="cancellationToken"> シーンが終わったときに中断するためのトークン。 </param>
        /// <returns> 完了を待つ UniTask。 </returns>
        private async UniTask RunLoopAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                _coordinator.Tick();
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            }
        }
    }
}
