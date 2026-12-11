using KillChord.Runtime.Adaptor.InGame.Skill;
using KillChord.Runtime.Composition.InGame.Bootstrap;
using KillChord.Runtime.Composition.InGame.Mission;
using KillChord.Runtime.Composition.InGame.Sequence;
using KillChord.Runtime.Domain.InGame.Mission.StepEntryAction;
using KillChord.Runtime.Domain.InGame.Music;
using KillChord.Runtime.Domain.InGame.Skill;
using KillChord.Runtime.Domain.Persistent.Experiment;
using KillChord.Runtime.InfraStructure.Persistent.Experiment;
using KillChord.Runtime.View.InGame.Mission;
using KillChord.Runtime.View.InGame.Music;
using KillChord.Runtime.View.InGame.Skill;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using KillChord.Runtime.View.InGame.Skill.SkillUI;

namespace KillChord.Runtime.Composition.InGame.UI
{
    /// <summary>
    ///     装備中スキルをコマンド全拍付きの一覧として表示するUIを初期化するクラス。
    ///     リズムGUI下部の <see cref="Skill.SkillInputProgressUIInitializer"/>（次の1拍のみ表示）や
    ///     クロスヘア用UIとは独立した、常時表示の一覧UIを担当する。
    /// </summary>
    [AddComponentMenu("KillChord/Composition/UI/SkillListUIInitializer")]
    public sealed class SkillListUIInitializer : InGameInitializationModuleBase
    {
        /// <inheritdoc/>
        public override string ModuleName => nameof(SkillListUIInitializer);

        /// <summary> スキルの一覧を並べる親のRectTransformです。試遊の案で、ゲージを動かす先の基準にします。 </summary>
        public RectTransform RowRect => _rowRoot as RectTransform;

        /// <inheritdoc/>
        public override int Order => 441;

        /// <inheritdoc/>
        public override bool Build()
        {
            if (_uiConfig == null)
            {
                Debug.LogError($"[{nameof(SkillListUIInitializer)}] {nameof(_uiConfig)} が未設定です。", this);
                return false;
            }
            if (_rowViewPrefab == null || _stepViewPrefab == null || _rowRoot == null)
            {
                Debug.LogError($"[{nameof(SkillListUIInitializer)}] Prefabまたは配置先Transformが未設定です。", this);
                return false;
            }

            _viewSetting = _uiConfig.Create();

            GaugeGazeExperimentSettings experimentSettings = new GaugeGazeExperimentSettingsStore().Load();
            // 試遊の案：スキルの一覧をリズムゲージの上に置いて目立たせる。
            _isEmphasisEnabled = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.SkillGaugeEmphasis);
            // 試遊の案：スキル入力のJustボーナスが有効なら、Justと効果の割合を出す行Prefabに入れ替える。
            _isJustBonusRowEnabled = experimentSettings.IsEnabled(GaugeGazeExperimentFeature.SkillJustBonus);
            if (_isJustBonusRowEnabled && _justBonusRowViewPrefab == null)
            {
                Debug.LogWarning($"[{nameof(SkillListUIInitializer)}] Justボーナス用の行Prefabが未設定のため、通常の行Prefabを使います。", this);
            }
            Partitura.Register(this, LifetimeEnum.Scene);
            _isRegistered = true;

            return true;
        }

        /// <inheritdoc/>
        public override bool Ready()
        {
            // 目標ステップで個別に隠せるよう、ミッションの状態と結合する。
            _visibilityViewModel?.Dispose();
            _visibilityViewModel = MissionHudVisibilityBinding.BindOrNull(_rowRoot, MissionHudElement.SkillList);
            return true;
        }

        /// <inheritdoc/>
        public override void Shutdown()
        {
            _visibilityViewModel?.Dispose();
            _visibilityViewModel = null;
            if (_isRegistered)
                Partitura.Unregister(this);
        }

        /// <summary>
        ///     スキル定義データを指定し、一覧へ表示する1スキル分の行を生成する。
        /// </summary>
        /// <param name="definition"> 対象のスキル定義。 </param>
        /// <param name="skillIcon"> 行に表示するスキルアイコン。未設定の場合はnull。 </param>
        /// <returns> 生成した行View。 </returns>
        public ISkillInputProgressRowView CreateSkillListRow(SkillDefinition definition, Sprite skillIcon)
        {
            PlaceAboveGaugeIfNeeded();
            SkillListRowView rowView = InstantiateRowView();
            rowView.SetTimeProvider(BattlePlayTimeProvider.Create());
            rowView.Initialize(_viewSetting.AnimationSetting, skillIcon);

            SkillListStepView[] stepViews = new SkillListStepView[definition.SkillPattern.Signatures.Length];
            for (int i = 0; i < definition.SkillPattern.Signatures.Length; i++)
            {
                BeatType beatType = definition.SkillPattern.Signatures[i];
                SkillListStepView stepView = Instantiate(_stepViewPrefab, rowView.StepRoot);
                stepView.transform.SetAsLastSibling();
                SkillBeatVisualSetting setting = _viewSetting.GetSetting((int)beatType);
                stepView.Initialize(setting, _viewSetting.AnimationSetting);
                stepViews[i] = stepView;
            }

            rowView.SetSteps(stepViews);
            return rowView;
        }

        [SerializeField, Tooltip("拍子ごとのアイコン・色設定。他UIと同じアセットを流用可。")]
        private SkillInputProgressUIConfig _uiConfig;
        [SerializeField, Tooltip("1スキル分の行Prefab。")]
        private SkillListRowView _rowViewPrefab;
        [SerializeField, Tooltip("試遊の案（スキル入力のJustボーナス）が有効なときに使う行Prefab。Justと効果の割合を出すViewが付いた差分Prefabを設定する。")]
        private SkillListJustBonusView _justBonusRowViewPrefab;
        [SerializeField, Tooltip("コマンド1拍分のPrefab。")]
        private SkillListStepView _stepViewPrefab;
        [SerializeField, Tooltip("行を並べる親Transform。")]
        private Transform _rowRoot;
        [SerializeField, Tooltip("試遊の案（スキルゲージをリズムゲージの上に置く）で、位置の基準にするリズムゲージ。")]
        private RhythmGuideBarView _rhythmGuideView;
        [SerializeField, Tooltip("試遊の案で、リズムゲージの上端とスキルの一覧の下端の間に空ける余白（キャンバスの単位）。ゲージ上の拍子アイコンと重ならない大きさにする。")]
        private float _emphasisGap = 90f;

        private SkillInputProgressViewSetting _viewSetting;
        private bool _isRegistered;
        private bool _isEmphasisEnabled;
        private bool _isJustBonusRowEnabled;
        /// <summary> 目標ステップで一覧を隠すViewModel。ミッションが無い場合はnull。 </summary>
        private HudElementVisibilityViewModel _visibilityViewModel;

        /// <summary>
        ///     試遊の案に合わせた行Prefabから、1スキル分の行を生成する。
        /// </summary>
        /// <returns> 生成した行Viewです。 </returns>
        private SkillListRowView InstantiateRowView()
        {
            if (_isJustBonusRowEnabled && _justBonusRowViewPrefab != null)
            {
                SkillListJustBonusView justBonusView = Instantiate(_justBonusRowViewPrefab, _rowRoot);
                if (justBonusView.TryGetComponent(out SkillListRowView justBonusRowView))
                {
                    return justBonusRowView;
                }

                Debug.LogWarning($"[{nameof(SkillListUIInitializer)}] Justボーナス用の行Prefabに {nameof(SkillListRowView)} がないため、通常の行Prefabを使います。", this);
                Destroy(justBonusView.gameObject);
            }

            return Instantiate(_rowViewPrefab, _rowRoot);
        }
        private bool _isPlacedAboveGauge;

        /// <summary>
        ///     試遊の案が有効なら、最初の行を作るときに一覧をリズムゲージの上へ動かす。
        ///     ゲージを画面の中央へ動かす案は後の初期化で動くため、行を作る時点の位置を基準にする。
        /// </summary>
        private void PlaceAboveGaugeIfNeeded()
        {
            if (!_isEmphasisEnabled || _isPlacedAboveGauge)
            {
                return;
            }

            _isPlacedAboveGauge = true;
            if (_rhythmGuideView == null || _rowRoot is not RectTransform rowRect)
            {
                Debug.LogWarning($"[{nameof(SkillListUIInitializer)}] リズムゲージかスキルの一覧のRectTransformがないため、一覧を動かせません。", this);
                return;
            }

            SkillGuideProgressLayout.PlaceAbove(rowRect, (RectTransform)_rhythmGuideView.transform, _emphasisGap);
        }

    }
}
