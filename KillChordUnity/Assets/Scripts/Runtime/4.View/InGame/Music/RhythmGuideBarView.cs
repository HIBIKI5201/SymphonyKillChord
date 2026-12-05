using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.Adaptor.InGame.PostEffect;
using KillChord.Runtime.View.InGame.Sequence;
using KillChord.Runtime.View.Persistent.Music;
using LitMotion;
using LitMotion.Extensions;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KillChord.Runtime.View.InGame.Music
{
    /// <summary>
    ///     AC風リズムガイドのビート表示と判定ゾーンを描画するViewです。
    /// </summary>
    [AddComponentMenu("KillChord/View/Music/RhythmGuideBarView")]
    public sealed class RhythmGuideBarView : MonoBehaviour, IGameplayControllable, IRhythmGuideBeatViewModel, IRhythmGuideTargetFeedbackViewModel,
        IRhythmGuideJustHitFeedbackViewModel
    {
        /// <summary> ガイド表示の更新タイミングを通知します。 </summary>
        public event Action OnUpdate;

        /// <summary> ゲームプレイ開始を通知します。 </summary>
        public event Action OnStartGameplay;

        /// <summary> ゲームプレイ停止を通知します。 </summary>
        public event Action OnStopGameplay;

        /// <summary> ゲージ座標の変更をスキル表示へ通知する。 </summary>
        public event Action OnLayoutChanged;

        /// <summary> 音楽同期サービスから受け取った現在のジャスト成否。 </summary>
        public bool IsOnJustTiming { get; private set; }

        /// <summary> 攻撃硬直で入力できない範囲の色。 </summary>
        public Color LockedColor => _lockedColor;

        /// <summary>
        ///     ゲームプレイ開始を購読側へ通知する。
        /// </summary>
        public void StartGameplay()
        {
            OnStartGameplay?.Invoke();
        }

        /// <summary>
        ///     ゲームプレイ停止を購読側へ通知する。
        /// </summary>
        public void StopGameplay()
        {
            IsOnJustTiming = false;
            OnStopGameplay?.Invoke();
        }

        /// <summary>
        ///     CanvasGroupの透明度を更新する。
        /// </summary>
        /// <param name="hasTarget"> 攻撃目標の有無。 </param>
        public void SetAlpha(bool hasTarget)
        {
            if (_isGaugeHidden)
            {
                _canvasGroup.alpha = 0f;
                return;
            }

            _canvasGroup.alpha = hasTarget ? _targetAlpha : _noTargetAlpha;
        }

        /// <summary>
        ///     チュートリアル等で対象となっているBeatCountを設定し、対象外ビートの表示を薄くする。
        /// </summary>
        /// <param name="targetBeatCount"> 対象のBeatCount。対象がない場合はnull。 </param>
        public void SetTargetBeatCount(int? targetBeatCount)
        {
            if (_targetBeatCount != targetBeatCount)
            {
                _targetBeatCount = targetBeatCount;
                UpdateBeatColors();
                // 現在ビートの表示色は次のブロック遷移まで更新されないため、ここで即座に反映する。
                UpdateCurrentBeatColor();
                UpdateJustOutlineColors();
                RebuildTargetBeatFrames();
            }
        }

        /// <summary>
        ///     攻撃硬直で入力できない範囲を設定し、ゲージのその範囲を灰色にする。
        /// </summary>
        /// <param name="lockedBarProgress"> 直前の入力位置から入力できない範囲の長さ（小節単位）。0なら灰色にしない。 </param>
        public void SetLockedRange(float lockedBarProgress)
        {
            lockedBarProgress = Mathf.Max(0f, lockedBarProgress);
            if (Mathf.Approximately(_lockedBarProgress, lockedBarProgress))
            {
                return;
            }

            _lockedBarProgress = lockedBarProgress;
            UpdateBeatColors();
        }

        /// <summary>
        ///     ゲージの波（ブロックの伸び縮み）の大きさに倍率を掛ける。試遊の案（ゲージの波を小さく）で使う。
        ///     判定の情報量は保つため、伸び縮みの差だけを小さくし、色や範囲は変えない。
        /// </summary>
        /// <param name="waveScale"> 伸び縮みの差に掛ける倍率（0〜1）。 </param>
        public void SetWaveScale(float waveScale)
        {
            _waveScale = Mathf.Clamp01(waveScale);
        }

        /// <summary>
        ///     ゲージの長さを1小節にし、伸びきったあとはタイムアウトまで中央から消していく表示にするかを設定する。
        ///     試遊の案（1小節のゲージとタイムアウト）で使う。<see cref="ConfigureZones"/> より前に呼ぶ。
        /// </summary>
        /// <param name="isEnabled"> 1小節のゲージにする場合はtrue。 </param>
        public void SetOneBarGaugeMode(bool isEnabled)
        {
            _isOneBarGauge = isEnabled;
        }

        /// <summary>
        ///     波を立てたままにするかを設定する。試遊の案（波を立てたままにし、タイムアウトで戻す）で使う。
        ///     有効なときは、進捗が通ったブロックを伸ばしたままにし、ゲージが中央へ戻るとき（タイムアウトや入力）にまとめて戻す。
        ///     1小節のゲージの「中央から消す」表示の代わりになるため、消す表示は行わない。
        /// </summary>
        /// <param name="isEnabled"> 波を立てたままにする場合はtrue。 </param>
        public void SetStandingWave(bool isEnabled)
        {
            _isStandingWave = isEnabled;
        }

        /// <summary>
        ///     リズムUIの見た目の案を設定する。試遊で見比べるために使う。<see cref="ConfigureZones"/> より前に呼ぶ。
        /// </summary>
        /// <param name="isInward"> ゲージを外側から内側へ伸ばす場合はtrue。 </param>
        /// <param name="stepsPerBar"> 1小節を等分する数。バーの横幅を広げて区切りを見せる。0以下なら既定の細かいバーにする。 </param>
        /// <param name="isJustBarDesign"> Justがあるバーを特別なデザインにし、Justの範囲のUIをなくす場合はtrue。 </param>
        public void SetLookOptions(bool isInward, int stepsPerBar, bool isJustBarDesign)
        {
            _isInward = isInward;
            _stepsPerBar = Mathf.Max(0, stepsPerBar);
            _isJustBarDesign = isJustBarDesign;
        }

        /// <summary>
        ///     ゲージを隠すかを設定する。リング型の案を見比べるとき、バーのゲージを隠すために使う。
        /// </summary>
        /// <param name="isHidden"> 隠す場合はtrue。 </param>
        public void SetGaugeHidden(bool isHidden)
        {
            _isGaugeHidden = isHidden;
            if (isHidden)
            {
                _canvasGroup.alpha = 0f;
            }

            // 進み具合のバーと対象の枠は、ブロックのCanvasGroupの外にあるため、まとめて隠す。
            // 色の課題の成否の表示は、時計型のUIでも使うため隠さない。
            SetOutsideGroupHidden(_targetBeatFrameRoot, isHidden);
            if (_beatPositionImages == null)
            {
                return;
            }

            for (int i = 0; i < _beatPositionImages.Length; i++)
            {
                if (_beatPositionImages[i] != null)
                {
                    SetOutsideGroupHidden(_beatPositionImages[i].transform, isHidden);
                }
            }
        }

        /// <summary>
        ///     ゲージと赤枠の描画先を、画面の縦の中央へ動かす。試遊の案（ゲージを画面の中央に）で使う。
        ///     2回目以降は動かさない。
        /// </summary>
        /// <returns> 動かした量（ワールド座標）。動かさなかった場合は0。 </returns>
        public Vector3 MoveToScreenCenter()
        {
            if (_isMovedToScreenCenter)
            {
                return Vector3.zero;
            }

            RectTransform rootRect = GetRootCanvasRect();
            if (rootRect == null)
            {
                return Vector3.zero;
            }

            _isMovedToScreenCenter = true;
            return MoveVertically(rootRect, rootRect.rect.center.y);
        }

        /// <summary>
        ///     ゲージと赤枠の描画先を、基準のRectTransformの縦の中央と同じ高さへ動かす。
        ///     試遊の案（スキルの一覧とゲージの上下を入れ替える）で使う。横の位置は変えない。
        /// </summary>
        /// <param name="reference"> 高さを合わせる基準です。 </param>
        /// <returns> 動かした量（ワールド座標）。動かさなかった場合は0。 </returns>
        public Vector3 MoveToHeightOf(RectTransform reference)
        {
            RectTransform rootRect = GetRootCanvasRect();
            if (rootRect == null || reference == null)
            {
                return Vector3.zero;
            }

            Vector3 referenceCenter = reference.TransformPoint(reference.rect.center);
            return MoveVertically(rootRect, rootRect.InverseTransformPoint(referenceCenter).y);
        }

        /// <summary>
        ///     一番上のキャンバスのRectTransformを取得する。
        /// </summary>
        /// <returns> 一番上のキャンバスのRectTransform。見つからない場合はnull。 </returns>
        private RectTransform GetRootCanvasRect()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            return canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        }

        /// <summary>
        ///     ゲージと赤枠の描画先を、キャンバスのローカル座標で指定した高さへ動かす。
        /// </summary>
        /// <param name="rootRect"> 一番上のキャンバスのRectTransformです。 </param>
        /// <param name="localTargetY"> 動かす先の高さ（キャンバスのローカル座標）です。 </param>
        /// <returns> 動かした量（ワールド座標）。 </returns>
        private Vector3 MoveVertically(RectTransform rootRect, float localTargetY)
        {
            // キャンバスの向きに合わせるため、キャンバスのローカル座標で縦だけの差を求めてから戻す。
            Vector3 localPosition = rootRect.InverseTransformPoint(transform.position);
            Vector3 localDelta = new Vector3(0f, localTargetY - localPosition.y, 0f);
            Vector3 worldDelta = rootRect.TransformVector(localDelta);
            transform.position += worldDelta;
            if (_targetBeatFrameRoot != null && !_targetBeatFrameRoot.IsChildOf(transform))
            {
                _targetBeatFrameRoot.position += worldDelta;
            }

            OnLayoutChanged?.Invoke();
            return worldDelta;
        }

        /// <summary>
        ///     チュートリアル対象拍の攻撃成功時に赤枠の拡縮演出を再生する。
        /// </summary>
        public void PlayTargetBeatSuccessFeedback()
        {
            if (_targetBeatFrames == null || _targetBeatFrames.Length == 0)
            {
                return;
            }

            _targetBeatFrameMotion.TryCancel();
            MotionSequenceBuilder sequence = LSequence.Create();
            Vector3 scaleStrength = Vector3.one * (TARGET_BEAT_FRAME_SCALE_MULTIPLIER - 1f);
            for (int i = 0; i < _targetBeatFrames.Length; i++)
            {
                RectTransform frame = _targetBeatFrames[i];
                frame.localScale = Vector3.one;
                sequence.Join(LMotion.Punch.Create(Vector3.one, scaleStrength, TARGET_BEAT_FRAME_MOTION_DURATION)
                    .WithEase(Ease.OutQuad)
                    .WithFrequency(1)
                    .BindToLocalScale(frame));
            }

            _targetBeatFrameMotion = sequence.Run(
                motion => motion.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
        }

        /// <summary>
        ///     ジャスト成立専用のSEを鳴らし、成立した拍のジャスト位置の枠線を白から金へ光らせて帯を一瞬広げる。
        ///     判定ゾーンの色とは別の色と形の変化、および音で、成立したことを伝える。
        /// </summary>
        /// <param name="beatCount"> 入力時に確定した攻撃の拍種の整数値。 </param>
        public void PlayJustHitFeedback(int beatCount)
        {
            // 音は命中の有無や枠線の有無に関係なく、視覚と独立に鳴らす。
            if (_justHitSoundSource != null)
            {
                _justHitSoundSource.Play();
            }

            int zoneIndex = Array.IndexOf(_zoneBeatCounts, beatCount);
            if (_effectConfig == null || zoneIndex < 0 || Array.IndexOf(_justOutlineZoneIndices, zoneIndex) < 0)
            {
                // 枠線が無い拍では動かす対象が無いため、何もしない。
                return;
            }

            // 前回の演出を止め、枠線の色と帯の大きさを通常へ戻してから始める。
            _justHitFlashMotion.TryCancel();
            ResetJustHitFlash();

            float flashDuration = Mathf.Max(MIN_JUST_HIT_FLASH_DURATION, _effectConfig.JustHitFlashDuration);
            float returnDuration = Mathf.Max(MIN_JUST_HIT_FLASH_DURATION, _effectConfig.JustHitFlashReturnDuration);
            Vector3 flashScale = Vector3.one * Mathf.Max(1f, _effectConfig.JustHitFlashScale);
            Color startColor = _effectConfig.JustHitFlashStartColor;
            Color endColor = _effectConfig.JustHitFlashEndColor;
            Color outlineColor = GetJustOutlineColor(zoneIndex);

            // 白から金へ移りながら帯を広げ、その後で通常の枠線色と大きさへ戻す。
            MotionSequenceBuilder sequence = LSequence.Create();
            AddJustHitFlashStep(
                sequence, zoneIndex, startColor, endColor, Vector3.one, flashScale, flashDuration, Ease.OutQuad, false);
            AddJustHitFlashStep(
                sequence, zoneIndex, endColor, outlineColor, flashScale, Vector3.one, returnDuration, Ease.InQuad, true);

            // ジャストのスロー演出中も同じ長さで見せるため、時間の倍率を無視する。
            _justHitFlashMotion = sequence.Run(
                motion => motion.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
        }

        /// <summary>
        ///     全ビートブロックの色を現在の対象BeatCountに応じて更新する。
        /// </summary>
        private void UpdateBeatColors()
        {
            if (_leftBeatImages == null || _rightBeatImages == null || _totalBeatBoxCount <= 0) return;
            for (int i = 0; i < _totalBeatBoxCount; i++)
            {
                // 実行中のBeatAnimation(Just判定のフラッシュ等)が動いていると、
                // 直後の色代入がアニメーションのBindToColorに毎フレーム上書きされてしまうため、先に完了させる。
                if (_handles != null && i < _handles.Length)
                {
                    _handles[i].TryComplete();
                }

                Color color = GetTargetColorForIndex(i);
                _leftBeatImages[i].color = color;
                _rightBeatImages[i].color = color;
            }
        }

        /// <summary>
        ///     判定ゾーンの番号から、そのゾーンの拍子の色を取得する。
        /// </summary>
        /// <param name="zoneIndex"> 判定ゾーンのインデックス。 </param>
        /// <param name="color"> 拍子の色。取得できない場合は既定値。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        private bool TryGetZoneColorByIndex(int zoneIndex, out Color color)
        {
            color = default;
            if (zoneIndex < 0 || zoneIndex >= _zoneBeatCounts.Length)
            {
                return false;
            }

            return TryGetBeatColor(_zoneBeatCounts[zoneIndex], out color);
        }

        /// <summary>
        ///     指定ブロックが属する判定ゾーンの色を、対象外ビートの減光を適用せずに取得する。
        ///     判定ゾーンが未構築などで解決できない場合はfalseを返す。
        /// </summary>
        /// <param name="blockIndex"> ブロックのインデックス。 </param>
        /// <param name="color"> 判定ゾーンの色。取得できない場合は既定値。 </param>
        /// <param name="zoneIndex"> 解決した判定ゾーンのインデックス。取得できない場合は-1。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        private bool TryGetZoneColor(int blockIndex, out Color color, out int zoneIndex)
        {
            zoneIndex = GetBeatSectionIndex(blockIndex);

            // 判定ゾーン未構築時はGetBeatSectionIndexが-1を返すため、色を解決できない状態として扱う。
            if (!TryGetZoneColorByIndex(zoneIndex, out color))
            {
                zoneIndex = -1;
                return false;
            }

            return true;
        }

        /// <summary>
        ///     ガイド表示用に、対象BeatCountと一致しない判定ゾーンの色を薄くする。
        /// </summary>
        /// <param name="color"> 減光前の色。 </param>
        /// <param name="zoneIndex"> 対象の判定ゾーンのインデックス。 </param>
        /// <returns> 減光を適用した色。 </returns>
        private Color ApplyTargetDim(Color color, int zoneIndex)
        {
            if (!_targetBeatCount.HasValue || zoneIndex < 0 || zoneIndex >= _zoneBeatCounts.Length)
            {
                return color;
            }

            // 対象外ビートを薄くする。
            if (_zoneBeatCounts[zoneIndex] != _targetBeatCount.Value)
            {
                color.a *= _dimAlpha;
            }

            return color;
        }

        /// <summary>
        ///     ガイド表示に適用するブロックの色を取得する。対象BeatCountと一致しない場合は薄くする。
        ///     判定ゾーンを解決できない場合は既定値を返す。
        /// </summary>
        /// <param name="blockIndex"> ブロックのインデックス。 </param>
        /// <returns> 適用する色。 </returns>
        private Color GetTargetColorForIndex(int blockIndex)
        {
            if (!TryGetZoneColor(blockIndex, out Color color, out int zoneIndex))
            {
                return default;
            }

            // 攻撃硬直で入力できない範囲は、拍子の色の代わりに灰色で描く。
            if (IsLockedBlock(blockIndex))
            {
                return _lockedColor;
            }

            color = ApplyTargetDim(color, zoneIndex);
            if (IsJustBlock(blockIndex))
            {
                // Justがあるバーは白へ寄せ、範囲の帯の代わりにバーそのもので位置を伝える。
                Color blended = Color.Lerp(color, Color.white, JUST_BAR_WHITE_BLEND);
                blended.a = color.a;
                return blended;
            }

            return color;
        }

        /// <summary>
        ///     指定ブロックが攻撃硬直で入力できない範囲にあるかを判定する。
        ///     境界をまたぐブロックは、中心が範囲内にあれば範囲内として扱う。
        /// </summary>
        /// <param name="blockIndex"> ブロックのインデックス。 </param>
        /// <returns> 入力できない範囲にある場合はtrue。 </returns>
        private bool IsLockedBlock(int blockIndex)
        {
            return _lockedBarProgress > 0f && _layout.GetBlockBarProgress(blockIndex) < _lockedBarProgress;
        }

        /// <summary>
        ///     ジャスト位置の枠線を現在の対象BeatCountに応じた透明度へ更新する。
        /// </summary>
        private void UpdateJustOutlineColors()
        {
            if (_effectConfig == null || _justOutlineImages == null)
            {
                return;
            }

            // 成立演出の色の書き込みと競合しないよう、先に終わらせる。
            _justHitFlashMotion.TryComplete();

            for (int i = 0; i < _justOutlineImages.Length; i++)
            {
                if (_justOutlineImages[i] == null)
                {
                    continue;
                }

                _justOutlineImages[i].color = GetJustOutlineColor(_justOutlineZoneIndices[i]);
            }
        }

        /// <summary>
        ///     指定ゾーンのジャスト位置の枠線色を取得する。
        /// </summary>
        /// <param name="zoneIndex"> 対象の判定ゾーンのインデックス。 </param>
        /// <returns> 対象外の場合はゲージ色と同じ透明度を適用した枠線色。 </returns>
        private Color GetJustOutlineColor(int zoneIndex)
        {
            Color outlineColor = _effectConfig.JustOutlineColor;
            if (!_targetBeatCount.HasValue ||
                !TryGetZoneColorByIndex(zoneIndex, out Color zoneColor) ||
                _zoneBeatCounts[zoneIndex] == _targetBeatCount.Value)
            {
                return outlineColor;
            }

            outlineColor.a = ApplyTargetDim(zoneColor, zoneIndex).a;
            return outlineColor;
        }

        /// <summary>
        ///     判定ゾーン定義に応じてビートGUIを再構築する。
        /// </summary>
        /// <param name="zones"> 判定ゾーンの一覧。 </param>
        /// <param name="guideLengthInBars"> 判定側と共有するタイムアウト小節数。 </param>
        public void ConfigureZones(IReadOnlyList<RhythmGuideZoneDto> zones, float guideLengthInBars)
        {
            // 1小節のゲージでは、ゲージの長さを1小節にし、残りのタイムアウトまでは中央から消す表示に使う。
            _timeoutBarCount = guideLengthInBars;
            float layoutLengthInBars = _isOneBarGauge ? Mathf.Min(ONE_BAR, guideLengthInBars) : guideLengthInBars;
            float halfWidth = CalculateHalfWidth();
            bool layoutChanged = !Mathf.Approximately(_layout.HalfWidth, halfWidth)
                || !Mathf.Approximately(_layout.LengthInBars, layoutLengthInBars);
            if (!layoutChanged && !NeedsRebuild(zones))
            {
                return;
            }

            // 分割数を決めた案では、1小節をその数に等分した幅を基準にする。
            int fixedGridCount = IsFixedStep
                ? Mathf.Max(1, Mathf.RoundToInt(_stepsPerBar * layoutLengthInBars))
                : 0;
            _layout = new RhythmGuideLayout(halfWidth, _beatWidth, layoutLengthInBars, zones, fixedGridCount);
            CacheZones(zones);
            RebuildBeatRectTransforms();
        }

        /// <summary>
        ///    ビートの位置を更新する。
        /// </summary>
        /// <param name="normalizeOffset"> ビートの位置(1が1小節。ジャスト通過分として1を超える値も受け取る)</param>
        /// <param name="isJustTiming"> 音楽同期サービスで確定したジャスト成否。 </param>
        /// <param name="currentBeatCount"> 判定側で確定した現在の攻撃拍。 </param>
        public void SetBeatsOffset(float normalizeOffset, bool isJustTiming, int? currentBeatCount)
        {
            bool beatChanged = _currentBeatCount != currentBeatCount;
            _currentBeatCount = currentBeatCount;
            bool wasJustTiming = IsOnJustTiming;
            IsOnJustTiming = isJustTiming;
            if (_beatPositionImages == null || _beatPositionImages.Length == 0 || _totalBeatBoxCount <= 0)
            {
                return;
            }

            // ゲージが中央へ戻った（タイムアウトや入力）ときは、立てていた波をまとめて戻す。
            if (_isStandingWave && normalizeOffset + STANDING_WAVE_RESET_THRESHOLD < _lastNormalizeOffset)
            {
                ReturnStandingWave();
            }

            _lastNormalizeOffset = normalizeOffset;

            // 進捗、Just、色帯とアイコンは同じ実描画幅を使う。
            float gaugeNormalized = _layout.GetNormalizedProgress(normalizeOffset);

            for (int i = 0; i < _beatPositionImages.Length; i++)
            {
                _beatPositionImages[i].fillAmount = gaugeNormalized;
            }

            if (_isOneBarGauge && !_isStandingWave)
            {
                UpdateVanish(normalizeOffset);
            }

            int activeIndex = _layout.GetBlockIndex(normalizeOffset);
            if (activeIndex == _currentOpenIndex && wasJustTiming == isJustTiming && !beatChanged)
            {
                return;
            }

            // 1フレームで複数のブロックを通り過ぎたときも、間のブロックを立てて波を途切れさせない。
            if (_isStandingWave && activeIndex > _currentOpenIndex + 1)
            {
                for (int i = Math.Max(0, _currentOpenIndex + 1); i < activeIndex; i++)
                {
                    SetBeatAnimation(i, false);
                }
            }

            SetBeatAnimation(activeIndex, isJustTiming);
            _currentOpenIndex = activeIndex;
            UpdateCurrentBeatColor();
        }

        /// <summary>
        ///     指定した拍子（BeatTypeの整数値）に対応するジャストタイミング位置のX座標（中心からの距離。左右対称に±で使う）を取得する。
        /// </summary>
        /// <param name="beatType"> 対象の拍子（BeatTypeの整数値）。 </param>
        /// <param name="xPosition"> 中心からの距離（絶対値）。取得できない場合は0。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        public bool TryGetJustTimingXPosition(int beatType, out float xPosition)
        {
            xPosition = 0f;
            if (_totalBeatBoxCount <= 0)
            {
                return false;
            }
            for (int i = 0; i < _zoneBeatCounts.Length; i++)
            {
                if (_zoneBeatCounts[i] == beatType)
                {
                    xPosition = ToDisplayDistance(_layout.GetPosition((_justStarts[i] + _justEnds[i]) * 0.5f));
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        ///     指定拍のJust位置を含む同色ブロック区間の中心と幅を取得する。
        ///     アイコンのJust中心と色帯の区間中心を分け、帯が隣の拍へはみ出すのを防ぐ。
        /// </summary>
        /// <param name="beatType"> 対象拍の整数値。 </param>
        /// <param name="xPosition"> 区間中心の、ゲージ中心からの距離。 </param>
        /// <param name="width"> 同色区間の実描画幅。 </param>
        /// <returns> 対応する区間を取得できた場合はtrue。 </returns>
        public bool TryGetBeatRange(int beatType, out float xPosition, out float width)
        {
            xPosition = 0f;
            width = 0f;
            int zoneIndex = Array.IndexOf(_zoneBeatCounts, beatType);
            if (zoneIndex < 0 || _totalBeatBoxCount <= 0)
            {
                return false;
            }

            float justCenter = (_justStarts[zoneIndex] + _justEnds[zoneIndex]) * 0.5f;
            int firstBlock = _layout.GetBlockIndex(justCenter);
            if (firstBlock < 0 || GetBeatSectionIndex(firstBlock) != zoneIndex)
            {
                return false;
            }

            int lastBlock = firstBlock;
            while (firstBlock > 0 && GetBeatSectionIndex(firstBlock - 1) == zoneIndex)
            {
                firstBlock--;
            }
            while (lastBlock + 1 < _totalBeatBoxCount && GetBeatSectionIndex(lastBlock + 1) == zoneIndex)
            {
                lastBlock++;
            }

            float start = ToDisplayDistance(_layout.GetBlockBoundary(firstBlock));
            float end = ToDisplayDistance(_layout.GetBlockBoundary(lastBlock + 1));
            xPosition = (start + end) * 0.5f;
            width = Mathf.Abs(end - start);
            return true;
        }

        /// <summary>
        ///    ビートのアニメーションを更新する。
        /// </summary>
        /// <param name="openIndex"> アニメーション対象のブロック番号。 </param>
        /// <param name="isJustTiming"> ジャストタイミング位置か。 </param>
        public void SetBeatAnimation(int openIndex, bool isJustTiming)
        {
            if (_handles == null
                || _leftBeatRectTransforms == null
                || _rightBeatRectTransforms == null
                || _leftBeatImages == null
                || _rightBeatImages == null
                || openIndex < 0
                || openIndex >= _handles.Length
                || _effectConfig == null)
            {
                return;
            }

            _handles[openIndex].TryComplete();
            Color beatColor = GetTargetColorForIndex(openIndex);

            if (_isStandingWave)
            {
                // 立てたままにする案では、伸ばしたあと縮めずに、ゲージが戻るまでそのままにする。
                _standingFlags[openIndex] = true;
                float standingSizeDelta = GetStandingSizeDelta(openIndex);
                _handles[openIndex] = isJustTiming
                    ? CreateJustTimingMotion(openIndex, beatColor, standingSizeDelta)
                    : CreateStandingMotion(openIndex, standingSizeDelta);
                return;
            }

            if (isJustTiming)
            {
                _handles[openIndex] = CreateJustTimingMotion(openIndex, beatColor, GetRestSizeDelta(openIndex));
                return;
            }

            // ジャストタイミングは上で処理済みのため、ここは常に通常タイミングの縮小モーション。
            Ease ease = _effectConfig.NormalTimingEase;
            _handles[openIndex] = CreateNormalTimingMotion(openIndex, ScaleWave(_inTimingSizeDelta), ease);
        }

        /// <summary>
        ///     入力時に確定した拍種のビート色を取得する。
        ///     全画面演出へ渡す色のため、ガイド表示上の減光は適用しない。
        ///     減光はガイド上で対象ビートを強調するための表現であり、演出の明るさまで変えると
        ///     対象外ビートの入力だけ演出が弱くなってしまう。
        /// </summary>
        /// <param name="beatCount"> 入力時に確定した拍種の整数値。 </param>
        /// <param name="color"> ビートブロックの色。 </param>
        /// <returns> 取得できた場合はtrue。 </returns>
        public bool TryGetBeatColor(int beatCount, out Color color)
        {
            color = default;

            // 色は拍子ごとに決まっている。判定ゾーンの数や並びが変わっても、同じ拍子は同じ色にする。
            int colorIndex = Array.IndexOf(BEAT_COUNTS_IN_COLOR_ORDER, beatCount);
            if (_beatColor == null || colorIndex < 0 || colorIndex >= _beatColor.Length)
            {
                return false;
            }

            color = _beatColor[colorIndex];
            return true;
        }

        /// <summary>
        ///     現在のビート色を表示用Imageへ反映する。
        /// </summary>
        private void UpdateCurrentBeatColor()
        {
            if (_currentBeatColorImages == null || _currentBeatColorImages.Length == 0)
            {
                return;
            }

            // 境界上や初回入力の色も判定側の値を使い、ブロックの丸めで変えない。
            int zoneIndex = _currentBeatCount.HasValue
                ? Array.IndexOf(_zoneBeatCounts, _currentBeatCount.Value) : -1;
            if (!TryGetZoneColorByIndex(zoneIndex, out Color zoneColor))
            {
                return;
            }

            Color color = ApplyTargetDim(zoneColor, zoneIndex);

            for (int i = 0; i < _currentBeatColorImages.Length; i++)
            {
                if (_currentBeatColorImages[i] != null)
                {
                    _currentBeatColorImages[i].color = color;
                }
            }
        }

        /// <summary> ジャスト位置の枠線1つを構成する線の本数。上下左右の4本。 </summary>
        private const int OUTLINE_LINE_COUNT = 4;

        /// <summary>
        ///     ジャスト帯の幅（小節単位）。判定幅に関係なく、この幅で描く。
        ///     値は従来の見た目（ジャスト判定幅の1/32小節）に合わせている。
        /// </summary>
        private const float JUST_BAND_WIDTH_IN_BARS = 0.03125f;

        /// <summary> ジャスト位置の枠線の最小の太さ。 </summary>
        private const float MIN_OUTLINE_THICKNESS = 0.1f;

        /// <summary> ジャスト成立時の枠線フラッシュの各段の最短時間（秒）。 </summary>
        private const float MIN_JUST_HIT_FLASH_DURATION = 0.01f;

        /// <summary> チュートリアル対象枠の線幅。 </summary>
        private const float TARGET_BEAT_FRAME_THICKNESS = 2f;

        /// <summary> チュートリアル対象枠の水平方向余白。 </summary>
        private const float TARGET_BEAT_FRAME_HORIZONTAL_PADDING = 2f;

        /// <summary> チュートリアル対象枠の垂直方向余白。 </summary>
        private const float TARGET_BEAT_FRAME_VERTICAL_PADDING = 8f;

        /// <summary> 対象拍成功時の枠拡大倍率。 </summary>
        private const float TARGET_BEAT_FRAME_SCALE_MULTIPLIER = 1.3f;

        /// <summary> 対象拍成功時の枠拡縮時間。 </summary>
        private const float TARGET_BEAT_FRAME_MOTION_DURATION = 0.2f;

        /// <summary> チュートリアル対象枠の色。 </summary>
        private static readonly Color TARGET_BEAT_FRAME_COLOR = Color.red;

        /// <summary> _beatColor の並びに対応する拍子。全ての拍子を解放したときの判定ゾーンの並びと同じ。 </summary>
        private static readonly int[] BEAT_COUNTS_IN_COLOR_ORDER = { 8, 6, 4, 3, 2, 1 };

        /// <summary> 進捗がこれより大きく戻ったら、ゲージが中央へ戻ったとみなす（ゲージ全体に対する割合）。 </summary>
        private const float STANDING_WAVE_RESET_THRESHOLD = 0.05f;

        /// <summary> 1小節のゲージの長さ（小節）。 </summary>
        private const float ONE_BAR = 1f;

        /// <summary> 横の塗りの、塗り始めの位置の数（左と右）。 </summary>
        private const int HORIZONTAL_FILL_ORIGIN_COUNT = 2;

        /// <summary> 分割数を決めた案で、段の区切りが見えるように空けるバーどうしの隙間。 </summary>
        private const float STEP_GAP = 4f;

        /// <summary> Justのバーの案で、Justがあるバーの普段の高さに掛ける倍率。 </summary>
        private const float JUST_BAR_HEIGHT_RATE = 1.8f;

        /// <summary> Justのバーの案で、Justがあるバーの色を白へ寄せる割合。 </summary>
        private const float JUST_BAR_WHITE_BLEND = 0.5f;

        [Space]
        [SerializeField, Tooltip("ジャストタイミング演出の設定。")]
        private RhythmGuideBarEffectConfig _effectConfig;

        [SerializeField, Tooltip("ジャスト成立時に鳴らす専用SEのSource。未設定ならSEは鳴らさない。クリティカルのSEとは別のキューを設定する。")]
        private SoundEffectSource _justHitSoundSource;

        [Tooltip("ビートの色。8・6・4・3・2・1拍子の順に対応します。未解放の拍子があっても、同じ拍子は同じ色になります。")]
        [SerializeField] private Color[] _beatColor;

        [SerializeField, Tooltip("攻撃硬直で入力できない範囲のビートの色。")]
        private Color _lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        [Tooltip("ビートの幅")]
        [SerializeField] private float _beatWidth;

        [SerializeField, Min(0f), Tooltip("基準解像度で安全領域の左右に確保する余白。")]
        private float _screenEdgeMargin = 100f;

        [Space]
        [Tooltip("ビート位置を表示するImage")]
        [SerializeField] private Image[] _beatPositionImages;
        
        [Space]
        [Tooltip("現在のビート色を表示するImage")]
        [SerializeField]
        private Image[] _currentBeatColorImages;

        [Space]

        [Tooltip("ビートのAlphaを決めるためのCanvasGroup")]
        [SerializeField] private CanvasGroup _canvasGroup;

        [SerializeField, Tooltip("スキル強調より前面に赤枠を描画する、リズムガイドと同じ座標基準の親。")]
        private RectTransform _targetBeatFrameRoot;

        [Tooltip("ターゲット時の透明度。")]
        [Range(0f, 1f)]
        [SerializeField] private float _targetAlpha;
        [Tooltip("非ターゲット時の透明度。")]
        [Range(0f, 1f)]
        [SerializeField] private float _noTargetAlpha;

        [Tooltip("チュートリアル中、ミッション対象外ビートの透明度倍率。")]
        [Range(0f, 1f)]
        [SerializeField] private float _dimAlpha = 0.3f;

        [Space]
        [Tooltip("ジャストタイミング内にあるビートのSizeDelta")]
        [SerializeField] private float _justTimingSizeDelta;
        [Tooltip("タイミング内にあるビートのSizeDelta")]
        [SerializeField] private float _inTimingSizeDelta;
        [Tooltip("タイミング外にあるビートのSizeDelta")]
        [SerializeField] private float _outTimingSizeDelta;
        [Tooltip("ビートのアニメーションのDuration")]
        [SerializeField] private float _outTimingDuration;

        private RectTransform[] _leftBeatRectTransforms;
        private Image[] _leftBeatImages;
        private RectTransform[] _rightBeatRectTransforms;
        private Image[] _rightBeatImages;
        private int[] _blockSectionIndices = Array.Empty<int>();
        private Image[] _justOutlineImages = Array.Empty<Image>();
        private int[] _justOutlineZoneIndices = Array.Empty<int>();
        private RectTransform[] _justBandRectTransforms = Array.Empty<RectTransform>();
        private int[] _justBandZoneIndices = Array.Empty<int>();
        private MotionHandle _justHitFlashMotion;
        private MotionHandle[] _handles;
        private RectTransform[] _targetBeatFrames = Array.Empty<RectTransform>();
        private MotionHandle _targetBeatFrameMotion;
        private int _totalBeatBoxCount;
        private int _currentOpenIndex = -1;
        private float[] _zoneStarts = Array.Empty<float>();
        private float[] _zoneEnds = Array.Empty<float>();
        private float[] _justStarts = Array.Empty<float>();
        private float[] _justEnds = Array.Empty<float>();
        private int[] _zoneBeatCounts = Array.Empty<int>();
        private int? _targetBeatCount;
        private int? _currentBeatCount;
        private float _lockedBarProgress;
        private RhythmGuideLayout _layout;
        private Canvas _rootCanvas;
        /// <summary> 波の伸び縮みの差に掛ける倍率。1なら設定どおりの大きさ。 </summary>
        private float _waveScale = 1f;
        private bool _isOneBarGauge;
        /// <summary> 波を立てたままにする案を使うときはtrue。 </summary>
        private bool _isStandingWave;
        /// <summary> 波を立てたままにする案で、伸ばしたままにしているブロック。 </summary>
        private bool[] _standingFlags = Array.Empty<bool>();
        /// <summary> 前のフレームの進捗。ゲージが中央へ戻ったことを見分けるために使う。 </summary>
        private float _lastNormalizeOffset;
        private float _timeoutBarCount;
        /// <summary> 1小節のゲージで、中央から消したブロックの数。 </summary>
        private int _vanishedBlockCount;
        /// <summary> シーンに置いたときの進捗Imageの塗り始めの位置。見た目の案で向きを変える前の値。 </summary>
        private int[] _sceneFillOrigins = Array.Empty<int>();
        private bool _isVanishing;
        private bool _isInward;
        /// <summary> 1小節を等分する数。0なら既定の細かいバー。 </summary>
        private int _stepsPerBar;

        /// <summary> 1小節の分割数を決めた案で出しているか。 </summary>
        private bool IsFixedStep => _stepsPerBar > 0;
        private bool _isJustBarDesign;
        private bool _isGaugeHidden;
        private bool _isMovedToScreenCenter;
        /// <summary> Justのバーの案で、ブロックごとにJustがあるかを表す。 </summary>
        private bool[] _justBlockFlags = Array.Empty<bool>();

        /// <summary>
        ///     演出設定の設定漏れを検知し、ビートGUIを構築する。
        /// </summary>
        private void Awake()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            _rootCanvas = canvas != null ? canvas.rootCanvas : null;
            CaptureSceneFillOrigins();
            if (_targetBeatFrameRoot == null)
            {
                Debug.LogError($"[{nameof(RhythmGuideBarView)}] チュートリアル対象枠の描画先が未設定です。", this);
            }
            if (_effectConfig == null)
            {
                Debug.LogWarning($"[{nameof(RhythmGuideBarView)}] ジャストタイミング演出設定が未設定です。", this);
            }

            RebuildBeatRectTransforms();
        }

        /// <summary>
        ///     毎フレームの更新タイミングを購読側（ViewModel）へ通知する。
        /// </summary>
        private void Update()
        {
            OnUpdate?.Invoke();
        }

        /// <summary>
        ///     破棄時にイベントと生成した演出リソースを解放する。
        /// </summary>
        private void OnDestroy()
        {
            OnUpdate = null;
            OnStartGameplay = null;
            OnStopGameplay = null;
            OnLayoutChanged = null;

            ClearTargetBeatFrames();
            _justHitFlashMotion.TryCancel();
            if (_handles != null)
            {
                for (int i = 0; i < _handles.Length; i++)
                {
                    _handles[i].TryCancel();
                }
            }
        }

        /// <summary>
        ///     生成済みのビートオブジェクトを破棄し、現在の判定ゾーン定義でビートGUIを作り直す。
        /// </summary>
        [ContextMenu("ビートの位置を初期化")]
        private void RebuildBeatRectTransforms()
        {
            ClearGeneratedBeatObjects();
            RebuildBlockSectionIndices();
            RebuildJustBlockFlags();
            InitBeatGUI(
                _canvasGroup.gameObject,
                _outTimingSizeDelta,
                out _totalBeatBoxCount,
                out _leftBeatImages,
                out _rightBeatImages,
                out _leftBeatRectTransforms,
                out _rightBeatRectTransforms,
                out _handles);

            CreateJustOutlines();
            RebuildTargetBeatFrames();
            _currentOpenIndex = -1;
            _standingFlags = new bool[_totalBeatBoxCount];
            _lastNormalizeOffset = 0f;
            // 作り直したブロックは全て表示されているため、消した数も戻す。
            _vanishedBlockCount = 0;
            _isVanishing = false;
            ApplyBaseFillOrigins();
            SynchronizeProgressImageWidths();
            OnLayoutChanged?.Invoke();
        }

        /// <summary>
        ///     画面安全領域から左右対称に確保できる描画幅を、ゲージのローカル座標へ変換する。
        /// </summary>
        private float CalculateHalfWidth()
        {
            RectTransform guideRect = (RectTransform)transform;
            UnityEngine.Camera canvasCamera = _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _rootCanvas.worldCamera : null;
            float scaleFactor = _rootCanvas != null ? _rootCanvas.scaleFactor : 1f;
            Rect safeArea = Screen.safeArea;
            float margin = _screenEdgeMargin * scaleFactor;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(canvasCamera, guideRect.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                guideRect, new Vector2(safeArea.xMin + margin, center.y), canvasCamera, out Vector2 left);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                guideRect, new Vector2(safeArea.xMax - margin, center.y), canvasCamera, out Vector2 right);
            return Mathf.Max(0f, Mathf.Min(-left.x, right.x));
        }

        /// <summary>
        ///     白枠・黒枠・現在色の進捗Imageをブロックと同じ中心と実幅へ揃える。
        /// </summary>
        private void SynchronizeProgressImageWidths()
        {
            if (_beatPositionImages == null)
            {
                return;
            }
            foreach (Image progressImage in _beatPositionImages)
            {
                if (progressImage == null)
                {
                    continue;
                }
                RectTransform progressRect = progressImage.rectTransform;
                Vector2 position = progressRect.anchoredPosition;
                position.x = 0f;
                progressRect.anchoredPosition = position;
                progressRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _layout.HalfWidth);
            }
        }

        /// <summary>
        ///     生成済みビートオブジェクトを破棄する。
        /// </summary>
        private void ClearGeneratedBeatObjects()
        {
            ClearTargetBeatFrames();
            if (_handles != null)
            {
                for (int i = 0; i < _handles.Length; i++)
                {
                    _handles[i].TryCancel();
                }
            }

            // 枠線と帯はブロックの子のため、ブロックの破棄に付随して消える。参照だけを捨てる。
            _justHitFlashMotion.TryCancel();
            _justOutlineImages = Array.Empty<Image>();
            _justOutlineZoneIndices = Array.Empty<int>();
            _justBandRectTransforms = Array.Empty<RectTransform>();
            _justBandZoneIndices = Array.Empty<int>();

            if (_leftBeatRectTransforms != null)
            {
                for (int i = 0; i < _leftBeatRectTransforms.Length; i++)
                {
                    if (_leftBeatRectTransforms[i] != null)
                    {
                        _leftBeatRectTransforms[i].gameObject.SetActive(false);
                        Destroy(_leftBeatRectTransforms[i].gameObject);
                    }
                }
            }

            if (_rightBeatRectTransforms != null)
            {
                for (int i = 0; i < _rightBeatRectTransforms.Length; i++)
                {
                    if (_rightBeatRectTransforms[i] != null)
                    {
                        _rightBeatRectTransforms[i].gameObject.SetActive(false);
                        Destroy(_rightBeatRectTransforms[i].gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     通常タイミングの縮小モーションを生成する。
        /// </summary>
        /// <param name="index"> 対象ブロック番号。 </param>
        /// <param name="targetSizeDelta"> モーション開始時の高さ。 </param>
        /// <param name="ease"> 縮小イージング。 </param>
        /// <returns> 生成したモーションのハンドル。 </returns>
        private MotionHandle CreateNormalTimingMotion(int index, float targetSizeDelta, Ease ease)
        {
            // Justのバーの案では普段の高さが高いため、伸び縮みの差を保ったまま高さを持ち上げる。
            float restSizeDelta = GetRestSizeDelta(index);
            targetSizeDelta += restSizeDelta - _outTimingSizeDelta;
            return LSequence.Create()
                .Append(LMotion.Create(targetSizeDelta, restSizeDelta, _outTimingDuration)
                    .WithEase(ease)
                    .BindToSizeDeltaY(_leftBeatRectTransforms[index]))
                .Join(LMotion.Create(targetSizeDelta, restSizeDelta, _outTimingDuration)
                    .WithEase(ease)
                    .BindToSizeDeltaY(_rightBeatRectTransforms[index]))
                .Run(sequence => sequence.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
        }

        /// <summary>
        ///     波を立てたままにする案で、ブロックを伸ばした高さを求める。
        /// </summary>
        /// <param name="index"> 対象ブロック番号。 </param>
        /// <returns> 伸ばした高さ。 </returns>
        private float GetStandingSizeDelta(int index)
        {
            return ScaleWave(_inTimingSizeDelta) + GetRestSizeDelta(index) - _outTimingSizeDelta;
        }

        /// <summary>
        ///     波を立てたままにする案で、ブロックを今の高さから伸ばした高さへ持ち上げ、そのまま止める。
        /// </summary>
        /// <param name="index"> 対象ブロック番号。 </param>
        /// <param name="standingSizeDelta"> 伸ばした高さ。 </param>
        /// <returns> 生成したモーションのハンドル。 </returns>
        private MotionHandle CreateStandingMotion(int index, float standingSizeDelta)
        {
            float duration = Mathf.Max(0.01f, _effectConfig.JustOvershootDuration);
            float startSizeDelta = _leftBeatRectTransforms[index].sizeDelta.y;
            return LSequence.Create()
                .Append(LMotion.Create(startSizeDelta, standingSizeDelta, duration)
                    .WithEase(_effectConfig.JustOvershootEase)
                    .BindToSizeDeltaY(_leftBeatRectTransforms[index]))
                .Join(LMotion.Create(startSizeDelta, standingSizeDelta, duration)
                    .WithEase(_effectConfig.JustOvershootEase)
                    .BindToSizeDeltaY(_rightBeatRectTransforms[index]))
                .Run(sequence => sequence.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
        }

        /// <summary>
        ///     立てていた波を、今の高さから通常の高さへまとめて戻す。ゲージが中央へ戻るときに呼ぶ。
        /// </summary>
        private void ReturnStandingWave()
        {
            if (_handles == null || _leftBeatRectTransforms == null || _rightBeatRectTransforms == null || _effectConfig == null)
            {
                return;
            }

            for (int i = 0; i < _standingFlags.Length && i < _handles.Length; i++)
            {
                if (!_standingFlags[i])
                {
                    continue;
                }

                // 伸ばしている途中でも、今の高さから戻す。
                _handles[i].TryCancel();
                _standingFlags[i] = false;
                float startSizeDelta = _leftBeatRectTransforms[i].sizeDelta.y;
                float restSizeDelta = GetRestSizeDelta(i);
                _handles[i] = LSequence.Create()
                    .Append(LMotion.Create(startSizeDelta, restSizeDelta, _outTimingDuration)
                        .WithEase(_effectConfig.NormalTimingEase)
                        .BindToSizeDeltaY(_leftBeatRectTransforms[i]))
                    .Join(LMotion.Create(startSizeDelta, restSizeDelta, _outTimingDuration)
                        .WithEase(_effectConfig.NormalTimingEase)
                        .BindToSizeDeltaY(_rightBeatRectTransforms[i]))
                    .Run(sequence => sequence.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
            }

            _currentOpenIndex = -1;
        }

        /// <summary>
        ///     ブロックの高さを、波の倍率に合わせて通常の高さへ近づける。
        /// </summary>
        /// <param name="sizeDelta"> 設定どおりの高さ。 </param>
        /// <returns> 倍率を反映した高さ。 </returns>
        private float ScaleWave(float sizeDelta)
        {
            return _outTimingSizeDelta + (sizeDelta - _outTimingSizeDelta) * _waveScale;
        }

        /// <summary>
        ///     1小節のゲージで、伸びきったあとからタイムアウトまで、ゲージを中央から消していく。
        /// </summary>
        /// <param name="barProgress"> 前回の入力からの経過（小節単位）。 </param>
        private void UpdateVanish(float barProgress)
        {
            float vanishLength = _timeoutBarCount - _layout.LengthInBars;
            float vanishRatio = vanishLength > 0f
                ? Mathf.Clamp01((barProgress - _layout.LengthInBars) / vanishLength)
                : 0f;
            bool isVanishing = vanishRatio > 0f;
            UpdateVanishProgressImages(isVanishing, vanishRatio);

            // 中央から消えた距離までにあるブロックと、そこにあるJustの枠・帯を隠す。
            float vanishDistance = vanishRatio * _layout.HalfWidth;
            int vanishedCount = 0;
            while (vanishedCount < _totalBeatBoxCount && _layout.GetBlockBoundary(vanishedCount + 1) <= vanishDistance)
            {
                vanishedCount++;
            }

            if (vanishedCount == _vanishedBlockCount)
            {
                return;
            }

            _vanishedBlockCount = vanishedCount;
            for (int i = 0; i < _totalBeatBoxCount; i++)
            {
                bool isVisible = i >= vanishedCount;
                _leftBeatImages[i].enabled = isVisible;
                _rightBeatImages[i].enabled = isVisible;
            }

            for (int i = 0; i < _justBandRectTransforms.Length; i++)
            {
                bool isVisible = !IsZoneVanished(_justBandZoneIndices[i], vanishDistance);
                _justBandRectTransforms[i].gameObject.SetActive(isVisible);
            }

            for (int i = 0; i < _justOutlineImages.Length; i++)
            {
                _justOutlineImages[i].enabled = !IsZoneVanished(_justOutlineZoneIndices[i], vanishDistance);
            }
        }

        /// <summary>
        ///     進捗Imageを、消えている間は外側から残りを示す向きにし、伸びている間は元の向きに戻す。
        /// </summary>
        /// <param name="isVanishing"> 中央から消している間はtrue。 </param>
        /// <param name="vanishRatio"> 消えた割合（0〜1）。 </param>
        private void UpdateVanishProgressImages(bool isVanishing, float vanishRatio)
        {
            if (isVanishing != _isVanishing)
            {
                _isVanishing = isVanishing;
                for (int i = 0; i < _beatPositionImages.Length; i++)
                {
                    // 横の塗りは0が左・1が右のため、反対側から塗ると伸び始めの側から消えて見える。
                    int baseFillOrigin = GetBaseFillOrigin(i);
                    _beatPositionImages[i].fillOrigin = isVanishing
                        ? FlipFillOrigin(baseFillOrigin)
                        : baseFillOrigin;
                }
            }

            if (!isVanishing)
            {
                return;
            }

            for (int i = 0; i < _beatPositionImages.Length; i++)
            {
                _beatPositionImages[i].fillAmount = 1f - vanishRatio;
            }
        }

        /// <summary>
        ///     シーンに置いたときの進捗Imageの塗り始めの位置を控える。見た目の案で向きを変える前に呼ぶ。
        /// </summary>
        private void CaptureSceneFillOrigins()
        {
            if (_beatPositionImages == null)
            {
                return;
            }

            _sceneFillOrigins = new int[_beatPositionImages.Length];
            for (int i = 0; i < _beatPositionImages.Length; i++)
            {
                _sceneFillOrigins[i] = _beatPositionImages[i] != null ? _beatPositionImages[i].fillOrigin : 0;
            }
        }

        /// <summary>
        ///     進捗Imageの塗り始めの位置を、見た目の案に合わせた向きへ戻す。
        /// </summary>
        private void ApplyBaseFillOrigins()
        {
            if (_beatPositionImages == null)
            {
                return;
            }

            for (int i = 0; i < _beatPositionImages.Length; i++)
            {
                if (_beatPositionImages[i] != null)
                {
                    _beatPositionImages[i].fillOrigin = GetBaseFillOrigin(i);
                }
            }
        }

        /// <summary>
        ///     進捗Imageの、伸びている間の塗り始めの位置を取得する。外側から内側へ伸ばす案ではシーンの逆にする。
        /// </summary>
        /// <param name="imageIndex"> 進捗Imageの番号。 </param>
        /// <returns> 塗り始めの位置。 </returns>
        private int GetBaseFillOrigin(int imageIndex)
        {
            int sceneFillOrigin = imageIndex < _sceneFillOrigins.Length
                ? _sceneFillOrigins[imageIndex]
                : _beatPositionImages[imageIndex].fillOrigin;
            return _isInward ? FlipFillOrigin(sceneFillOrigin) : sceneFillOrigin;
        }

        /// <summary>
        ///     横の塗り始めの位置を左右反対にする。
        /// </summary>
        /// <param name="fillOrigin"> 元の位置。 </param>
        /// <returns> 反対の位置。 </returns>
        private static int FlipFillOrigin(int fillOrigin)
        {
            return HORIZONTAL_FILL_ORIGIN_COUNT - 1 - fillOrigin;
        }

        /// <summary>
        ///     小節の進み方で測った中心からの距離を、画面に描く中心からの距離へ変換する。
        ///     外側から内側へ伸ばす案では、末端を始まりにする。
        /// </summary>
        /// <param name="distance"> 小節の進み方で測った距離。 </param>
        /// <returns> 画面に描く中心からの距離。 </returns>
        private float ToDisplayDistance(float distance)
        {
            return _isInward ? _layout.HalfWidth - distance : distance;
        }

        /// <summary>
        ///     Justのバーの案で、各ブロックにJustがあるかを求め直す。判定ゾーンの索引を作った後に呼ぶ。
        /// </summary>
        private void RebuildJustBlockFlags()
        {
            int blockCount = Mathf.Max(0, _layout.BlockCount);
            _justBlockFlags = blockCount > 0 ? new bool[blockCount] : Array.Empty<bool>();
            if (!_isJustBarDesign)
            {
                return;
            }

            for (int i = 0; i < _justStarts.Length; i++)
            {
                // 範囲の端で求めると浮動小数の誤差で隣へずれるため、Justの範囲の中央で求める。
                int blockIndex = _layout.GetBlockIndex((_justStarts[i] + _justEnds[i]) * 0.5f);
                if (blockIndex >= 0 && blockIndex < blockCount)
                {
                    _justBlockFlags[blockIndex] = true;
                }
            }
        }

        /// <summary>
        ///     Justのバーの案で、指定ブロックにJustがあるか判定する。
        /// </summary>
        /// <param name="blockIndex"> ブロックの番号。 </param>
        /// <returns> Justがある場合はtrue。 </returns>
        private bool IsJustBlock(int blockIndex)
        {
            return blockIndex >= 0 && blockIndex < _justBlockFlags.Length && _justBlockFlags[blockIndex];
        }

        /// <summary>
        ///     ブロックの普段の高さを取得する。Justのバーの案では、Justがあるバーを高くする。
        /// </summary>
        /// <param name="blockIndex"> ブロックの番号。 </param>
        /// <returns> 普段の高さ。 </returns>
        private float GetRestSizeDelta(int blockIndex)
        {
            return IsJustBlock(blockIndex) ? _outTimingSizeDelta * JUST_BAR_HEIGHT_RATE : _outTimingSizeDelta;
        }

        /// <summary>
        ///     判定ゾーンのJustの位置が、中央から消えた距離の内側にあるか判定する。
        /// </summary>
        /// <param name="zoneIndex"> 判定ゾーンの番号。 </param>
        /// <param name="vanishDistance"> 中央から消えた距離。 </param>
        /// <returns> 消えている場合はtrue。 </returns>
        private bool IsZoneVanished(int zoneIndex, float vanishDistance)
        {
            if (zoneIndex < 0 || zoneIndex >= _justStarts.Length)
            {
                return false;
            }

            float justCenter = (_justStarts[zoneIndex] + _justEnds[zoneIndex]) * 0.5f;
            return _layout.GetPosition(justCenter) <= vanishDistance;
        }

        /// <summary>
        ///     ジャストタイミング専用のオーバーシュートと色フラッシュを生成する。
        /// </summary>
        /// <param name="index"> 対象ブロック番号。 </param>
        /// <param name="beatColor"> ブロックの通常色。 </param>
        /// <param name="endSizeDelta"> 演出のあとに戻す高さ。普段は通常の高さ、波を立てたままにする案では伸ばした高さ。 </param>
        /// <returns> 生成したモーションのハンドル。 </returns>
        private MotionHandle CreateJustTimingMotion(int index, Color beatColor, float endSizeDelta)
        {
            // 各演出の長さは 0 にならないよう下限を設ける。
            float restSizeDelta = GetRestSizeDelta(index);
            float justSizeDelta = ScaleWave(_justTimingSizeDelta) + restSizeDelta - _outTimingSizeDelta;
            float overshootSizeDelta = justSizeDelta + Mathf.Max(0f, _effectConfig.JustOvershootAmount) * _waveScale;
            float overshootDuration = Mathf.Max(0.01f, _effectConfig.JustOvershootDuration);
            float returnDuration = Mathf.Max(0.01f, _effectConfig.JustReturnDuration);
            float flashDuration = Mathf.Max(0.01f, _effectConfig.FlashDuration);

            // 左右の枠を一度大きく伸ばしながら色をフラッシュさせ、その後で通常の大きさへ戻す。
            return LSequence.Create()
                .Append(LMotion.Create(justSizeDelta, overshootSizeDelta, overshootDuration)
                    .WithEase(_effectConfig.JustOvershootEase)
                    .BindToSizeDeltaY(_leftBeatRectTransforms[index]))
                .Join(LMotion.Create(justSizeDelta, overshootSizeDelta, overshootDuration)
                    .WithEase(_effectConfig.JustOvershootEase)
                    .BindToSizeDeltaY(_rightBeatRectTransforms[index]))
                .Join(LMotion.Create(_effectConfig.FlashColor, beatColor, flashDuration)
                    .WithEase(_effectConfig.FlashEase)
                    .BindToColor(_leftBeatImages[index]))
                .Join(LMotion.Create(_effectConfig.FlashColor, beatColor, flashDuration)
                    .WithEase(_effectConfig.FlashEase)
                    .BindToColor(_rightBeatImages[index]))
                .Append(LMotion.Create(overshootSizeDelta, endSizeDelta, returnDuration)
                    .WithEase(_effectConfig.JustReturnEase)
                    .BindToSizeDeltaY(_leftBeatRectTransforms[index]))
                .Join(LMotion.Create(overshootSizeDelta, endSizeDelta, returnDuration)
                    .WithEase(_effectConfig.JustReturnEase)
                    .BindToSizeDeltaY(_rightBeatRectTransforms[index]))
                .Run(sequence => sequence.WithScheduler(MotionScheduler.UpdateIgnoreTimeScale));
        }

        /// <summary>
        ///     ジャストタイミング位置のブロックへ枠線を生成する。
        ///     枠線はブロックの子として生成するため、高さのアニメーションへ自動的に追従する。
        /// </summary>
        private void CreateJustOutlines()
        {
            // Justのバーの案では、Justの範囲の帯と枠線を出さず、バーそのものの見た目で伝える。
            if (_effectConfig == null
                || _isJustBarDesign
                || _totalBeatBoxCount <= 0
                || _leftBeatRectTransforms == null
                || _rightBeatRectTransforms == null)
            {
                _justOutlineImages = Array.Empty<Image>();
                _justOutlineZoneIndices = Array.Empty<int>();
                _justBandRectTransforms = Array.Empty<RectTransform>();
                _justBandZoneIndices = Array.Empty<int>();
                return;
            }

            // 判定ゾーンごとに1ブロック、それを左右のガイド分で2倍の枠線を生成する。
            int lineCount = _zoneBeatCounts.Length * OUTLINE_LINE_COUNT * 2;
            _justOutlineImages = new Image[lineCount];
            _justOutlineZoneIndices = new int[lineCount];
            int bandCount = _zoneBeatCounts.Length * 2;
            _justBandRectTransforms = new RectTransform[bandCount];
            _justBandZoneIndices = new int[bandCount];

            int writeIndex = 0;
            int bandWriteIndex = 0;
            for (int i = 0; i < _zoneBeatCounts.Length; i++)
            {
                // 共通判定定義のジャスト範囲の中央が乗るブロックを枠線の対象にする。
                // 範囲の端で求めると浮動小数の誤差で隣のブロックへずれるため中央で求める。
                float justCenter = (_justStarts[i] + _justEnds[i]) * 0.5f;
                int blockIndex = _layout.GetBlockIndex(justCenter);
                if (blockIndex < 0 || blockIndex >= _leftBeatRectTransforms.Length)
                {
                    continue;
                }

                // 帯の太さは判定幅に依存させず、ジャスト範囲の中央を中心に固定幅で描く。
                int zoneIndex = GetBeatSectionIndex(blockIndex);
                float bandWidth = _layout.LengthInBars > 0f
                    ? _layout.HalfWidth * JUST_BAND_WIDTH_IN_BARS / _layout.LengthInBars
                    : 0f;
                float centerOffset = _layout.GetPosition(justCenter) - _layout.GetBlockBoundary(blockIndex);
                // 外側から内側へ伸ばす案では、ブロックの開始側の端が外側になるため、左右の基準を入れ替える。
                float leftAnchorX = _isInward ? 0f : 1f;
                float leftOffset = _isInward ? centerOffset : -centerOffset;
                RectTransform leftBand = CreateJustBand(
                    _leftBeatRectTransforms[blockIndex], $"JustBand_Left_{i}", leftAnchorX, leftOffset, bandWidth);
                RectTransform rightBand = CreateJustBand(
                    _rightBeatRectTransforms[blockIndex], $"JustBand_Right_{i}", 1f - leftAnchorX, -leftOffset, bandWidth);
                writeIndex = CreateJustOutline(leftBand, $"JustOutline_Left_{i}", zoneIndex, writeIndex);
                writeIndex = CreateJustOutline(rightBand, $"JustOutline_Right_{i}", zoneIndex, writeIndex);

                // 成立演出で帯ごと広げるため、ゾーンと対応付けて控える。
                _justBandRectTransforms[bandWriteIndex] = leftBand;
                _justBandZoneIndices[bandWriteIndex] = zoneIndex;
                bandWriteIndex++;
                _justBandRectTransforms[bandWriteIndex] = rightBand;
                _justBandZoneIndices[bandWriteIndex] = zoneIndex;
                bandWriteIndex++;
            }

            // ブロック番号を解決できず生成を飛ばした分の空きを詰める。
            if (writeIndex < lineCount)
            {
                Array.Resize(ref _justOutlineImages, writeIndex);
                Array.Resize(ref _justOutlineZoneIndices, writeIndex);
            }
            if (bandWriteIndex < bandCount)
            {
                Array.Resize(ref _justBandRectTransforms, bandWriteIndex);
                Array.Resize(ref _justBandZoneIndices, bandWriteIndex);
            }
        }

        /// <summary>
        ///     ジャスト成立演出の1段分として、指定ゾーンの枠線の色と帯の大きさを同時に動かすモーションを加える。
        /// </summary>
        /// <param name="sequence"> モーションを加えるシーケンス。 </param>
        /// <param name="zoneIndex"> 対象の判定ゾーンのインデックス。 </param>
        /// <param name="fromColor"> 枠線の開始色。 </param>
        /// <param name="toColor"> 枠線の終了色。 </param>
        /// <param name="fromScale"> 帯の開始倍率。 </param>
        /// <param name="toScale"> 帯の終了倍率。 </param>
        /// <param name="duration"> この段の時間（秒）。 </param>
        /// <param name="ease"> この段のイージング。 </param>
        /// <param name="isAfterPreviousStep"> 前の段が終わってから始める場合はtrue。 </param>
        private void AddJustHitFlashStep(
            MotionSequenceBuilder sequence,
            int zoneIndex,
            Color fromColor,
            Color toColor,
            Vector3 fromScale,
            Vector3 toScale,
            float duration,
            Ease ease,
            bool isAfterPreviousStep)
        {
            // 段の最初の1本だけAppendで前の段の後ろへつなぎ、残りはJoinで同時に動かす。
            bool needsAppend = isAfterPreviousStep;
            for (int i = 0; i < _justOutlineImages.Length; i++)
            {
                if (_justOutlineZoneIndices[i] != zoneIndex || _justOutlineImages[i] == null)
                {
                    continue;
                }

                MotionHandle colorMotion = LMotion.Create(fromColor, toColor, duration)
                    .WithEase(ease)
                    .BindToColor(_justOutlineImages[i]);
                AddToStep(sequence, colorMotion, ref needsAppend);
            }

            for (int i = 0; i < _justBandRectTransforms.Length; i++)
            {
                if (_justBandZoneIndices[i] != zoneIndex || _justBandRectTransforms[i] == null)
                {
                    continue;
                }

                MotionHandle scaleMotion = LMotion.Create(fromScale, toScale, duration)
                    .WithEase(ease)
                    .BindToLocalScale(_justBandRectTransforms[i]);
                AddToStep(sequence, scaleMotion, ref needsAppend);
            }
        }

        /// <summary>
        ///     段の最初のモーションだけAppendし、以降はJoinでシーケンスへ加える。
        /// </summary>
        /// <param name="sequence"> モーションを加えるシーケンス。 </param>
        /// <param name="motion"> 加えるモーション。 </param>
        /// <param name="needsAppend"> Appendで加える必要がある場合はtrue。加えた後はfalseにする。 </param>
        private static void AddToStep(MotionSequenceBuilder sequence, MotionHandle motion, ref bool needsAppend)
        {
            if (needsAppend)
            {
                sequence.Append(motion);
                needsAppend = false;
                return;
            }

            sequence.Join(motion);
        }

        /// <summary>
        ///     ジャスト成立演出で変えた枠線の色と帯の大きさを通常へ戻す。
        /// </summary>
        private void ResetJustHitFlash()
        {
            UpdateJustOutlineColors();
            for (int i = 0; i < _justBandRectTransforms.Length; i++)
            {
                if (_justBandRectTransforms[i] != null)
                {
                    _justBandRectTransforms[i].localScale = Vector3.one;
                }
            }
        }

        /// <summary>
        ///     ジャスト帯の枠線を載せる、固定幅の入れ物を生成する。
        ///     縦方向はブロックへストレッチさせ、高さのアニメーションへ追従させる。
        /// </summary>
        /// <param name="block"> 帯を付けるブロック。 </param>
        /// <param name="objectName"> 生成するオブジェクト名。 </param>
        /// <param name="innerEdgeAnchorX"> ブロックの中心側の端を表すアンカーX。左側は1、右側は0。 </param>
        /// <param name="centerOffset"> 中心側の端から帯の中心までの距離。左側は負の値。 </param>
        /// <param name="bandWidth"> 帯の幅。 </param>
        /// <returns> 生成した入れ物のRectTransform。 </returns>
        private static RectTransform CreateJustBand(
            RectTransform block, string objectName, float innerEdgeAnchorX, float centerOffset, float bandWidth)
        {
            GameObject bandObject = new GameObject(objectName, typeof(RectTransform));
            bandObject.layer = block.gameObject.layer;
            bandObject.transform.SetParent(block, false);

            RectTransform bandRectTransform = bandObject.GetComponent<RectTransform>();
            bandRectTransform.anchorMin = new Vector2(innerEdgeAnchorX, 0f);
            bandRectTransform.anchorMax = new Vector2(innerEdgeAnchorX, 1f);
            bandRectTransform.pivot = new Vector2(0.5f, 0.5f);
            bandRectTransform.anchoredPosition = new Vector2(centerOffset, 0f);
            bandRectTransform.sizeDelta = new Vector2(bandWidth, 0f);
            return bandRectTransform;
        }

        /// <summary>
        ///     ジャスト帯1つ分の枠線を上下左右の4本で生成する。
        ///     左右の線は帯の内側へ描き、上下の線だけ外へ張り出す。
        ///     上と下の張り出し量は個別に設定できる。
        /// </summary>
        /// <param name="parent"> 枠線を付けるジャスト帯。 </param>
        /// <param name="objectName"> 生成するオブジェクト名の接頭辞。 </param>
        /// <param name="zoneIndex"> ブロックが属する判定ゾーンのインデックス。 </param>
        /// <param name="writeIndex"> 生成した枠線を書き込む位置。 </param>
        /// <returns> 次に書き込む位置。 </returns>
        private int CreateJustOutline(RectTransform parent, string objectName, int zoneIndex, int writeIndex)
        {
            float thickness = Mathf.Max(MIN_OUTLINE_THICKNESS, _effectConfig.JustOutlineThickness);
            float upperExtend = Mathf.Max(0f, _effectConfig.JustOutlineUpperExtend);
            float lowerExtend = Mathf.Max(0f, _effectConfig.JustOutlineLowerExtend);
            Color color = GetJustOutlineColor(zoneIndex);

            // 縦の線は上下の張り出しを足した高さになり、上下で張り出し量が違う分だけ中心がずれる。
            float verticalLineSizeDelta = upperExtend + lowerExtend;
            float verticalLineOffset = (upperExtend - lowerExtend) * 0.5f;

            // 上辺。ブロック上端からupperExtendだけ外に出した位置へ、横いっぱいの線を引く。
            Image topLine = CreateJustOutlineLine(
                parent, $"{objectName}_Top", color,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, upperExtend), new Vector2(0f, thickness));

            // 下辺。ブロック下端からlowerExtendだけ外に出した位置へ引く。
            Image bottomLine = CreateJustOutlineLine(
                parent, $"{objectName}_Bottom", color,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -lowerExtend), new Vector2(0f, thickness));

            // 左辺。縦方向はストレッチアンカーで親へ追従させ、上辺と下辺の間をつなぐ高さにする。
            Image leftLine = CreateJustOutlineLine(
                parent, $"{objectName}_Left", color,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(0f, verticalLineOffset), new Vector2(thickness, verticalLineSizeDelta));

            // 右辺。左辺と左右対称。
            Image rightLine = CreateJustOutlineLine(
                parent, $"{objectName}_Right", color,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(0f, verticalLineOffset), new Vector2(thickness, verticalLineSizeDelta));

            Image[] lines = { topLine, bottomLine, leftLine, rightLine };
            for (int i = 0; i < lines.Length; i++)
            {
                _justOutlineImages[writeIndex] = lines[i];
                _justOutlineZoneIndices[writeIndex] = zoneIndex;
                writeIndex++;
            }

            return writeIndex;
        }

        /// <summary>
        ///     枠線を構成する線を1本生成する。
        /// </summary>
        /// <param name="parent"> 線を付けるブロック。 </param>
        /// <param name="objectName"> 生成するオブジェクト名。 </param>
        /// <param name="color"> 線の色。 </param>
        /// <param name="anchorMin"> アンカーの最小値。 </param>
        /// <param name="anchorMax"> アンカーの最大値。 </param>
        /// <param name="pivot"> ピボット。 </param>
        /// <param name="anchoredPosition"> アンカーからの位置。 </param>
        /// <param name="sizeDelta"> アンカー基準の大きさ。 </param>
        /// <returns> 生成した線のImage。 </returns>
        private Image CreateJustOutlineLine(
            RectTransform parent,
            string objectName,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            GameObject lineObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            lineObject.layer = parent.gameObject.layer;
            lineObject.transform.SetParent(parent, false);

            RectTransform lineRectTransform = lineObject.GetComponent<RectTransform>();
            lineRectTransform.anchorMin = anchorMin;
            lineRectTransform.anchorMax = anchorMax;
            lineRectTransform.pivot = pivot;
            lineRectTransform.anchoredPosition = anchoredPosition;
            lineRectTransform.sizeDelta = sizeDelta;

            Image lineImage = lineObject.GetComponent<Image>();
            lineImage.color = color;
            lineImage.raycastTarget = false;
            return lineImage;
        }

        /// <summary>
        ///     対象拍と同色の連続ブロックを囲み、中央で接する左右の範囲は一つの赤枠にする。
        ///     描画済みブロックと同じ境界を使い、小節末尾より先の表示範囲も含める。
        /// </summary>
        private void RebuildTargetBeatFrames()
        {
            ClearTargetBeatFrames();
            if (!_targetBeatCount.HasValue || _totalBeatBoxCount <= 0 || _canvasGroup == null || _targetBeatFrameRoot == null)
            {
                return;
            }

            var frames = new List<RectTransform>();
            for (int blockIndex = 0; blockIndex < _totalBeatBoxCount; blockIndex++)
            {
                if (!TryGetZoneColor(blockIndex, out Color color, out int zoneIndex) ||
                    _zoneBeatCounts[zoneIndex] != _targetBeatCount.Value)
                {
                    continue;
                }

                // ゾーン境界を別計算せず、色付けと同じ解決方法で連続区間をまとめる。
                int firstBlockIndex = blockIndex;
                while (blockIndex + 1 < _totalBeatBoxCount &&
                    TryGetZoneColor(blockIndex + 1, out Color nextColor, out int nextZoneIndex) &&
                    _zoneBeatCounts[nextZoneIndex] == _targetBeatCount.Value &&
                    nextColor == color)
                {
                    blockIndex++;
                }

                float startDistance = ToDisplayDistance(_layout.GetBlockBoundary(firstBlockIndex));
                float endDistance = ToDisplayDistance(_layout.GetBlockBoundary(blockIndex + 1));
                float start = Mathf.Min(startDistance, endDistance);
                float end = Mathf.Max(startDistance, endDistance);
                // 中央で接する範囲は、左右をつないだ1つの枠にする。
                if (Mathf.Approximately(start, 0f))
                {
                    frames.Add(CreateTargetBeatFrame(
                        "TargetBeatFrame_Center",
                        Vector2.zero,
                        end * 2f));
                    continue;
                }

                float horizontalPosition = (start + end) * 0.5f;
                float width = end - start;
                frames.Add(CreateTargetBeatFrame(
                    $"TargetBeatFrame_Left_{firstBlockIndex}",
                    Vector2.left * horizontalPosition,
                    width));
                frames.Add(CreateTargetBeatFrame(
                    $"TargetBeatFrame_Right_{firstBlockIndex}",
                    Vector2.right * horizontalPosition,
                    width));
            }

            _targetBeatFrames = frames.ToArray();
        }

        /// <summary>
        ///     生成済みのチュートリアル対象枠と再生中の拡縮演出を破棄する。
        /// </summary>
        private void ClearTargetBeatFrames()
        {
            _targetBeatFrameMotion.TryCancel();
            if (_targetBeatFrames != null)
            {
                for (int i = 0; i < _targetBeatFrames.Length; i++)
                {
                    if (_targetBeatFrames[i] != null)
                    {
                        _targetBeatFrames[i].gameObject.SetActive(false);
                        Destroy(_targetBeatFrames[i].gameObject);
                    }
                }
            }

            _targetBeatFrames = Array.Empty<RectTransform>();
        }

        /// <summary>
        ///     指定ゾーンを囲う赤枠を生成し、既存ゲージとスキル強調より前面へ配置する。
        /// </summary>
        /// <param name="objectName"> 生成するオブジェクト名。 </param>
        /// <param name="anchoredPosition"> 対象ゾーン中央の位置。 </param>
        /// <param name="width"> 対象ゾーンの幅。 </param>
        /// <returns> 生成した赤枠のRectTransform。 </returns>
        private RectTransform CreateTargetBeatFrame(string objectName, Vector2 anchoredPosition, float width)
        {
            // ガイドの子として枠のオブジェクトを作り、中央基準で配置する。
            GameObject frameObject = new GameObject(objectName, typeof(RectTransform));
            frameObject.layer = gameObject.layer;
            frameObject.transform.SetParent(_targetBeatFrameRoot, false);
            frameObject.transform.SetAsLastSibling();

            RectTransform frameRectTransform = frameObject.GetComponent<RectTransform>();
            frameRectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            frameRectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            frameRectTransform.pivot = new Vector2(0.5f, 0.5f);
            frameRectTransform.anchoredPosition = anchoredPosition;
            // 枠の大きさは、対象の幅と高さに余白を足した大きさにする。
            float frameWidth = Mathf.Max(
                TARGET_BEAT_FRAME_THICKNESS,
                width + TARGET_BEAT_FRAME_HORIZONTAL_PADDING * 2f);
            float frameHeight = Mathf.Max(
                TARGET_BEAT_FRAME_THICKNESS,
                _outTimingSizeDelta + TARGET_BEAT_FRAME_VERTICAL_PADDING * 2f);
            frameRectTransform.sizeDelta = new Vector2(frameWidth, frameHeight);

            // 上下左右の辺をそれぞれ作る。
            float horizontalEdgeY = (frameHeight - TARGET_BEAT_FRAME_THICKNESS) * 0.5f;
            float verticalEdgeX = (frameWidth - TARGET_BEAT_FRAME_THICKNESS) * 0.5f;
            CreateTargetBeatFrameEdge(
                frameRectTransform,
                "Top",
                Vector2.up * horizontalEdgeY,
                new Vector2(frameWidth, TARGET_BEAT_FRAME_THICKNESS));
            CreateTargetBeatFrameEdge(
                frameRectTransform,
                "Bottom",
                Vector2.down * horizontalEdgeY,
                new Vector2(frameWidth, TARGET_BEAT_FRAME_THICKNESS));
            CreateTargetBeatFrameEdge(
                frameRectTransform,
                "Left",
                Vector2.left * verticalEdgeX,
                new Vector2(TARGET_BEAT_FRAME_THICKNESS, frameHeight));
            CreateTargetBeatFrameEdge(
                frameRectTransform,
                "Right",
                Vector2.right * verticalEdgeX,
                new Vector2(TARGET_BEAT_FRAME_THICKNESS, frameHeight));
            return frameRectTransform;
        }

        /// <summary>
        ///     チュートリアル対象枠を構成する一辺を生成する。
        /// </summary>
        /// <param name="parent"> 枠の親RectTransform。 </param>
        /// <param name="edgeName"> 辺を識別する名前。 </param>
        /// <param name="anchoredPosition"> 辺の位置。 </param>
        /// <param name="sizeDelta"> 辺の大きさ。 </param>
        private void CreateTargetBeatFrameEdge(
            RectTransform parent,
            string edgeName,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            GameObject edgeObject = new GameObject(edgeName, typeof(RectTransform), typeof(Image));
            edgeObject.layer = gameObject.layer;
            edgeObject.transform.SetParent(parent, false);

            RectTransform edgeRectTransform = edgeObject.GetComponent<RectTransform>();
            edgeRectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            edgeRectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            edgeRectTransform.pivot = new Vector2(0.5f, 0.5f);
            edgeRectTransform.anchoredPosition = anchoredPosition;
            edgeRectTransform.sizeDelta = sizeDelta;

            Image edgeImage = edgeObject.GetComponent<Image>();
            edgeImage.color = TARGET_BEAT_FRAME_COLOR;
            edgeImage.raycastTarget = false;
        }

        /// <summary>
        ///     判定ゾーン再構築が必要か判定する。
        /// </summary>
        /// <param name="zones"> 判定ゾーンの一覧。 </param>
        /// <returns> 再構築が必要な場合はtrue。 </returns>
        private bool NeedsRebuild(IReadOnlyList<RhythmGuideZoneDto> zones)
        {
            if (zones == null)
            {
                return false;
            }

            if (zones.Count != _zoneStarts.Length)
            {
                return true;
            }

            for (int i = 0; i < zones.Count; i++)
            {
                if (!Mathf.Approximately(_zoneStarts[i], zones[i].StartNormalized) ||
                    !Mathf.Approximately(_zoneEnds[i], zones[i].EndNormalized) ||
                    _justStarts[i] != zones[i].JustStartNormalized ||
                    _justEnds[i] != zones[i].JustEndNormalized ||
                    _zoneBeatCounts[i] != zones[i].BeatCount)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     判定ゾーン内容をキャッシュする。
        /// </summary>
        /// <param name="zones"> 判定ゾーンの一覧。 </param>
        private void CacheZones(IReadOnlyList<RhythmGuideZoneDto> zones)
        {
            if (zones == null || zones.Count == 0)
            {
                _zoneStarts = Array.Empty<float>();
                _zoneEnds = Array.Empty<float>();
                _justStarts = Array.Empty<float>();
                _justEnds = Array.Empty<float>();
                _zoneBeatCounts = Array.Empty<int>();
                return;
            }

            _zoneStarts = new float[zones.Count];
            _zoneEnds = new float[zones.Count];
            _justStarts = new float[zones.Count];
            _justEnds = new float[zones.Count];
            _zoneBeatCounts = new int[zones.Count];

            for (int i = 0; i < zones.Count; i++)
            {
                _zoneStarts[i] = zones[i].StartNormalized;
                _zoneEnds[i] = zones[i].EndNormalized;
                _justStarts[i] = zones[i].JustStartNormalized;
                _justEnds[i] = zones[i].JustEndNormalized;
                _zoneBeatCounts[i] = zones[i].BeatCount;
            }
        }

        /// <summary>
        ///     判定ゾーン定義からスペクトラム風ビートのブロックを左右対称に生成し、
        ///     生成した表示オブジェクトを出力する。
        /// </summary>
        /// <param name="parent"> 生成したブロックの親オブジェクト。 </param>
        /// <param name="beatHeight"> 1ブロックの初期高さ。 </param>
        /// <param name="totalBeatBoxCount"> 生成したブロック総数。生成できない場合は0。 </param>
        /// <param name="leftBeatImages"> 左側ブロックのImage。 </param>
        /// <param name="rightBeatImages"> 右側ブロックのImage。 </param>
        /// <param name="leftBeatRT"> 左側ブロックのRectTransform。 </param>
        /// <param name="rightBeatRT"> 右側ブロックのRectTransform。 </param>
        /// <param name="handles"> ブロックごとのモーションハンドル。 </param>
        private void InitBeatGUI(
            in GameObject parent,
            float beatHeight,
            out int totalBeatBoxCount,
            out Image[] leftBeatImages,
            out Image[] rightBeatImages,
            out RectTransform[] leftBeatRT,
            out RectTransform[] rightBeatRT,
            out MotionHandle[] handles)
        {
            //Outの初期化
            leftBeatImages = null;
            rightBeatImages = null;
            leftBeatRT = null;
            rightBeatRT = null;
            handles = null;

            if (_zoneStarts == null || _zoneStarts.Length == 0)
            {
                totalBeatBoxCount = 0;
                return;
            }

            if (_beatColor == null || _beatColor.Length < _zoneStarts.Length)
            {
                Debug.LogError($"[{nameof(RhythmGuideBarView)}] _beatColor の長さが判定ゾーン数より少ないです。", this);
                totalBeatBoxCount = 0;
                return;
            }

            //スペクトラム風ビートのブロック数を計算
            int beatBlockCount = _layout.BlockCount;
            totalBeatBoxCount = beatBlockCount;

            //Out配列の初期化
            leftBeatImages = new Image[beatBlockCount];
            rightBeatImages = new Image[beatBlockCount];
            leftBeatRT = new RectTransform[beatBlockCount];
            rightBeatRT = new RectTransform[beatBlockCount];
            handles = new MotionHandle[beatBlockCount];

            //スペクトラム風ビートのブロックを生成
            for (int i = 0; i < beatBlockCount; i++)
            {
                float start = _layout.GetBlockBoundary(i);
                float end = _layout.GetBlockBoundary(i + 1);
                float beatWidth = end - start;
                // 外側から内側へ伸ばす案では、中心側の端の位置を末端から測る。
                float innerEdge = _isInward ? _layout.HalfWidth - end : start;
                float drawWidth = IsFixedStep ? Mathf.Max(1f, beatWidth - STEP_GAP) : beatWidth;
                float height = beatHeight + GetRestSizeDelta(i) - _outTimingSizeDelta;
                Color color = GetTargetColorForIndex(i);

                GameObject leftBeat = new GameObject($"LeftBeat_{i}", typeof(RectTransform), typeof(Image));
                leftBeat.transform.SetParent(parent.transform, false);
                RectTransform leftRT = leftBeat.GetComponent<RectTransform>();
                Image leftImage = leftBeat.GetComponent<Image>();
                leftImage.color = color; //ビートの色を設定
                leftRT.anchoredPosition = Vector2.left * innerEdge;
                leftRT.sizeDelta = new Vector2(drawWidth, height);
                leftRT.pivot = new Vector2(1f, 0.5f);
                leftBeatImages[i] = leftImage;
                leftBeatRT[i] = leftRT;

                GameObject rightBeat = new GameObject($"RightBeat_{i}", typeof(RectTransform), typeof(Image));
                rightBeat.transform.SetParent(parent.transform, false);
                RectTransform rightRT = rightBeat.GetComponent<RectTransform>();
                Image rightImage = rightBeat.GetComponent<Image>();
                rightImage.color = color; //ビートの色を設定
                rightRT.anchoredPosition = Vector2.right * innerEdge;
                rightRT.sizeDelta = new Vector2(drawWidth, height);
                rightRT.pivot = new Vector2(0f, 0.5f);
                rightBeatImages[i] = rightImage;
                rightBeatRT[i] = rightRT;
            }
        }

        /// <summary>
        ///     ブロックインデックスがどの判定ゾーンに属するかを返す。
        ///     ブロックを作り直した時に作る索引を引き、索引の範囲外だけ計算で求める。
        /// </summary>
        /// <param name="blockIndex"> ブロックのインデックス。 </param>
        /// <returns> 属する判定ゾーンのインデックス。 </returns>
        private int GetBeatSectionIndex(int blockIndex)
        {
            if (blockIndex >= 0 && blockIndex < _blockSectionIndices.Length)
            {
                return _blockSectionIndices[blockIndex];
            }

            return ResolveBeatSectionIndex(blockIndex);
        }

        /// <summary>
        ///     全ブロックの判定ゾーンを求め、索引として保持する。
        ///     レイアウトと判定ゾーンを更新した後、ブロックを生成する前に呼ぶ。
        /// </summary>
        private void RebuildBlockSectionIndices()
        {
            int blockCount = Mathf.Max(0, _layout.BlockCount);
            if (_blockSectionIndices.Length != blockCount)
            {
                _blockSectionIndices = blockCount > 0 ? new int[blockCount] : Array.Empty<int>();
            }

            for (int i = 0; i < blockCount; i++)
            {
                _blockSectionIndices[i] = ResolveBeatSectionIndex(i);
            }
        }

        /// <summary>
        ///     ブロックインデックスがどの判定ゾーンに属するかを、判定ゾーンを探索して求める。
        /// </summary>
        /// <param name="blockIndex"> ブロックのインデックス。 </param>
        /// <returns> 属する判定ゾーンのインデックス。 </returns>
        private int ResolveBeatSectionIndex(int blockIndex)
        {
            float position = _layout.GetBlockBarProgress(blockIndex);

            // 判定側と同じくJustを先に解決する。全境界で分割済みなのでブロック内の拍は一定。
            for (int i = 0; i < _justStarts.Length; i++)
            {
                if (position >= _justStarts[i] && position < _justEnds[i])
                {
                    return i;
                }
            }
            // 通常判定は1小節末尾へクランプし、最後の色をタイムアウト端まで延長する。
            position = Mathf.Clamp01(position);
            for (int i = 0; i < _zoneStarts.Length; i++)
            {
                float start = _zoneStarts[i];
                float end = _zoneEnds[i];

                if (position >= start && position <= end)
                {
                    return i;
                }
            }

            return _zoneStarts.Length - 1;
        }

        /// <summary>
        ///     ブロックのCanvasGroupの外にある表示を、CanvasGroupを足して隠すか戻す。
        /// </summary>
        /// <param name="target"> 隠す表示です。 </param>
        /// <param name="isHidden"> 隠す場合はtrue。 </param>
        private static void SetOutsideGroupHidden(Transform target, bool isHidden)
        {
            if (target == null)
            {
                return;
            }

            if (!target.TryGetComponent(out CanvasGroup group))
            {
                if (!isHidden)
                {
                    return;
                }

                group = target.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
            }

            group.alpha = isHidden ? 0f : 1f;
        }
    }
}
