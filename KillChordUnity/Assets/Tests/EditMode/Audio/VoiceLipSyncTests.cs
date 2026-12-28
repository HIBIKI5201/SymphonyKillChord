using KillChord.Runtime.View.Persistent.Voice;
using NUnit.Framework;
using UnityEngine;

namespace KillChord.Tests.EditMode.Audio
{
    /// <summary>
    ///     Voiceの再生状況から、正しい口パクのクリップと再生位置を選べることを確認するテスト。
    /// </summary>
    public sealed class VoiceLipSyncTests
    {
        /// <summary>
        ///     テスト用の対応表を作る。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<VoiceLipSyncConfig>();
            _config.SetEntries(new[]
            {
                new VoiceLipSyncEntry(SINGLE_CUE, 48000, null),
                new VoiceLipSyncEntry(RANDOM_CUE, 24000, null),
                new VoiceLipSyncEntry(RANDOM_CUE, 36000, null),
            });
            _tracker = new VoiceLipSyncTracker(_config, CLOSE_SECONDS);
        }

        /// <summary>
        ///     作った対応表を破棄する。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        /// <summary>
        ///     波形が1つのCueは、サンプル数が分からなくても選べることを確認する。
        /// </summary>
        [Test]
        public void FindEntryIndex_SingleWave_DoesNotNeedSampleCount()
        {
            Assert.That(_config.FindEntryIndex(SINGLE_CUE, 0), Is.EqualTo(0));
        }

        /// <summary>
        ///     波形が複数のCueは、サンプル数の最も近い波形を選ぶことを確認する。
        /// </summary>
        [TestCase(24000, 1)]
        [TestCase(36010, 2)]
        [TestCase(0, VoiceLipSyncConfig.NOT_FOUND_INDEX)]
        public void FindEntryIndex_RandomWave_SelectsBySampleCount(long sampleCount, int expected)
        {
            Assert.That(_config.FindEntryIndex(RANDOM_CUE, sampleCount), Is.EqualTo(expected));
        }

        /// <summary>
        ///     対応の無いCueでは見つからないことを確認する。
        /// </summary>
        [Test]
        public void FindEntryIndex_UnknownCue_ReturnsNotFound()
        {
            Assert.That(_config.HasCue(UNKNOWN_CUE), Is.False);
            Assert.That(_config.FindEntryIndex(UNKNOWN_CUE, 48000), Is.EqualTo(VoiceLipSyncConfig.NOT_FOUND_INDEX));
        }

        /// <summary>
        ///     再生中は、音声の再生位置をそのままクリップの再生位置に使うことを確認する。
        /// </summary>
        [Test]
        public void UpdatePlaying_FollowsPlayedSeconds()
        {
            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(1, SINGLE_CUE, 48000, 0.25d), DELTA_TIME);

            Assert.That(_tracker.ClipIndex, Is.EqualTo(0));
            Assert.That(_tracker.ClipTime, Is.EqualTo(0.25d));
            Assert.That(_tracker.Weight, Is.EqualTo(1f));
        }

        /// <summary>
        ///     ランダム再生のCueは、波形が分かった時点でクリップが決まることを確認する。
        /// </summary>
        [Test]
        public void UpdatePlaying_RandomWave_WaitsForSampleCount()
        {
            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(1, RANDOM_CUE, 0, 0d), DELTA_TIME);
            Assert.That(_tracker.Weight, Is.Zero, "波形が分かるまでは口を動かさない。");

            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(1, RANDOM_CUE, 36000, 0.05d), DELTA_TIME);
            Assert.That(_tracker.ClipIndex, Is.EqualTo(2));
            Assert.That(_tracker.Weight, Is.EqualTo(1f));
        }

        /// <summary>
        ///     次のVoiceが始まったら、新しいクリップへ切り替わることを確認する。
        /// </summary>
        [Test]
        public void UpdatePlaying_NewPlayback_SwitchesClip()
        {
            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(1, RANDOM_CUE, 24000, 0.1d), DELTA_TIME);
            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(2, RANDOM_CUE, 36000, 0d), DELTA_TIME);

            Assert.That(_tracker.ClipIndex, Is.EqualTo(2));
            Assert.That(_tracker.ClipTime, Is.Zero);
        }

        /// <summary>
        ///     Voiceが止まったら、設定した時間で口を閉じきることを確認する。
        /// </summary>
        [Test]
        public void UpdateStopped_ClosesMouthOverTime()
        {
            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(1, SINGLE_CUE, 48000, 0.25d), DELTA_TIME);

            _tracker.UpdateStopped(CLOSE_SECONDS / 2f);
            Assert.That(_tracker.Weight, Is.EqualTo(0.5f).Within(0.001f));

            _tracker.UpdateStopped(CLOSE_SECONDS);
            Assert.That(_tracker.Weight, Is.Zero);
        }

        /// <summary>
        ///     対応の無いVoiceが始まったら、直前の口の形から閉じることを確認する。
        /// </summary>
        [Test]
        public void UpdatePlaying_UnknownCue_ClosesMouth()
        {
            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(1, SINGLE_CUE, 48000, 0.25d), DELTA_TIME);
            _tracker.UpdatePlaying(new VoicePlaybackSnapshot(2, UNKNOWN_CUE, 48000, 0d), CLOSE_SECONDS);

            Assert.That(_tracker.Weight, Is.Zero);
        }

        private const string SINGLE_CUE = "VOICE_Single";
        private const string RANDOM_CUE = "VOICE_Random";
        private const string UNKNOWN_CUE = "VOICE_Unknown";
        private const float CLOSE_SECONDS = 0.1f;
        private const float DELTA_TIME = 1f / 60f;

        private VoiceLipSyncConfig _config;
        private VoiceLipSyncTracker _tracker;
    }
}
