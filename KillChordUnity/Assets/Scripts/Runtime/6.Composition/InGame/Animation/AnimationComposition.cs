using KillChord.Runtime.Adaptor.InGame.Animation;
using KillChord.Runtime.Adaptor.InGame.Music;
using KillChord.Runtime.View;
using KillChord.Runtime.View.InGame.Player;
using System;
using System.Collections.Generic;
using UnityEngine;
using KillChord.Runtime.View.InGame.Animation;

namespace KillChord.Runtime.Composition.InGame.Animation
{
    /// <summary>
    ///     キャラクターアニメーションの依存関係を構築する。
    /// </summary>
    public sealed class AnimationComposition
    {
        /// <summary>
        ///     キャラクターアニメーションを初期化して返す。
        /// </summary>
        /// <param name="view"> アニメーション再生View。 </param>
        /// <param name="config"> キャラクター共通のアニメーション設定。 </param>
        /// <param name="musicSyncState"> BPM参照元。 </param>
        /// <param name="justSlowMotionViewModel"> ジャストのスローモーションの再生倍率の参照元。未指定ならスローをかけない。 </param>
        /// <param name="isAttackSlowMotionExcluded"> 攻撃の構えと攻撃のクリップにスローをかけないならtrueです。 </param>
        /// <returns> 初期化済みのView側依存群。 </returns>
        public ICharacterAnimationViewContext Init(
            CharacterAnimationView view,
            CharacterAnimationCatalogConfig config,
            MusicSyncState musicSyncState,
            JustSlowMotionViewModel justSlowMotionViewModel = null,
            bool isAttackSlowMotionExcluded = false)
        {
            return InitInternal(
                view,
                config,
                musicSyncState,
                null,
                justSlowMotionViewModel,
                isAttackSlowMotionExcluded,
                (playbackMap, animationSpeedProvider, timingCalculator) =>
                    new CharacterAnimationSignal(
                        playbackMap,
                        animationSpeedProvider,
                        timingCalculator));
        }

        /// <summary>
        ///     プレイヤー固有の攻撃アニメーション設定を含めて初期化する。
        /// </summary>
        /// <param name="view"> アニメーション再生View。 </param>
        /// <param name="config"> キャラクター共通のアニメーション設定。 </param>
        /// <param name="musicSyncState"> BPM参照元。 </param>
        /// <param name="playerAttackConfig"> プレイヤー攻撃アニメーション設定。 </param>
        /// <param name="justSlowMotionViewModel"> ジャストのスローモーションの再生倍率の参照元。未指定ならスローをかけない。 </param>
        /// <returns> 初期化済みのView側依存群。 </returns>
        public ICharacterAnimationViewContext InitForPlayer(
            CharacterAnimationView view,
            CharacterAnimationCatalogConfig config,
            MusicSyncState musicSyncState,
            PlayerAttackAnimationConfig playerAttackConfig,
            JustSlowMotionViewModel justSlowMotionViewModel = null)
        {
            return InitInternal(
                view,
                config,
                musicSyncState,
                playerAttackConfig,
                justSlowMotionViewModel,
                false,
                (playbackMap, animationSpeedProvider, timingCalculator) =>
                    new PlayerCharacterAnimationSignal(
                        playbackMap,
                        animationSpeedProvider,
                        timingCalculator));
        }

        /// <summary>
        ///     共通のクリップ一覧を構築し、指定されたSignalでアニメーションを初期化する。
        /// </summary>
        /// <param name="view"> アニメーション再生View。 </param>
        /// <param name="config"> キャラクター共通のアニメーション設定。 </param>
        /// <param name="musicSyncState"> BPM参照元。 </param>
        /// <param name="playerAttackConfig"> プレイヤー攻撃アニメーション設定。 </param>
        /// <param name="justSlowMotionViewModel"> ジャストのスローモーションの再生倍率の参照元です。 </param>
        /// <param name="isAttackSlowMotionExcluded"> 攻撃の構えと攻撃のクリップにスローをかけないならtrueです。 </param>
        /// <param name="signalFactory"> Signal生成処理です。 </param>
        /// <returns> 初期化済みのView側依存群。 </returns>
        private ICharacterAnimationViewContext InitInternal(
            CharacterAnimationView view,
            CharacterAnimationCatalogConfig config,
            MusicSyncState musicSyncState,
            PlayerAttackAnimationConfig playerAttackConfig,
            JustSlowMotionViewModel justSlowMotionViewModel,
            bool isAttackSlowMotionExcluded,
            Func<
                CharacterAnimationPlaybackMap,
                Func<float>,
                CharacterAnimationOneShotTimingCalculator,
                CharacterAnimationSignal> signalFactory)
        {
            // 基本の種類ごとのクリップとブレンドのフレーム数を用意する。
            var baseClipTypes = (CharacterAnimationClipType[])Enum.GetValues(typeof(CharacterAnimationClipType));
            var baseClips = new AnimationClip[baseClipTypes.Length];
            var baseEnterBlendFrameCounts = new int[baseClipTypes.Length];
            var baseExitBlendFrameCounts = new int[baseClipTypes.Length];
            var oneShotIndices = new Dictionary<string, int>();
            var attackIndices = new Dictionary<int, int>();
            var combinedClips = new List<AnimationClip>(baseClips.Length);
            var combinedEnterBlendFrameCounts = new List<int>(baseClips.Length);
            var combinedExitBlendFrameCounts = new List<int>(baseClips.Length);

            int defaultEnterBlendFrameCount = config != null
                ? config.EnterBlendFrameCount
                : 0;
            int defaultExitBlendFrameCount = config != null
                ? config.ExitBlendFrameCount
                : 0;

            // キーの無いエントリを、基本の種類のクリップとして登録する。
            if (config != null && config.Entries != null)
            {
                for (int i = 0; i < config.Entries.Count; i++)
                {
                    CharacterAnimationCatalogEntry entry = config.Entries[i];
                    if (entry.Clip == null)
                    {
                        if (!string.IsNullOrWhiteSpace(entry.Key))
                        {
                            Debug.LogError(
                                $"[{nameof(AnimationComposition)}] ワンショットアニメーションのクリップが設定されていません。Key: {entry.Key}",
                                view);
                        }

                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(entry.Key))
                    {
                        int index = (int)entry.ClipType;
                        baseClips[index] = entry.Clip;
                        baseEnterBlendFrameCounts[index] = ResolveBlendFrameCount(
                            entry.EnterBlendFrameCount,
                            defaultEnterBlendFrameCount);
                        baseExitBlendFrameCounts[index] = ResolveBlendFrameCount(
                            entry.ExitBlendFrameCount,
                            defaultExitBlendFrameCount);
                    }
                }
            }

            // クリップの一覧を、基本のクリップ・攻撃のクリップ・キー付きのワンショットのクリップの順に並べる。
            for (int i = 0; i < baseClips.Length; i++)
            {
                combinedClips.Add(baseClips[i]);
                combinedEnterBlendFrameCounts.Add(baseEnterBlendFrameCounts[i]);
                combinedExitBlendFrameCounts.Add(baseExitBlendFrameCounts[i]);
            }

            if (playerAttackConfig != null && playerAttackConfig.Entries != null)
            {
                for (int i = 0; i < playerAttackConfig.Entries.Count; i++)
                {
                    PlayerAttackAnimationEntry entry = playerAttackConfig.Entries[i];
                    if (entry.Clip == null)
                    {
                        continue;
                    }

                    attackIndices[entry.BeatType] = combinedClips.Count;
                    combinedClips.Add(entry.Clip);
                    combinedEnterBlendFrameCounts.Add(ResolveBlendFrameCount(
                        entry.EnterBlendFrameCount,
                        defaultEnterBlendFrameCount));
                    combinedExitBlendFrameCounts.Add(ResolveBlendFrameCount(
                        entry.ExitBlendFrameCount,
                        defaultExitBlendFrameCount));
                }
            }

            if (config != null && config.Entries != null)
            {
                for (int i = 0; i < config.Entries.Count; i++)
                {
                    CharacterAnimationCatalogEntry entry = config.Entries[i];
                    if (entry.Clip == null || string.IsNullOrWhiteSpace(entry.Key))
                    {
                        continue;
                    }

                    oneShotIndices[entry.Key] = combinedClips.Count;
                    combinedClips.Add(entry.Clip);
                    combinedEnterBlendFrameCounts.Add(ResolveBlendFrameCount(
                        entry.EnterBlendFrameCount,
                        defaultEnterBlendFrameCount));
                    combinedExitBlendFrameCounts.Add(ResolveBlendFrameCount(
                        entry.ExitBlendFrameCount,
                        defaultExitBlendFrameCount));
                }
            }

            // 各クリップの長さを求める。
            var clipLengths = new float[combinedClips.Count];
            for (int i = 0; i < combinedClips.Count; i++)
            {
                clipLengths[i] = combinedClips[i] != null
                    ? combinedClips[i].length
                    : 0f;
            }

            // 再生の対応表とシグナルを作り、ビューを初期化する。
            CharacterAnimationViewModel viewModel = new CharacterAnimationViewModel();
            CharacterAnimationPlaybackMap playbackMap = new CharacterAnimationPlaybackMap(
                attack: (int)CharacterAnimationClipType.Attack,
                dodge: (int)CharacterAnimationClipType.Dodge,
                clipLengths: clipLengths,
                enterBlendFrameCounts: combinedEnterBlendFrameCounts.ToArray(),
                exitBlendFrameCounts: combinedExitBlendFrameCounts.ToArray(),
                damage: -1,
                oneShotIndices: oneShotIndices,
                attackIndices: attackIndices);
            CharacterAnimationOneShotTimingCalculator timingCalculator = new CharacterAnimationOneShotTimingCalculator();
            Func<float> animationSpeedProvider = () => GetAnimationSpeed(musicSyncState);
            CharacterAnimationSignal signal = signalFactory.Invoke(
                playbackMap,
                animationSpeedProvider,
                timingCalculator);
            CharacterAnimationViewContext context = new CharacterAnimationViewContext(viewModel, signal);

            view.Initialize(
                context,
                combinedClips.ToArray(),
                musicSyncState,
                justSlowMotionViewModel,
                isAttackSlowMotionExcluded);
            return context;
        }

        /// <summary>
        ///     現在のBPMからアニメーション再生速度を取得する。
        /// </summary>
        /// <param name="musicSyncState"> 音楽同期状態です。 </param>
        /// <returns> 再生速度です。 </returns>
        private static float GetAnimationSpeed(MusicSyncState musicSyncState)
        {
            const float baseBpm = 60f;

            return musicSyncState == null
                ? 1f
                : Mathf.Max(1f, (float)musicSyncState.Bpm) / baseBpm;
        }

        /// <summary>
        ///     EntryとCatalog全体設定から使用するブレンドフレーム数を解決する。
        /// </summary>
        /// <param name="entryFrameCount"> Entry側のフレーム数です。 </param>
        /// <param name="defaultFrameCount"> Catalog側の既定フレーム数です。 </param>
        /// <returns> 使用するブレンドフレーム数です。 </returns>
        private static int ResolveBlendFrameCount(int entryFrameCount, int defaultFrameCount)
        {
            return entryFrameCount > 0
                ? entryFrameCount
                : defaultFrameCount;
        }
    }
}
