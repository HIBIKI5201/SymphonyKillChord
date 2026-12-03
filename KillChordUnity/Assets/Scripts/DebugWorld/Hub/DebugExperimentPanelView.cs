using KillChord.Runtime.Domain.Persistent.Experiment;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KillChord.DebugWorld.Hub
{
    /// <summary>
    ///     裏世界のハブ画面に、ゲージ注視の改善案を切り替える欄を組み立てるViewクラスです。
    ///     試遊でプランナーが、同じビルドで案の有無を比べるために使います。
    ///     オン・オフの案はチェックボックス、複数から1つ選ぶ案はプルダウン、数値はスライダーで切り替えます。
    /// </summary>
    public sealed class DebugExperimentPanelView : IDisposable
    {
        /// <summary>
        ///     ルート要素の右側に、改善案の切り替え欄を組み立てます。
        /// </summary>
        /// <param name="rootElement"> 欄を置くルート要素です。 </param>
        /// <param name="settings"> 今の設定です。 </param>
        public DebugExperimentPanelView(VisualElement rootElement, GaugeGazeExperimentSettings settings)
        {
            if (rootElement == null) { throw new ArgumentNullException(nameof(rootElement)); }

            _settings = settings;
            _panel = CreatePanel();
            _panel.Add(CreateHeader(HEADER_TEXT, HEADER_FONT_SIZE));

            ScrollView scrollView = new(ScrollViewMode.Vertical);
            scrollView.style.flexGrow = 1f;
            _panel.Add(scrollView);

            Foldout gameplaySection = CreateSection(GAMEPLAY_SECTION_TEXT);
            AddToggles(gameplaySection, GAMEPLAY_FEATURES);
            scrollView.Add(gameplaySection);

            Foldout lookSection = CreateSection(LOOK_SECTION_TEXT);
            _stepsDropdown = CreateStepsDropdown();
            lookSection.Add(_stepsDropdown);
            _ringDropdown = CreateRingDropdown();
            lookSection.Add(_ringDropdown);
            AddToggles(lookSection, LOOK_FEATURES);
            scrollView.Add(lookSection);

            Foldout recoverySection = CreateSection(RECOVERY_SECTION_TEXT);
            recoverySection.Add(CreateNote(RECOVERY_NOTE_TEXT));
            _attackRecoverySlider = CreateRecoverySlider(
                ATTACK_RECOVERY_LABEL_TEXT,
                MAX_ATTACK_RECOVERY_BEATS,
                _settings.AttackRecoveryBeats);
            _moveRecoverySlider = CreateRecoverySlider(
                MOVE_RECOVERY_LABEL_TEXT,
                MAX_MOVE_RECOVERY_BEATS,
                _settings.MoveRecoveryBeats);
            recoverySection.Add(_attackRecoverySlider);
            recoverySection.Add(_moveRecoverySlider);
            scrollView.Add(recoverySection);

            _resetButton = new Button(HandleResetClicked) { text = RESET_TEXT };
            _resetButton.style.fontSize = FIELD_FONT_SIZE;
            _resetButton.style.marginTop = SECTION_MARGIN;
            _panel.Add(_resetButton);

            _stepsDropdown.RegisterValueChangedCallback(HandleStepsChanged);
            _ringDropdown.RegisterValueChangedCallback(HandleRingChanged);
            _attackRecoverySlider.RegisterValueChangedCallback(HandleRecoveryChanged);
            _moveRecoverySlider.RegisterValueChangedCallback(HandleRecoveryChanged);

            rootElement.Add(_panel);
        }

        /// <summary> 切り替えた後の設定を通知します。 </summary>
        public event Action<GaugeGazeExperimentSettings> OnSettingsChanged;

        /// <summary>
        ///     組み立てた欄を取り除きます。
        /// </summary>
        public void Dispose()
        {
            for (int i = 0; i < _toggles.Count; i++)
            {
                _toggles[i].Toggle.UnregisterValueChangedCallback(_toggles[i].Callback);
            }

            _toggles.Clear();
            _stepsDropdown.UnregisterValueChangedCallback(HandleStepsChanged);
            _ringDropdown.UnregisterValueChangedCallback(HandleRingChanged);
            _attackRecoverySlider.UnregisterValueChangedCallback(HandleRecoveryChanged);
            _moveRecoverySlider.UnregisterValueChangedCallback(HandleRecoveryChanged);
            _resetButton.clicked -= HandleResetClicked;
            _panel.RemoveFromHierarchy();
            OnSettingsChanged = null;
        }

        private const string HEADER_TEXT = "ゲージ注視の改善案（試遊）";
        private const string GAMEPLAY_SECTION_TEXT = "戦闘とゲージの案";
        private const string LOOK_SECTION_TEXT = "リズムUIの見た目（見比べ用）";
        private const string RECOVERY_SECTION_TEXT = "硬直の長さ";
        private const string RECOVERY_NOTE_TEXT = "「移動・回避・硬直の調整」が有効なときに使います。0はアセットの値のままです。";
        private const string STEPS_LABEL_TEXT = "1小節の分割数";
        private const string RING_LABEL_TEXT = "リングの形";
        private const string ATTACK_RECOVERY_LABEL_TEXT = "攻撃硬直（拍）";
        private const string MOVE_RECOVERY_LABEL_TEXT = "移動硬直（拍）";
        private const string USE_ASSET_SUFFIX_TEXT = "：アセットの値";
        private const string RESET_TEXT = "全ての案を既定に戻す";
        private const string DEFAULT_STEPS_TEXT = "既定（細かいバー）";
        private const string STEPS_TEXT_FORMAT = "{0}段階";
        private const int HEADER_FONT_SIZE = 28;
        private const int SECTION_FONT_SIZE = 24;
        private const int FIELD_FONT_SIZE = 22;
        private const int NOTE_FONT_SIZE = 18;
        private const float PANEL_WIDTH = 560f;
        private const float PANEL_MARGIN = 24f;
        private const float PANEL_PADDING = 16f;
        private const float HEADER_MARGIN_BOTTOM = 12f;
        private const float SECTION_MARGIN = 8f;
        private const float MAX_ATTACK_RECOVERY_BEATS = 1f;
        private const float MAX_MOVE_RECOVERY_BEATS = 1.5f;

        /// <summary> 硬直のスライダーで、値を丸める幅（拍）です。 </summary>
        private const float RECOVERY_BEATS_STEP = 0.05f;

        private static readonly Color PANEL_COLOR = new(0f, 0f, 0f, 0.6f);
        private static readonly Color NOTE_COLOR = new(1f, 1f, 1f, 0.7f);

        /// <summary> 選べる1小節の分割数です。0は既定の細かいバーです。 </summary>
        private static readonly int[] STEP_OPTIONS = { 0, 8, 12, 16, 24, 32, 48 };

        /// <summary> 選べるリングの形と表示名です。Noneはリングを出しません。 </summary>
        private static readonly (GaugeGazeExperimentFeature Ring, string Label)[] RING_OPTIONS =
        {
            (GaugeGazeExperimentFeature.None, "なし（バーのゲージ）"),
            (GaugeGazeExperimentFeature.LargeRing, "旧UIを大きく"),
            (GaugeGazeExperimentFeature.ScreenEdgeRing, "画面の外周"),
            (GaugeGazeExperimentFeature.HalfScreenEdgeRing, "外周の半周（左右から）"),
        };

        /// <summary> 戦闘とゲージの欄に並べる案と表示名です。 </summary>
        private static readonly (GaugeGazeExperimentFeature Feature, string Label)[] GAMEPLAY_FEATURES =
        {
            (GaugeGazeExperimentFeature.SkillJustBonus, "スキル入力のJustボーナス"),
            (GaugeGazeExperimentFeature.JustOnlyCombo, "Justのときだけ増えるコンボ"),
            (GaugeGazeExperimentFeature.SkillGaugeEmphasis, "スキルゲージをリズムゲージの上に"),
            (GaugeGazeExperimentFeature.GaugeWaveReduction, "ゲージの波を小さく"),
            (GaugeGazeExperimentFeature.MovementTuning, "移動・回避・硬直の調整"),
            (GaugeGazeExperimentFeature.OneBarGauge, "1小節のゲージとタイムアウト"),
            (GaugeGazeExperimentFeature.StandingWave, "波を立てたままにし、タイムアウトで戻す"),
            (GaugeGazeExperimentFeature.ClockTutorial, "時計型UIのチュートリアル（攻撃の後にリズムゲージ）"),
        };

        /// <summary> 見た目の欄に、プルダウンと一緒に並べるオン・オフの案と表示名です。 </summary>
        private static readonly (GaugeGazeExperimentFeature Feature, string Label)[] LOOK_FEATURES =
        {
            (GaugeGazeExperimentFeature.CenteredGauge, "ゲージを画面の中央に"),
            (GaugeGazeExperimentFeature.InwardGauge, "外側から内側へ伸びるゲージ"),
            (GaugeGazeExperimentFeature.JustBarDesign, "Justのバーを特別なデザインに"),
        };

        private readonly VisualElement _panel;
        private readonly DropdownField _stepsDropdown;
        private readonly DropdownField _ringDropdown;
        private readonly Slider _attackRecoverySlider;
        private readonly Slider _moveRecoverySlider;
        private readonly Button _resetButton;
        private readonly List<int> _stepChoices = new();
        private readonly List<(Toggle Toggle, GaugeGazeExperimentFeature Feature, EventCallback<ChangeEvent<bool>> Callback)> _toggles = new();
        private GaugeGazeExperimentSettings _settings;

        /// <summary>
        ///     切り替えられた案を設定に反映し、通知します。
        /// </summary>
        /// <param name="feature"> 切り替えた案です。 </param>
        /// <param name="isEnabled"> 有効にした場合はtrue。 </param>
        private void HandleToggleChanged(GaugeGazeExperimentFeature feature, bool isEnabled)
        {
            ApplySettings(_settings.WithFeature(feature, isEnabled));
        }

        /// <summary>
        ///     選ばれた分割数を設定に反映し、通知します。
        /// </summary>
        /// <param name="evt"> 選択の変更イベントです。 </param>
        private void HandleStepsChanged(ChangeEvent<string> evt)
        {
            int index = _stepsDropdown.index;
            if (index < 0 || index >= _stepChoices.Count)
            {
                return;
            }

            ApplySettings(_settings.WithGaugeStepsPerBar(_stepChoices[index]));
        }

        /// <summary>
        ///     選ばれたリングの形を設定に反映し、通知します。
        /// </summary>
        /// <param name="evt"> 選択の変更イベントです。 </param>
        private void HandleRingChanged(ChangeEvent<string> evt)
        {
            int index = _ringDropdown.index;
            if (index < 0 || index >= RING_OPTIONS.Length)
            {
                return;
            }

            ApplySettings(_settings.WithRing(RING_OPTIONS[index].Ring));
        }

        /// <summary>
        ///     硬直のスライダーの値を丸めて設定に反映し、通知します。
        /// </summary>
        /// <param name="evt"> 値の変更イベントです。 </param>
        private void HandleRecoveryChanged(ChangeEvent<float> evt)
        {
            float attackRecoveryBeats = RoundRecoveryBeats(_attackRecoverySlider.value);
            float moveRecoveryBeats = RoundRecoveryBeats(_moveRecoverySlider.value);
            GaugeGazeExperimentSettings settings = _settings.WithRecoveryBeats(attackRecoveryBeats, moveRecoveryBeats);
            if (settings.Equals(_settings))
            {
                // 丸めた値が変わらないときは、スライダーの表示だけを揃える。
                SyncFields();
                return;
            }

            ApplySettings(settings);
        }

        /// <summary>
        ///     全ての案を既定に戻し、通知します。
        /// </summary>
        private void HandleResetClicked()
        {
            ApplySettings(GaugeGazeExperimentSettings.CreateDefault());
        }

        /// <summary>
        ///     設定を差し替え、全ての欄を合わせてから通知します。
        /// </summary>
        /// <param name="settings"> 新しい設定です。 </param>
        private void ApplySettings(GaugeGazeExperimentSettings settings)
        {
            _settings = settings;
            SyncFields();
            OnSettingsChanged?.Invoke(_settings);
        }

        /// <summary>
        ///     全ての欄の表示を、今の設定に合わせます。
        /// </summary>
        private void SyncFields()
        {
            for (int i = 0; i < _toggles.Count; i++)
            {
                _toggles[i].Toggle.SetValueWithoutNotify(_settings.IsEnabled(_toggles[i].Feature));
            }

            EnsureStepChoice(_settings.GaugeStepsPerBar);
            _stepsDropdown.SetValueWithoutNotify(_stepsDropdown.choices[_stepChoices.IndexOf(_settings.GaugeStepsPerBar)]);
            _ringDropdown.SetValueWithoutNotify(_ringDropdown.choices[FindRingIndex(_settings.GetRing())]);
            _attackRecoverySlider.SetValueWithoutNotify(_settings.AttackRecoveryBeats);
            _moveRecoverySlider.SetValueWithoutNotify(_settings.MoveRecoveryBeats);
            UpdateRecoveryLabel(_attackRecoverySlider, ATTACK_RECOVERY_LABEL_TEXT, _settings.AttackRecoveryBeats);
            UpdateRecoveryLabel(_moveRecoverySlider, MOVE_RECOVERY_LABEL_TEXT, _settings.MoveRecoveryBeats);
        }

        /// <summary>
        ///     硬直のスライダーの表示名に、アセットの値を使っているかを出します。
        /// </summary>
        /// <param name="slider"> 表示名を変えるスライダーです。 </param>
        /// <param name="label"> 元の表示名です。 </param>
        /// <param name="beats"> 今の硬直（拍）です。0はアセットの値です。 </param>
        private static void UpdateRecoveryLabel(Slider slider, string label, float beats)
        {
            slider.label = beats <= GaugeGazeExperimentSettings.USE_ASSET_RECOVERY_BEATS
                ? label + USE_ASSET_SUFFIX_TEXT
                : label;
        }

        /// <summary>
        ///     オン・オフの案ごとのチェックボックスを欄に並べます。
        /// </summary>
        /// <param name="section"> 並べる先の欄です。 </param>
        /// <param name="features"> 並べる案と表示名です。 </param>
        private void AddToggles(VisualElement section, (GaugeGazeExperimentFeature Feature, string Label)[] features)
        {
            for (int i = 0; i < features.Length; i++)
            {
                (GaugeGazeExperimentFeature feature, string label) = features[i];
                Toggle toggle = new(label) { value = _settings.IsEnabled(feature) };
                ApplyFieldStyle(toggle);
                EventCallback<ChangeEvent<bool>> callback = evt => HandleToggleChanged(feature, evt.newValue);
                toggle.RegisterValueChangedCallback(callback);
                _toggles.Add((toggle, feature, callback));
                section.Add(toggle);
            }
        }

        /// <summary>
        ///     1小節の分割数を選ぶプルダウンを作ります。
        /// </summary>
        /// <returns> 作ったプルダウンです。 </returns>
        private DropdownField CreateStepsDropdown()
        {
            List<string> labels = new();
            for (int i = 0; i < STEP_OPTIONS.Length; i++)
            {
                _stepChoices.Add(STEP_OPTIONS[i]);
                labels.Add(FormatSteps(STEP_OPTIONS[i]));
            }

            DropdownField dropdown = new(STEPS_LABEL_TEXT, labels, 0);
            ApplyFieldStyle(dropdown);
            int index = EnsureStepChoice(_settings.GaugeStepsPerBar, dropdown);
            dropdown.SetValueWithoutNotify(dropdown.choices[index]);
            return dropdown;
        }

        /// <summary>
        ///     リングの形を選ぶプルダウンを作ります。
        /// </summary>
        /// <returns> 作ったプルダウンです。 </returns>
        private DropdownField CreateRingDropdown()
        {
            List<string> labels = new();
            for (int i = 0; i < RING_OPTIONS.Length; i++)
            {
                labels.Add(RING_OPTIONS[i].Label);
            }

            DropdownField dropdown = new(RING_LABEL_TEXT, labels, FindRingIndex(_settings.GetRing()));
            ApplyFieldStyle(dropdown);
            return dropdown;
        }

        /// <summary>
        ///     保存されていた分割数が選択肢にない場合は、選択肢に足します。
        /// </summary>
        /// <param name="stepsPerBar"> 選ぶ分割数です。 </param>
        /// <param name="dropdown"> 足す先のプルダウンです。nullなら作り終えた分割数のプルダウンです。 </param>
        /// <returns> 分割数の選択肢の位置です。 </returns>
        private int EnsureStepChoice(int stepsPerBar, DropdownField dropdown = null)
        {
            int index = _stepChoices.IndexOf(stepsPerBar);
            if (index >= 0)
            {
                return index;
            }

            DropdownField target = dropdown ?? _stepsDropdown;
            _stepChoices.Add(stepsPerBar);
            List<string> labels = new(target.choices) { FormatSteps(stepsPerBar) };
            target.choices = labels;
            return _stepChoices.Count - 1;
        }

        /// <summary>
        ///     リングの形の選択肢の位置を探します。
        /// </summary>
        /// <param name="ring"> 今のリングの案です。 </param>
        /// <returns> 選択肢の位置です。見つからない場合は「なし」の位置です。 </returns>
        private static int FindRingIndex(GaugeGazeExperimentFeature ring)
        {
            for (int i = 0; i < RING_OPTIONS.Length; i++)
            {
                if (RING_OPTIONS[i].Ring == ring)
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>
        ///     分割数の表示名を作ります。
        /// </summary>
        /// <param name="stepsPerBar"> 1小節の分割数です。 </param>
        /// <returns> 表示名です。 </returns>
        private static string FormatSteps(int stepsPerBar)
        {
            return stepsPerBar <= GaugeGazeExperimentSettings.DEFAULT_GAUGE_STEPS_PER_BAR
                ? DEFAULT_STEPS_TEXT
                : string.Format(STEPS_TEXT_FORMAT, stepsPerBar);
        }

        /// <summary>
        ///     硬直（拍）を決めるスライダーを作ります。
        /// </summary>
        /// <param name="label"> 表示名です。 </param>
        /// <param name="maxBeats"> 選べる一番長い硬直（拍）です。 </param>
        /// <param name="beats"> 今の硬直（拍）です。0はアセットの値です。 </param>
        /// <returns> 作ったスライダーです。 </returns>
        private static Slider CreateRecoverySlider(string label, float maxBeats, float beats)
        {
            Slider slider = new(label, GaugeGazeExperimentSettings.USE_ASSET_RECOVERY_BEATS, maxBeats)
            {
                showInputField = true,
            };
            slider.SetValueWithoutNotify(beats);
            UpdateRecoveryLabel(slider, label, beats);
            ApplyFieldStyle(slider);
            return slider;
        }

        /// <summary>
        ///     硬直（拍）を、スライダーで選びやすい幅に丸めます。
        /// </summary>
        /// <param name="beats"> 丸める前の値です。 </param>
        /// <returns> 丸めた値です。 </returns>
        private static float RoundRecoveryBeats(float beats)
        {
            return Mathf.Round(beats / RECOVERY_BEATS_STEP) * RECOVERY_BEATS_STEP;
        }

        /// <summary>
        ///     画面の右側に、上から下まで使う欄を作ります。
        /// </summary>
        /// <returns> 作った欄です。 </returns>
        private static VisualElement CreatePanel()
        {
            VisualElement panel = new();
            panel.style.position = Position.Absolute;
            panel.style.right = PANEL_MARGIN;
            panel.style.top = PANEL_MARGIN;
            panel.style.bottom = PANEL_MARGIN;
            panel.style.width = PANEL_WIDTH;
            panel.style.paddingLeft = PANEL_PADDING;
            panel.style.paddingRight = PANEL_PADDING;
            panel.style.paddingTop = PANEL_PADDING;
            panel.style.paddingBottom = PANEL_PADDING;
            panel.style.backgroundColor = PANEL_COLOR;
            return panel;
        }

        /// <summary>
        ///     畳める見出し付きの欄を作ります。
        /// </summary>
        /// <param name="text"> 見出しの文字です。 </param>
        /// <returns> 作った欄です。 </returns>
        private static Foldout CreateSection(string text)
        {
            Foldout section = new() { text = text, value = true };
            section.style.fontSize = SECTION_FONT_SIZE;
            section.style.color = Color.white;
            section.style.marginBottom = SECTION_MARGIN;
            return section;
        }

        /// <summary>
        ///     欄の見出しを作ります。
        /// </summary>
        /// <param name="text"> 見出しの文字です。 </param>
        /// <param name="fontSize"> 文字の大きさです。 </param>
        /// <returns> 作った見出しです。 </returns>
        private static Label CreateHeader(string text, int fontSize)
        {
            Label header = new(text);
            header.style.fontSize = fontSize;
            header.style.color = Color.white;
            header.style.marginBottom = HEADER_MARGIN_BOTTOM;
            return header;
        }

        /// <summary>
        ///     欄の補足を作ります。
        /// </summary>
        /// <param name="text"> 補足の文字です。 </param>
        /// <returns> 作った補足です。 </returns>
        private static Label CreateNote(string text)
        {
            Label note = new(text);
            note.style.fontSize = NOTE_FONT_SIZE;
            note.style.color = NOTE_COLOR;
            note.style.whiteSpace = WhiteSpace.Normal;
            return note;
        }

        /// <summary>
        ///     入力欄の文字の大きさと色を揃えます。
        /// </summary>
        /// <param name="field"> 揃える入力欄です。 </param>
        private static void ApplyFieldStyle(VisualElement field)
        {
            field.style.fontSize = FIELD_FONT_SIZE;
            field.style.color = Color.white;
        }
    }
}
