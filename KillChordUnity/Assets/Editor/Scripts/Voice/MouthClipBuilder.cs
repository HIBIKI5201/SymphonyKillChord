using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KillChord.Editor.Voice
{
    /// <summary>
    ///     口の形の並びから、口のシェイプだけを動かすアニメーションクリップを作る。
    /// </summary>
    internal sealed class MouthClipBuilder
    {
        /// <summary>
        ///     口のシェイプを持つモデルを指定して生成する。
        /// </summary>
        /// <param name="modelRoot"> Animatorが付くモデルのルート。 </param>
        public MouthClipBuilder(GameObject modelRoot)
        {
            _aBinding = FindBinding(modelRoot, A_SHAPE_KEYWORD);
            _iBinding = FindBinding(modelRoot, I_SHAPE_KEYWORD);
            _teethBinding = FindBinding(modelRoot, TEETH_SHAPE_KEYWORD);
        }

        /// <summary>
        ///     クリップを作る。同じパスにあれば、参照が切れないよう中身だけを差し替える。
        /// </summary>
        /// <param name="assetPath"> クリップの保存先。 </param>
        /// <param name="frames"> 一定間隔の口の形。 </param>
        /// <param name="frameRate"> 1秒あたりの口の形の数。 </param>
        /// <param name="durationSeconds"> 音声の長さ（秒）。 </param>
        /// <returns> 保存したクリップ。 </returns>
        public AnimationClip Build(string assetPath, MouthShapeWeights[] frames, int frameRate, float durationSeconds)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            bool isNew = clip == null;
            if (isNew)
            {
                clip = new AnimationClip();
            }

            clip.ClearCurves();
            clip.frameRate = frameRate;
            SetCurve(clip, _aBinding, frames, shape => shape.A, durationSeconds);
            SetCurve(clip, _iBinding, frames, shape => shape.I, durationSeconds);
            SetCurve(clip, _teethBinding, frames, shape => shape.Teeth, durationSeconds);

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, assetPath);
            }

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private const string A_SHAPE_KEYWORD = "Mouth_of_A";
        private const string I_SHAPE_KEYWORD = "Mouth_of_I";
        private const string TEETH_SHAPE_KEYWORD = "TeethShape";
        private const string BLEND_SHAPE_PROPERTY_PREFIX = "blendShape.";
        private const float MAX_SHAPE_WEIGHT = 100f;

        // 見た目が変わらない範囲でキーを減らすための許容差（シェイプの重み0〜100のうち）。
        private const float KEY_TOLERANCE = 2f;

        private readonly EditorCurveBinding _aBinding;
        private readonly EditorCurveBinding _iBinding;
        private readonly EditorCurveBinding _teethBinding;

        /// <summary>
        ///     名前に指定の語を含むシェイプを探し、カーブの割り当て先を作る。
        /// </summary>
        private static EditorCurveBinding FindBinding(GameObject modelRoot, string keyword)
        {
            foreach (SkinnedMeshRenderer renderer in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = renderer.sharedMesh;
                for (int i = 0; mesh != null && i < mesh.blendShapeCount; i++)
                {
                    string shapeName = mesh.GetBlendShapeName(i);
                    if (shapeName.Contains(keyword, StringComparison.Ordinal))
                    {
                        return EditorCurveBinding.FloatCurve(
                            AnimationUtility.CalculateTransformPath(renderer.transform, modelRoot.transform),
                            typeof(SkinnedMeshRenderer),
                            BLEND_SHAPE_PROPERTY_PREFIX + shapeName);
                    }
                }
            }

            throw new InvalidDataException($"{modelRoot.name} に、名前に {keyword} を含むシェイプがありません。");
        }

        /// <summary>
        ///     シェイプ1つ分のカーブを設定する。音声の終わりでは必ず口を閉じる。
        /// </summary>
        private static void SetCurve(
            AnimationClip clip,
            EditorCurveBinding binding,
            MouthShapeWeights[] frames,
            Func<MouthShapeWeights, float> selector,
            float durationSeconds)
        {
            List<Vector2> points = new();
            for (int i = 0; i < frames.Length; i++)
            {
                float time = i / clip.frameRate;
                if (time >= durationSeconds)
                {
                    break;
                }

                points.Add(new Vector2(time, Mathf.Clamp01(selector(frames[i])) * MAX_SHAPE_WEIGHT));
            }

            points.Add(new Vector2(durationSeconds, 0f));

            bool[] isKept = new bool[points.Count];
            isKept[0] = true;
            isKept[^1] = true;
            MarkKeptPoints(points, 0, points.Count - 1, isKept);

            AnimationCurve curve = new();
            for (int i = 0; i < points.Count; i++)
            {
                if (isKept[i])
                {
                    curve.AddKey(new Keyframe(points[i].x, points[i].y));
                }
            }

            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }

            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        /// <summary>
        ///     両端を結ぶ直線から許容差を超えて離れる点を、残すキーとして再帰的に印を付ける。
        /// </summary>
        private static void MarkKeptPoints(List<Vector2> points, int first, int last, bool[] isKept)
        {
            float maxDifference = KEY_TOLERANCE;
            int farthest = -1;
            for (int i = first + 1; i < last; i++)
            {
                float ratio = Mathf.InverseLerp(points[first].x, points[last].x, points[i].x);
                float difference = Mathf.Abs(points[i].y - Mathf.Lerp(points[first].y, points[last].y, ratio));
                if (difference > maxDifference)
                {
                    maxDifference = difference;
                    farthest = i;
                }
            }

            if (farthest < 0)
            {
                return;
            }

            isKept[farthest] = true;
            MarkKeptPoints(points, first, farthest, isKept);
            MarkKeptPoints(points, farthest, last, isKept);
        }
    }
}
