using System;
using System.Collections.Generic;
using uLipSync;
using UnityEngine;

namespace KillChord.Editor.Voice
{
    /// <summary>
    ///     uLipSyncで音声を解析し、一定間隔の口の形の並びを作る。
    /// </summary>
    internal sealed class VoiceLipSyncAnalyzer
    {
        /// <summary> 1秒あたりの解析回数。 </summary>
        public const int FRAME_RATE = 60;

        /// <summary>
        ///     解析に使うプロファイルを指定して生成する。
        /// </summary>
        /// <param name="profile"> 音素を見分けるためのuLipSyncのプロファイル。 </param>
        public VoiceLipSyncAnalyzer(Profile profile)
        {
            _profile = profile != null ? profile : throw new ArgumentNullException(nameof(profile));
        }

        /// <summary>
        ///     音声全体を解析する。
        /// </summary>
        /// <param name="wave"> 解析する音声。 </param>
        /// <returns> 音声の先頭から 1 / FRAME_RATE 秒ごとの口の形。 </returns>
        public MouthShapeWeights[] Analyze(PcmWaveFile wave)
        {
            int sampleRate = AudioSettings.outputSampleRate;
            float[] samples = wave.Resample(sampleRate);
            float[] buffer = new float[sampleRate / FRAME_RATE];
            MouthShapeWeights[] frames = new MouthShapeWeights[Mathf.CeilToInt(wave.DurationSeconds * FRAME_RATE) + 1];

            GameObject gameObject = new(nameof(VoiceLipSyncAnalyzer)) { hideFlags = HideFlags.HideAndDontSave };
            uLipSync.uLipSync lipSync = gameObject.AddComponent<uLipSync.uLipSync>();
            try
            {
                uLipSyncBlendShape smoother = CreateSmoother(gameObject);
                lipSync.OnBakeStart(_profile);
                smoother.OnAnimationBakeStart();

                // 解析と平滑化で口の動きが音より遅れる分だけ、結果を前へずらして記録する。
                for (int i = 0; i < frames.Length + LEAD_FRAMES; i++)
                {
                    CopySamples(samples, i * buffer.Length, buffer);
                    lipSync.OnBakeUpdate(buffer, 1);
                    smoother.OnAnimationBakeUpdate(lipSync.result, 1f / FRAME_RATE);

                    if (i >= LEAD_FRAMES)
                    {
                        frames[i - LEAD_FRAMES] = ToMouthShape(smoother.GetPropertyWeights());
                    }
                }
            }
            finally
            {
                lipSync.OnBakeEnd();
                UnityEngine.Object.DestroyImmediate(gameObject);
            }

            return frames;
        }

        // 解析の窓（約0.06秒）の中心と、平滑化の遅れを合わせた時間。
        private const int LEAD_FRAMES = 5;

        // モデルにある口のシェイプは「あ」「い」と歯の開きだけなので、ほかの母音はその組み合わせで近い形にする。
        // 「-」は母音と判定できない音。小さな声が多いため、口を閉じずに少しだけ開く。
        private static readonly (string Phoneme, MouthShapeWeights Shape)[] PHONEME_SHAPES =
        {
            ("A", new MouthShapeWeights(1f, 0f, 1f)),
            ("I", new MouthShapeWeights(0f, 0.8f, 0.2f)),
            ("U", new MouthShapeWeights(0.3f, 0f, 0.3f)),
            ("E", new MouthShapeWeights(0.4f, 0.5f, 0.5f)),
            ("O", new MouthShapeWeights(0.7f, 0f, 0.7f)),
            ("-", new MouthShapeWeights(0.2f, 0f, 0.2f)),
        };

        private readonly Profile _profile;

        /// <summary>
        ///     音素ごとの重みを滑らかにするコンポーネントを作る。
        /// </summary>
        private static uLipSyncBlendShape CreateSmoother(GameObject gameObject)
        {
            uLipSyncBlendShape smoother = gameObject.AddComponent<uLipSyncBlendShape>();
            smoother.maxBlendShapeValue = 1f;
            foreach ((string phoneme, _) in PHONEME_SHAPES)
            {
                // 番号が負の項目は結果に含まれないため、使わないシェイプの番号として0を入れておく。
                smoother.blendShapes.Add(new uLipSyncBlendShape.BlendShapeInfo { phoneme = phoneme, index = 0 });
            }

            return smoother;
        }

        /// <summary>
        ///     指定した位置から1回分のサンプルを写す。音声の終わりより後は無音にする。
        /// </summary>
        private static void CopySamples(float[] samples, int offset, float[] buffer)
        {
            int count = Mathf.Clamp(samples.Length - offset, 0, buffer.Length);
            if (count > 0)
            {
                Array.Copy(samples, offset, buffer, 0, count);
            }

            Array.Clear(buffer, count, buffer.Length - count);
        }

        /// <summary>
        ///     音素ごとの重みを、モデルにあるシェイプの重みへ直す。
        /// </summary>
        private static MouthShapeWeights ToMouthShape(IReadOnlyList<float> phonemeWeights)
        {
            MouthShapeWeights result = default;
            for (int i = 0; i < PHONEME_SHAPES.Length; i++)
            {
                result += PHONEME_SHAPES[i].Shape * phonemeWeights[i];
            }

            return result;
        }
    }
}
