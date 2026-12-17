using KillChord.Runtime.Adaptor.Persistent.Input;
using KillChord.Runtime.View.Persistent.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KillChord.Tests.EditMode.Input
{
    /// <summary>
    ///     PlayerInputView が、準備が終わる前の入力でエラーを出さないことを検証するテストです。
    /// </summary>
    public sealed class PlayerInputViewTests
    {
        /// <summary>
        ///     時刻の取得元が渡される前の視点入力は、例外を出さず通知もしないことを確認します。
        /// </summary>
        [Test]
        public void OnMobileLook_BeforeInitialize_IsIgnored()
        {
            Assert.DoesNotThrow(() => _view.OnMobileLook(InputActionPhase.Performed, Vector2.one));
            Assert.That(_notifiedCount, Is.Zero);
        }

        /// <summary>
        ///     時刻の取得元が渡された後の視点入力は、通知することを確認します。
        /// </summary>
        [Test]
        public void OnMobileLook_AfterInitialize_Notifies()
        {
            _view.Initialize(new InputTimestampProvider());
            _view.OnMobileLook(InputActionPhase.Performed, Vector2.one);

            Assert.That(_notifiedCount, Is.EqualTo(1));
        }

        private GameObject _gameObject;
        private PlayerInputView _view;
        private int _notifiedCount;

        /// <summary>
        ///     検証対象を生成します。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject(nameof(PlayerInputViewTests));
            _view = _gameObject.AddComponent<PlayerInputView>();
            _notifiedCount = 0;
            _view.OnMobileLookInput += _ => _notifiedCount++;
        }

        /// <summary>
        ///     検証対象を破棄します。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
        }
    }
}
