using KillChord.Runtime.View.Persistent.Audio;
using KillChord.Runtime.View.Persistent.Music;
using KillChord.Runtime.View.Persistent.Voice;
using NUnit.Framework;
using System;

namespace KillChord.Tests.EditMode.Audio
{
    /// <summary>
    ///     音源の音量管理への登録が、順番や再利用によらず、有効な間だけ1回になることを確認するテスト。
    /// </summary>
    public sealed class AudioVolumeRegistrationTests
    {
        /// <summary>
        ///     登録窓口を受け取ってから有効になった場合に、1回登録することを確認する。
        /// </summary>
        [Test]
        public void Activate_AfterBind_RegistersOnce()
        {
            CountingRegistrar registrar = new();
            AudioVolumeRegistration registration = CreateRegistration();

            registration.Bind(registrar);
            Assert.That(registrar.RegisterCount, Is.Zero, "有効になるまでは登録しない。");

            registration.Activate();
            registration.Activate();

            Assert.That(registrar.RegisterCount, Is.EqualTo(1));
            Assert.That(registrar.UnregisterCount, Is.Zero);
        }

        /// <summary>
        ///     先に有効になり、後から登録窓口を受け取った場合に、その場で1回登録することを確認する。
        /// </summary>
        [Test]
        public void Bind_WhileActive_RegistersImmediatelyOnce()
        {
            CountingRegistrar registrar = new();
            AudioVolumeRegistration registration = CreateRegistration();

            registration.Activate();
            registration.Bind(registrar);
            registration.Bind(registrar);

            Assert.That(registrar.RegisterCount, Is.EqualTo(1));
            Assert.That(registration.Registrar, Is.SameAs(registrar));
        }

        /// <summary>
        ///     プールで無効と有効を繰り返しても、登録と解除が1回ずつ対になることを確認する。
        /// </summary>
        [Test]
        public void ActivateAndDeactivate_Repeatedly_KeepsRegistrationPaired()
        {
            const int REUSE_COUNT = 3;
            CountingRegistrar registrar = new();
            AudioVolumeRegistration registration = CreateRegistration();
            registration.Bind(registrar);

            for (int i = 0; i < REUSE_COUNT; i++)
            {
                registration.Activate();
                Assert.That(registrar.RegisteredCount, Is.EqualTo(1));

                registration.Deactivate();
                registration.Deactivate();
                Assert.That(registrar.RegisteredCount, Is.Zero);
            }

            Assert.That(registrar.RegisterCount, Is.EqualTo(REUSE_COUNT));
            Assert.That(registrar.UnregisterCount, Is.EqualTo(REUSE_COUNT));
        }

        /// <summary>
        ///     別の登録窓口を受け取った場合に、前の窓口から解除して新しい窓口へ登録することを確認する。
        /// </summary>
        [Test]
        public void Bind_DifferentRegistrarWhileActive_MovesRegistration()
        {
            CountingRegistrar previous = new();
            CountingRegistrar next = new();
            AudioVolumeRegistration registration = CreateRegistration();
            registration.Bind(previous);
            registration.Activate();

            registration.Bind(next);

            Assert.That(previous.RegisteredCount, Is.Zero);
            Assert.That(next.RegisteredCount, Is.EqualTo(1));
        }

        /// <summary>
        ///     登録窓口を受け取らないまま有効と無効を切り替えても、例外が出ないことを確認する。
        /// </summary>
        [Test]
        public void ActivateAndDeactivate_WithoutRegistrar_DoesNotThrow()
        {
            AudioVolumeRegistration registration = CreateRegistration();

            Assert.DoesNotThrow(() =>
            {
                registration.Activate();
                registration.Deactivate();
            });
            Assert.That(registration.Registrar, Is.Null);
        }

        /// <summary>
        ///     登録と解除の処理が無い場合に、生成できないことを確認する。
        /// </summary>
        [Test]
        public void Constructor_WithoutCallbacks_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new AudioVolumeRegistration(null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => new AudioVolumeRegistration(_ => { }, null));
        }

        /// <summary>
        ///     SE Source と同じ形で登録する、テスト対象を生成する。
        /// </summary>
        /// <returns> テスト対象です。 </returns>
        private static AudioVolumeRegistration CreateRegistration()
        {
            return new AudioVolumeRegistration(
                registrar => registrar.RegisterSoundEffect(null),
                registrar => registrar.UnregisterSoundEffect(null));
        }

        /// <summary>
        ///     登録と解除の回数を数える登録窓口。
        /// </summary>
        private sealed class CountingRegistrar : IAudioVolumeRegistrar
        {
            /// <summary> 登録された回数。 </summary>
            public int RegisterCount { get; private set; }

            /// <summary> 解除された回数。 </summary>
            public int UnregisterCount { get; private set; }

            /// <summary> 現在登録されている数。 </summary>
            public int RegisteredCount => RegisterCount - UnregisterCount;

            /// <inheritdoc/>
            public void RegisterSoundEffect(SoundEffectSource source)
            {
                RegisterCount++;
            }

            /// <inheritdoc/>
            public void UnregisterSoundEffect(SoundEffectSource source)
            {
                UnregisterCount++;
            }

            /// <inheritdoc/>
            public void RegisterVoice(VoiceSource source)
            {
                RegisterCount++;
            }

            /// <inheritdoc/>
            public void UnregisterVoice(VoiceSource source)
            {
                UnregisterCount++;
            }
        }
    }
}
