using SymphonyFramework.Debugger;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.DebugWorld.ScreenFilter
{
    /// <summary>
    ///     画面全体の明るさと白黒化をキーで切り替え、今の状態をデバッグHUDに出すクラスです。
    ///     <para> 描き終わった画面を加工するため、UIにも効きます。カメラとポストプロセスの設定は変えません。 </para>
    ///     <para> どちらも既定のときは画面に触れないため、切れば必ず元の見た目に戻ります。 </para>
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed partial class DebugScreenFilterView : MonoBehaviour
    {
        private const string SHADER_NAME = "Hidden/KillChord/DebugScreenFilter";
        private const int DEFAULT_BRIGHTNESS_INDEX = 2;
        private static readonly int BRIGHTNESS_PROPERTY_ID = Shader.PropertyToID("_Brightness");
        private static readonly int SATURATION_PROPERTY_ID = Shader.PropertyToID("_Saturation");
        private static readonly int SCREEN_SCALE_OFFSET_PROPERTY_ID = Shader.PropertyToID("_ScreenScaleOffset");
        private static readonly Key GRAYSCALE_KEY = Key.F9;
        private static readonly Key BRIGHTNESS_KEY = Key.F10;

        /// <summary> 選べる明るさの倍率です。 </summary>
        private static readonly float[] BRIGHTNESS_STEPS = { 0.5f, 0.75f, 1f, 1.25f, 1.5f };

        private readonly WaitForEndOfFrame _endOfFrame = new();
        private Material _material;
        private RenderTexture _capturedScreen;
        private Coroutine _filterCoroutine;
        private int _brightnessIndex = DEFAULT_BRIGHTNESS_INDEX;
        private bool _isGrayscale;
        private bool _isShaderMissing;

        /// <summary> 画面の見た目を変えている場合はtrueです。 </summary>
        private bool IsFilterActive => _isGrayscale || _brightnessIndex != DEFAULT_BRIGHTNESS_INDEX;

        private void Start()
        {
            // ゲームの終了まで残るため、解除はHUDの後始末に任せる。
            HUD.AddText(CreateStatusText);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard[GRAYSCALE_KEY].wasPressedThisFrame)
            {
                _isGrayscale = !_isGrayscale;
                ApplySettings();
            }

            if (keyboard[BRIGHTNESS_KEY].wasPressedThisFrame)
            {
                _brightnessIndex = (_brightnessIndex + 1) % BRIGHTNESS_STEPS.Length;
                ApplySettings();
            }
        }

        private void OnDestroy()
        {
            StopFilter();
            if (_material != null)
            {
                Destroy(_material);
                _material = null;
            }
        }

        /// <summary>
        ///     今の設定をシェーダーへ渡し、必要なときだけ画面の加工を動かします。
        /// </summary>
        private void ApplySettings()
        {
            if (!IsFilterActive || !TryPrepareMaterial())
            {
                StopFilter();
                return;
            }

            _material.SetFloat(BRIGHTNESS_PROPERTY_ID, BRIGHTNESS_STEPS[_brightnessIndex]);
            _material.SetFloat(SATURATION_PROPERTY_ID, _isGrayscale ? 0f : 1f);
            _filterCoroutine ??= StartCoroutine(FilterScreen());
        }

        /// <summary>
        ///     加工に使うマテリアルを用意します。
        /// </summary>
        /// <returns> 用意できた場合はtrueです。 </returns>
        private bool TryPrepareMaterial()
        {
            if (_material != null)
            {
                return true;
            }

            Shader shader = Shader.Find(SHADER_NAME);
            _isShaderMissing = shader == null;
            if (_isShaderMissing)
            {
                Debug.LogWarning(
                    $"[{nameof(DebugScreenFilterView)}] {SHADER_NAME} がビルドに含まれていないため、画面の見た目を変えられません。",
                    this);
                return false;
            }

            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            // 上から下へ並ぶグラフィックスAPIでは、写し取った画面が上下逆になる。
            // mainTextureScaleはGraphics.Blitに上書きされて効かないため、専用の値で渡す。
            _material.SetVector(
                SCREEN_SCALE_OFFSET_PROPERTY_ID,
                SystemInfo.graphicsUVStartsAtTop ? new Vector4(1f, -1f, 0f, 1f) : new Vector4(1f, 1f, 0f, 0f));
            return true;
        }

        /// <summary>
        ///     UIまで描き終わった画面を写し取り、加工して描き戻します。
        /// </summary>
        /// <returns> フレームの終わりごとに再開する列挙子です。 </returns>
        private IEnumerator FilterScreen()
        {
            while (true)
            {
                yield return _endOfFrame;
                EnsureCapturedScreen();
                ScreenCapture.CaptureScreenshotIntoRenderTexture(_capturedScreen);
                Graphics.Blit(_capturedScreen, (RenderTexture)null, _material);
            }
        }

        /// <summary>
        ///     今の画面と同じ大きさの写し取り先を用意します。
        /// </summary>
        private void EnsureCapturedScreen()
        {
            if (_capturedScreen != null
                && _capturedScreen.width == Screen.width
                && _capturedScreen.height == Screen.height)
            {
                return;
            }

            ReleaseCapturedScreen();
            _capturedScreen = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32)
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
        }

        /// <summary>
        ///     画面の加工を止め、写し取り先を解放します。
        /// </summary>
        private void StopFilter()
        {
            if (_filterCoroutine != null)
            {
                StopCoroutine(_filterCoroutine);
                _filterCoroutine = null;
            }

            ReleaseCapturedScreen();
        }

        /// <summary>
        ///     写し取り先を解放します。
        /// </summary>
        private void ReleaseCapturedScreen()
        {
            if (_capturedScreen == null)
            {
                return;
            }

            _capturedScreen.Release();
            Destroy(_capturedScreen);
            _capturedScreen = null;
        }

        /// <summary>
        ///     デバッグHUDに出す、今の状態と操作キーの文を作ります。
        /// </summary>
        /// <returns> 表示する文です。 </returns>
        private string CreateStatusText()
        {
            if (_isShaderMissing)
            {
                return "Screen filter: shader is not included in this build";
            }

            return $"Grayscale: {(_isGrayscale ? "ON" : "OFF")} [{GRAYSCALE_KEY}]"
                + $" / Brightness: x{BRIGHTNESS_STEPS[_brightnessIndex]:0.00} [{BRIGHTNESS_KEY}]";
        }
    }
}
