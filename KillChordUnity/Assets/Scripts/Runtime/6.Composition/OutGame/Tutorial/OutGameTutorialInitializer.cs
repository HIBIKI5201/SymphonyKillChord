using KillChord.Runtime.Adaptor.Persistent.Load;
using KillChord.Runtime.Composition.Bootstrap;
using KillChord.Runtime.Composition.OutGame.Bootstrap;
using KillChord.Runtime.Domain.Persistent.Savedata;
using KillChord.Runtime.InfraStructure.Persistent.Savedata;
using KillChord.Runtime.View.OutGame.Screen;
using KillChord.Runtime.View.OutGame.Tutorial;
using SymphonyFramework.PartituraModule;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.Composition.OutGame.Tutorial
{
    /// <summary>
    ///     アウトゲームチュートリアルの開始条件を判定し、実行ライフサイクルを管理します。
    /// </summary>
    [AddComponentMenu("KillChord/Initializer/Tutorial/OutGameTutorialInitializer")]
    [NoAutoStaticsCleanup]
    public sealed partial class OutGameTutorialInitializer : OutGameInitializationModuleBase
    {
        /// <summary> モジュール名です。 </summary>
        public override string ModuleName => nameof(OutGameTutorialInitializer);

        /// <summary> 実行順です。 </summary>
        public override int Order => 150;

        /// <summary> ホーム画面で順番に案内するチュートリアル手順です。 </summary>
        private static readonly HomeTutorialStep[] HOME_TUTORIAL_STEPS =
        {
            new HomeTutorialStep(
                "StageSelect",
                "ui.home_tutorial.stage_select",
                "ここから出撃するステージを選んで戦闘に挑みます。"),
            new HomeTutorialStep(
                "SkillTree",
                "ui.home_tutorial.skill_tree",
                "研究を進めて新しいスキルや強化を解放できます。"),
            new HomeTutorialStep(
                "SkillBuild",
                "ui.home_tutorial.skill_build",
                "解放したスキルを組み合わせて武装を改造します。"),
            new HomeTutorialStep(
                "OptionIcon",
                "ui.home_tutorial.option",
                "音量や操作方法などの各種設定を変更できます。"),
        };

        private OutGameUIEvent _outGameUIEvent;
        private LoadingScreenController _loadingScreenController;
        private TutorialOverlayView _activeOverlayView;
        /// <summary> ホーム画面の表示要素を提供するViewです。 </summary>
        private HomeScreenView _homeScreenView;
        /// <summary> 各画面を初めて開いたときの案内です。 </summary>
        private OutGameScreenGuideRunner _screenGuideRunner;
        private SaveData _loadedSaveData;
        private bool _isWaitingForLoadingCompleted;
        private bool _isTutorialRunning;
        private bool _isForceCompleteRequested;
        private bool _isInitialized;

        /// <summary>
        ///     チュートリアル進行状況をロードします。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        /// <returns> ロードに成功した場合はtrueです。 </returns>
        public override async UniTask<bool> ResourceLoadAsync(
            CancellationToken cancellationToken)
        {
            _loadedSaveData = SaveDataManuscript.IsLoaded()
                ? SaveDataManuscript.Get()
                : await SaveDataManuscript.LoadAsync(cancellationToken);
            return _loadedSaveData != null;
        }

        /// <summary>
        ///     アウトゲーム共通サービスとの依存を解決します。
        /// </summary>
        /// <returns> 依存解決に成功した場合はtrueです。 </returns>
        public override bool Build()
        {
            _outGameUIEvent = ServiceLookup.GetOrNull<OutGameUIEvent>();
            if (_outGameUIEvent == null)
            {
                Debug.LogError(
                    $"[{nameof(OutGameTutorialInitializer)}] {nameof(OutGameUIEvent)}を取得できませんでした。",
                    this);
                return false;
            }

            _outGameUIEvent.OnHomeTutorialForceCompleteRequested +=
                HandleHomeTutorialForceCompleteRequested;
            Partitura.TryGet(out _loadingScreenController);
            Partitura.TryGet(out HomeScreenView homeScreenView);
            _homeScreenView = homeScreenView;

            // 研究・改造・作戦の各画面を初めて開いたときの案内をつなぐ。
            Partitura.TryGet(out SkillTreeScreenView skillTreeScreenView);
            Partitura.TryGet(out SkillBuildScreenView skillBuildScreenView);
            Partitura.TryGet(out StageSelectScreenView stageSelectScreenView);
            _screenGuideRunner?.Dispose();
            _screenGuideRunner = new OutGameScreenGuideRunner(
                _loadedSaveData,
                skillTreeScreenView,
                skillBuildScreenView,
                stageSelectScreenView,
                destroyCancellationToken);
            _isInitialized = true;
            return true;
        }

        /// <summary>
        ///     OutGameのロード完了後にチュートリアル開始処理を予約します。
        /// </summary>
        /// <returns> 開始処理を予約できた場合はtrueです。 </returns>
        public override bool Ready()
        {
            if (!_isInitialized)
            {
                return false;
            }

            StartTutorialAfterLoading();
            return true;
        }

        /// <summary>
        ///     イベント購読と保持した参照を解放します。
        /// </summary>
        public override void Shutdown()
        {
            UnsubscribeLoadingCompleted();
            if (_outGameUIEvent != null)
            {
                _outGameUIEvent.OnHomeTutorialForceCompleteRequested -=
                    HandleHomeTutorialForceCompleteRequested;
            }

            _screenGuideRunner?.Dispose();
            _screenGuideRunner = null;
            _outGameUIEvent = null;
            _loadingScreenController = null;
            _activeOverlayView = null;
            _homeScreenView = null;
            _loadedSaveData = null;
            _isTutorialRunning = false;
            _isForceCompleteRequested = false;
            _isInitialized = false;
        }

        /// <summary>
        ///     OutGameのロード完了通知を受けてチュートリアルを開始します。
        /// </summary>
        /// <param name="isSuccess"> ロードに成功した場合はtrueです。 </param>
        private void HandleLoadingCompleted(bool isSuccess)
        {
            UnsubscribeLoadingCompleted();
            if (isSuccess)
            {
                _ = StartHomeTutorialAsync();
            }
        }

        /// <summary>
        ///     体験版のタイマー満了などにより、進行中のホームチュートリアルを完了扱いで終了させる要求を処理します。
        /// </summary>
        private void HandleHomeTutorialForceCompleteRequested()
        {
            if (!_isTutorialRunning || _isForceCompleteRequested)
            {
                return;
            }

            _isForceCompleteRequested = true;
            _activeOverlayView?.ForceCompleteCurrentStep();
        }

        /// <summary>
        ///     ロード状態に応じて開始するか、完了通知を待ちます。
        /// </summary>
        private void StartTutorialAfterLoading()
        {
            if (_loadingScreenController == null || !_loadingScreenController.IsLoading)
            {
                _ = StartHomeTutorialAsync();
                return;
            }

            _loadingScreenController.OnLoadingCompleted += HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = true;

            // 状態確認とイベント購読の間にロードが完了した場合にも開始を取りこぼさない。
            if (!_loadingScreenController.IsLoading)
            {
                UnsubscribeLoadingCompleted();
                _ = StartHomeTutorialAsync();
            }
        }

        /// <summary>
        ///     ホームチュートリアルを開始し、実体の完了後に進行状態を保存します。
        /// </summary>
        private async UniTask StartHomeTutorialAsync()
        {
            // バトルのチュートリアルを終えていて、全体のチュートリアルが未完了のときだけ始める。
            if (!_isInitialized
                || _isTutorialRunning
                || _loadedSaveData == null
                || _loadedSaveData.Tutorial.Phase < TutorialPhase.BattleCompleted
                || _loadedSaveData.Tutorial.IsTutorialCompleted)
            {
                return;
            }

            _isForceCompleteRequested = false;
            _isTutorialRunning = true;
            try
            {
                // 開始を記録してから、ホーム画面のチュートリアルを進める。
                if (_loadedSaveData.Tutorial.StartHome())
                {
                    await SaveDataManuscript.SaveAsync(destroyCancellationToken);
                }

                _outGameUIEvent.OnHomeTutorialStarted?.Invoke();
                await RunHomeTutorialAsync(destroyCancellationToken);

                // 完了を記録して通知する。
                if (_loadedSaveData.Tutorial.Complete())
                {
                    await SaveDataManuscript.SaveAsync(destroyCancellationToken);
                }

                _outGameUIEvent.OnHomeTutorialCompleted?.Invoke();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                _isTutorialRunning = false;
            }
        }

        /// <summary>
        ///     ホームチュートリアル本体を実行します。
        ///     Home画面のボタンを順番にハイライトし、決定入力ごとに次へ進みます。
        /// </summary>
        /// <param name="cancellationToken"> キャンセルトークンです。 </param>
        private async Task RunHomeTutorialAsync(CancellationToken cancellationToken)
        {
            if (_homeScreenView == null)
            {
                return;
            }

            // オーバーレイを作り、各ステップの対象を順に案内する。
            TutorialOverlayView overlayView = new TutorialOverlayView(_homeScreenView.OutGameRootElement);
            _activeOverlayView = overlayView;
            try
            {
                foreach (HomeTutorialStep step in HOME_TUTORIAL_STEPS)
                {
                    if (_isForceCompleteRequested)
                    {
                        break;
                    }

                    // 対象が見つからないステップは飛ばす。
                    VisualElement target = _homeScreenView.FindTutorialTarget(step.TargetElementName);
                    if (target == null)
                    {
                        Debug.LogWarning(
                            $"[{nameof(OutGameTutorialInitializer)}] チュートリアル対象 {step.TargetElementName} が見つかりませんでした。",
                            this);
                        continue;
                    }

                    await overlayView.ShowStepAsync(
                        target, step.MessageEntry, step.FallbackMessage, cancellationToken);

                    if (_isForceCompleteRequested)
                    {
                        break;
                    }
                }

                // すべてのステップを終えたらオーバーレイを閉じる。
                await overlayView.HideAsync(cancellationToken);
            }
            finally
            {
                _activeOverlayView = null;
                overlayView.Dispose();

                // オーバーレイは開始時のフォーカスへ戻すが、開始がホーム画面の初期フォーカスより
                // 先になると戻り先が無いか別のボタンになるため、ホーム画面の既定のフォーカスを取り直す。
                // シーンを離れて中断したときは、Shutdownで参照を手放した後にここへ来るため、戻さない。
                _homeScreenView?.RestoreFocus();
            }
        }

        /// <summary>
        ///     ロード完了イベントの購読を解除します。
        /// </summary>
        private void UnsubscribeLoadingCompleted()
        {
            if (!_isWaitingForLoadingCompleted || _loadingScreenController == null)
            {
                return;
            }

            _loadingScreenController.OnLoadingCompleted -= HandleLoadingCompleted;
            _isWaitingForLoadingCompleted = false;
        }

        /// <summary>
        ///     ホームチュートリアルの1手順を表します。
        /// </summary>
        private readonly struct HomeTutorialStep
        {
            /// <summary>
            ///     ホームチュートリアルの1手順を初期化します。
            /// </summary>
            /// <param name="targetElementName"> 対象要素の名前です。 </param>
            /// <param name="messageEntry"> 表示する説明文のUICommonのキーです。 </param>
            /// <param name="fallbackMessage"> 翻訳を取得できない場合の説明文です。 </param>
            public HomeTutorialStep(string targetElementName, string messageEntry, string fallbackMessage)
            {
                TargetElementName = targetElementName;
                MessageEntry = messageEntry;
                FallbackMessage = fallbackMessage;
            }

            /// <summary> 対象要素の名前を取得します。 </summary>
            public string TargetElementName { get; }

            /// <summary> 表示する説明文のUICommonのキーを取得します。 </summary>
            public string MessageEntry { get; }

            /// <summary> 翻訳を取得できない場合の説明文を取得します。 </summary>
            public string FallbackMessage { get; }
        }
    }
}
