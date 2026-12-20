using KillChord.Runtime.Adaptor.InGame.Skill;
using KillChord.Runtime.View.InGame.Music;
using LitMotion;
using LitMotion.Extensions;
using System;
using UnityEngine;
using UnityEngine.UI;
using KillChord.Runtime.Adaptor.InGame.Skill.SkillUI;

namespace KillChord.Runtime.View.InGame.Skill.SkillUI
{
    /// <summary>
    ///     リズムGUI下部に表示するスキル入力進行UIのView。
    ///     常に「未入力時は走り出し、入力中は次の1拍」のアイコンだけを、
    ///     RhythmGuideBarViewの同じ拍のジャストタイミング位置に左右対称に表示する。
    ///     クールダウン中はゲージで進捗を示す。
    /// </summary>
    [AddComponentMenu("KillChord/View/Skill/SkillGuideProgressView")]
    public sealed class SkillGuideProgressView : MonoBehaviour, ISkillInputProgressRowView
    {
        /// <summary>
        ///     初期化処理。
        /// </summary>
        /// <param name="stepSettings"> スキルパターンの各拍子に対応する表示設定（Signatures順）。 </param>
        /// <param name="animationSetting"> アニメーション設定。 </param>
        /// <param name="rhythmGuideView"> ジャストタイミング位置の参照元となるリズムガイドView。未設定の場合はX座標を更新しない。 </param>
        /// <param name="skillIcon"> この行が担当するスキルのアイコン。未設定の場合はnull。 </param>
        public void Initialize(
            SkillBeatVisualSetting[] stepSettings,
            SkillInputProgressAnimationSetting animationSetting,
            RhythmGuideBarView rhythmGuideView,
            Sprite skillIcon)
        {
            _stepSettings = stepSettings ?? throw new ArgumentNullException(nameof(stepSettings));
            _animationSetting = animationSetting ?? throw new ArgumentNullException(nameof(animationSetting));
            _rhythmGuideView = rhythmGuideView;
            if (_rhythmGuideView != null)
            {
                _rhythmGuideView.OnLayoutChanged += HandleLayoutChangedHandler;
            }
            _baseLocalScale = _leftIconImage.rectTransform.localScale;
            _baseLocalEulerAngleZ = _leftIconImage.rectTransform.localEulerAngles.z;

            // スキルアイコンは入力進捗によらず不変のため、初期化時に一度だけ適用する。
            ApplySkillIcon(skillIcon);

            // ジャストタイミング位置が確定するまでは、誤った位置が見えてしまわないようアイコン・背景ごと隠す。
            // リズムガイド未設定（X座標追従を使わない構成）の場合は待たずにそのまま表示する。
            _isPositioned = _rhythmGuideView == null;
            ApplyVisibility();
            ApplyStep(0);

            SetCooldownFillAmount(1f);
        }

        /// <summary>
        ///     クールダウン表示に使う現在時刻の取得元を設定する。
        ///     ポーズ中に止まる戦闘の時計を渡すと、ポーズ中はゲージが進まない。
        /// </summary>
        /// <param name="getCurrentTime"> 現在時刻（秒）を返す関数。nullなら実時間を使う。 </param>
        public void SetTimeProvider(Func<float> getCurrentTime)
        {
            _getCurrentTime = getCurrentTime;
        }

        /// <summary>
        ///     拍子アイコンの大きさに倍率を掛ける。<see cref="Initialize"/> より前に呼ぶ。
        ///     スキルゲージをリズムゲージより目立たせる試遊の案で使う。
        /// </summary>
        /// <param name="multiplier"> 掛ける倍率です。 </param>
        public void MultiplyIconScale(float multiplier)
        {
            _leftIconImage.rectTransform.localScale *= multiplier;
            _rightIconImage.rectTransform.localScale *= multiplier;
        }

        /// <inheritdoc />
        public void SetVisible(bool visible)
        {
            _isDisplayAllowed = visible;
            ApplyVisibility();
        }

        /// <inheritdoc />
        public void UpdateSteps(in SkillInputProgressUpdateDTO dto)
        {
            if (dto.PatternMatchCount < 0 || dto.PatternMatchCount > _stepSettings.Length)
            {
                Debug.LogError(
                    $"[{nameof(SkillGuideProgressView)}] 入力進捗とスキルの拍子パターン定義が整合していません。入力進捗：{dto.PatternMatchCount}, 拍子パターン長：{_stepSettings.Length}",
                    this);
                return;
            }

            bool isProgressReset = !dto.SkillTriggeredFlg && dto.PatternMatchCount < _patternMatchCount;
            bool isProgressAdvanced = !dto.SkillTriggeredFlg && dto.PatternMatchCount > _patternMatchCount;

            if (dto.SkillTriggeredFlg)
            {
                ApplyStep(0);
                ProcessSkillTriggered(dto);
            }
            else if (isProgressReset)
            {
                ApplyStep(0);
                PlayResetShakeAnimation();
            }
            else if (isProgressAdvanced)
            {
                ApplyStep(dto.PatternMatchCount);
                PlayAppearAnimation();
            }

            _patternMatchCount = dto.PatternMatchCount;
        }

        /// <summary>
        ///     リズムガイドの位置が取れるまで、表示位置の設定を毎フレーム再試行する。
        /// </summary>
        private void Update()
        {
            // RhythmGuideBarViewのゾーンデータは実プレイ開始後まで構築されないため、
            // Initialize時点では位置取得に失敗しうる。取得できるまで毎フレーム再試行する。
            if (_isPositioned || _stepSettings == null)
            {
                return;
            }
            RefreshIconPosition(_displayedStepIndex);
        }

        /// <summary>
        ///     クールダウン中であれば、クールダウン表示を更新する。
        /// </summary>
        private void FixedUpdate()
        {
            if (!_isSkillCoolingDown)
            {
                return;
            }

            float cooldownDuration = _skillReadyTimestamp - _skillTriggeredTimestamp;
            if (cooldownDuration <= 0)
            {
                SetCooldownFillAmount(1);
                ProcessSkillReady();
                return;
            }

            float fillAmount = (GetCurrentTime() - _skillTriggeredTimestamp) / cooldownDuration;
            if (fillAmount >= 1)
            {
                SetCooldownFillAmount(1);
                ProcessSkillReady();
            }
            else
            {
                SetCooldownFillAmount(fillAmount);
            }
        }

        /// <summary>
        ///     リズムガイドのレイアウト変更イベントの購読を解除する。
        /// </summary>
        private void OnDestroy()
        {
            if (_rhythmGuideView != null)
            {
                _rhythmGuideView.OnLayoutChanged -= HandleLayoutChangedHandler;
            }
            _appearMotion.TryCancel();
            _resetShakeMotion.TryCancel();
        }

        /// <summary>
        ///     画面幅やゲージ全長の変更後も、現在の入力対象アイコンを追従させる。
        /// </summary>
        private void HandleLayoutChangedHandler()
        {
            RefreshIconPosition(_displayedStepIndex);
        }

        /// <summary>
        ///     指定インデックスの拍に合わせて、左右のアイコンを対称なジャストタイミング位置へ移動する。
        ///     表示するSprite自体はスキルアイコンで固定のため、ここでは位置のみを更新する。
        /// </summary>
        /// <param name="index"> 表示するSignaturesのインデックス。 </param>
        private void ApplyStep(int index)
        {
            _displayedStepIndex = index;
            RefreshIconPosition(index);
        }

        /// <summary>
        ///     指定インデックスの拍子アイコンのX座標を、ジャストタイミング位置に合わせて更新する。
        ///     RhythmGuideBarViewのゾーンデータがまだ構築されていない場合は何もしない。
        /// </summary>
        /// <param name="index"> 表示するSignaturesのインデックス。 </param>
        private void RefreshIconPosition(int index)
        {
            if (_rhythmGuideView == null || index < 0 || index >= _stepSettings.Length)
            {
                return;
            }

            SkillBeatVisualSetting setting = _stepSettings[index];
            if (!_rhythmGuideView.TryGetJustTimingXPosition(setting.BeatType, out float xPosition)
                || !_rhythmGuideView.TryGetBeatRange(
                    setting.BeatType,
                    out float rangeCenter,
                    out float inputRangeWidth))
            {
                return;
            }

            SetAnchoredX(_leftIconImage.rectTransform, -xPosition);
            SetAnchoredX(_rightIconImage.rectTransform, xPosition);
            UpdateInputRange(_leftInputRangeImage, -rangeCenter, inputRangeWidth, setting.BeatType);
            UpdateInputRange(_rightInputRangeImage, rangeCenter, inputRangeWidth, setting.BeatType);

            if (!_isPositioned)
            {
                _isPositioned = true;
                ApplyVisibility();
            }
        }

        /// <summary>
        ///     位置確定済みかつ表示許可がある場合のみ、アイコンとクールダウン背景を表示する。
        /// </summary>
        private void ApplyVisibility()
        {
            bool visible = _isPositioned && _isDisplayAllowed;
            _leftIconImage.enabled = visible;
            _rightIconImage.enabled = visible;
            _leftInputRangeImage.enabled = visible;
            _rightInputRangeImage.enabled = visible;

            if (_cooldownBackgroundImage == null)
            {
                return;
            }
            for (int i = 0; i < _cooldownBackgroundImage.Length; i++)
            {
                _cooldownBackgroundImage[i].enabled = visible;
            }
        }

        /// <summary>
        ///     この行が担当するスキルのアイコンを適用する。
        ///     アイコン用Imageを持たないPrefab構成でも動作するよう、未設定時は何もしない。
        /// </summary>
        /// <param name="skillIcon"> 適用するスキルアイコン。未設定の場合はnull。 </param>
        private void ApplySkillIcon(Sprite skillIcon)
        {
            _leftIconImage.sprite = skillIcon;
            _rightIconImage.sprite = skillIcon;
        }

        /// <summary>
        ///     RectTransformのX座標のみを設定する。
        /// </summary>
        private static void SetAnchoredX(RectTransform rectTransform, float x)
        {
            Vector2 anchoredPosition = rectTransform.anchoredPosition;
            anchoredPosition.x = x;
            rectTransform.anchoredPosition = anchoredPosition;
        }

        /// <summary>
        ///     スキル入力受付範囲を示す横帯の位置・幅・拍色を更新する。
        /// </summary>
        /// <param name="inputRangeImage"> 更新対象の横帯。 </param>
        /// <param name="xPosition"> 横帯の中心X座標。 </param>
        /// <param name="width"> 入力受付範囲の表示幅。 </param>
        /// <param name="beatType"> 横帯へ適用する拍種。 </param>
        private void UpdateInputRange(Image inputRangeImage, float xPosition, float width, int beatType)
        {
            SetAnchoredX(inputRangeImage.rectTransform, xPosition);
            inputRangeImage.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);

            if (_rhythmGuideView.TryGetBeatColor(beatType, out Color beatColor))
            {
                inputRangeImage.color = beatColor;
            }
        }

        /// <summary>
        ///     アイコン出現時の拡大と左右回転アニメーションを再生する。
        /// </summary>
        private void PlayAppearAnimation()
        {
            // 再生中のモーションを止め、アイコンの形を元に戻してから再生する。
            _appearMotion.TryCancel();
            ResetIconTransforms();

            // 左右のアイコンを拡大と回転で弾ませる。
            Vector3 scaleStrength = _baseLocalScale * (_animationSetting.InputSuccessScaleMultiplier - 1f);
            _appearMotion = LSequence.Create()
                .Join(LMotion.Punch.Create(_baseLocalScale, scaleStrength, _animationSetting.InputSuccessDuration)
                    .WithEase(_animationSetting.InputSuccessEase)
                    .WithFrequency(1)
                    .BindToLocalScale(_leftIconImage.rectTransform))
                .Join(LMotion.Punch.Create(_baseLocalScale, scaleStrength, _animationSetting.InputSuccessDuration)
                    .WithEase(_animationSetting.InputSuccessEase)
                    .WithFrequency(1)
                    .BindToLocalScale(_rightIconImage.rectTransform))
                .Join(LMotion.Punch.Create(_baseLocalEulerAngleZ, _animationSetting.InputSuccessRotationAngle, _animationSetting.InputSuccessDuration)
                    .WithEase(_animationSetting.InputSuccessEase)
                    .WithFrequency(_animationSetting.InputSuccessRotationFrequency)
                    .WithDampingRatio(_animationSetting.InputSuccessRotationDampingRatio)
                    .BindToLocalEulerAnglesZ(_leftIconImage.rectTransform))
                .Join(LMotion.Punch.Create(_baseLocalEulerAngleZ, _animationSetting.InputSuccessRotationAngle, _animationSetting.InputSuccessDuration)
                    .WithEase(_animationSetting.InputSuccessEase)
                    .WithFrequency(_animationSetting.InputSuccessRotationFrequency)
                    .WithDampingRatio(_animationSetting.InputSuccessRotationDampingRatio)
                    .BindToLocalEulerAnglesZ(_rightIconImage.rectTransform))
                .Run(sequence => sequence.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
        }

        /// <summary>
        ///     入力リセット時の横揺れアニメーションを再生する。
        ///     X座標はジャストタイミング位置を保持する必要があるため、位置ではなく回転の揺れで表現する。
        /// </summary>
        private void PlayResetShakeAnimation()
        {
            _resetShakeMotion.TryCancel();
            ResetIconTransforms();

            _resetShakeMotion = LSequence.Create()
                .Join(LMotion.Punch.Create(_baseLocalEulerAngleZ, _animationSetting.ResetShakeDistance, _animationSetting.ResetShakeDuration)
                    .WithEase(_animationSetting.ResetShakeEase)
                    .WithFrequency(_animationSetting.ResetShakeFrequency)
                    .WithDampingRatio(_animationSetting.ResetShakeDampingRatio)
                    .BindToLocalEulerAnglesZ(_leftIconImage.rectTransform))
                .Join(LMotion.Punch.Create(_baseLocalEulerAngleZ, _animationSetting.ResetShakeDistance, _animationSetting.ResetShakeDuration)
                    .WithEase(_animationSetting.ResetShakeEase)
                    .WithFrequency(_animationSetting.ResetShakeFrequency)
                    .WithDampingRatio(_animationSetting.ResetShakeDampingRatio)
                    .BindToLocalEulerAnglesZ(_rightIconImage.rectTransform))
                .Run(sequence => sequence.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
        }

        /// <summary>
        ///     アイコンのスケール・回転を初期状態へ戻す（X座標はジャストタイミング位置を保持するため触れない）。
        /// </summary>
        private void ResetIconTransforms()
        {
            _leftIconImage.rectTransform.localScale = _baseLocalScale;
            _rightIconImage.rectTransform.localScale = _baseLocalScale;

            Vector3 leftEuler = _leftIconImage.rectTransform.localEulerAngles;
            leftEuler.z = _baseLocalEulerAngleZ;
            _leftIconImage.rectTransform.localEulerAngles = leftEuler;

            Vector3 rightEuler = _rightIconImage.rectTransform.localEulerAngles;
            rightEuler.z = _baseLocalEulerAngleZ;
            _rightIconImage.rectTransform.localEulerAngles = rightEuler;
        }

        /// <summary>
        ///     スキル発動時の処理。
        /// </summary>
        /// <param name="dto"></param>
        private void ProcessSkillTriggered(in SkillInputProgressUpdateDTO dto)
        {
            _isSkillCoolingDown = true;
            _skillTriggeredTimestamp = dto.CurrentTimestamp;
            _skillReadyTimestamp = dto.SkillReadyTimestamp;
            SetCooldownFillAmount(0);
        }

        /// <summary>
        ///     スキルクールダウン終了時の処理。
        /// </summary>
        private void ProcessSkillReady()
        {
            _isSkillCoolingDown = false;
        }

        /// <summary>
        ///     クールダウンゲージのfillAmountを設定する。背景未設定の場合は何もしない。
        /// </summary>
        /// <param name="fillAmount"> 設定するfillAmount。 </param>
        private void SetCooldownFillAmount(float fillAmount)
        {
            if (_cooldownBackgroundImage == null || _cooldownBackgroundImage.Length <= 0)
            {
                return;
            }
            for (int i = 0; i < _cooldownBackgroundImage.Length; i++)
            {
                _cooldownBackgroundImage[i].fillAmount = 1f - fillAmount;
            }
        }

        [SerializeField, Tooltip("左側に表示する拍子アイコンのImage。")]
        private Image _leftIconImage;
        [SerializeField, Tooltip("右側に表示する拍子アイコンのImage。")]
        private Image _rightIconImage;
        [SerializeField, Tooltip("左側に表示するスキル入力受付範囲の横帯。")]
        private Image _leftInputRangeImage;
        [SerializeField, Tooltip("右側に表示するスキル入力受付範囲の横帯。")]
        private Image _rightInputRangeImage;
        [SerializeField, Tooltip("クールダウンを表現するための背景。未設定の場合はクールダウン表示なし。")]
        private Image[] _cooldownBackgroundImage;

        private SkillBeatVisualSetting[] _stepSettings;
        private SkillInputProgressAnimationSetting _animationSetting;
        private RhythmGuideBarView _rhythmGuideView;
        private MotionHandle _appearMotion;
        private MotionHandle _resetShakeMotion;
        private Vector3 _baseLocalScale;
        private float _baseLocalEulerAngleZ;
        private bool _isSkillCoolingDown;
        private bool _isPositioned;
        private bool _isDisplayAllowed = true;
        private int _patternMatchCount;
        private int _displayedStepIndex;
        private float _skillTriggeredTimestamp;
        private Func<float> _getCurrentTime;
        private float _skillReadyTimestamp;

        /// <summary>
        ///     クールダウン表示に使う現在時刻を取得する。
        /// </summary>
        /// <returns> 現在時刻（秒）。 </returns>
        private float GetCurrentTime()
        {
            return _getCurrentTime != null ? _getCurrentTime() : Time.unscaledTime;
        }
    }
}
