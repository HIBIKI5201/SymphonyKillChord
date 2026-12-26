using System;

namespace KillChord.Runtime.View.Persistent.Audio
{
    /// <summary>
    ///     音源1つ分の、音量管理への登録状態を持つクラス。
    ///     <para>
    ///         登録窓口を受け取る順番と音源が有効になる順番のどちらが先でも、有効な間だけ1回登録する。
    ///     </para>
    /// </summary>
    public sealed class AudioVolumeRegistration
    {
        /// <summary>
        ///     登録と解除の処理を指定して初期化する。
        /// </summary>
        /// <param name="register"> 登録窓口へ音源を登録する処理です。 </param>
        /// <param name="unregister"> 登録窓口から音源の登録を解除する処理です。 </param>
        public AudioVolumeRegistration(
            Action<IAudioVolumeRegistrar> register,
            Action<IAudioVolumeRegistrar> unregister)
        {
            _register = register ?? throw new ArgumentNullException(nameof(register));
            _unregister = unregister ?? throw new ArgumentNullException(nameof(unregister));
        }

        /// <summary> 受け取った登録窓口。受け取る前はnull。 </summary>
        public IAudioVolumeRegistrar Registrar => _registrar;

        /// <summary>
        ///     登録窓口を受け取る。別の窓口へ登録済みの場合は、解除してから登録し直す。
        /// </summary>
        /// <param name="registrar"> 登録窓口です。 </param>
        public void Bind(IAudioVolumeRegistrar registrar)
        {
            if (ReferenceEquals(_registrar, registrar))
            {
                return;
            }

            if (_isActive && _registrar != null)
            {
                _unregister(_registrar);
            }

            _registrar = registrar;
            if (_isActive && _registrar != null)
            {
                _register(_registrar);
            }
        }

        /// <summary>
        ///     音源が有効になったことを受け取り、登録窓口があれば登録する。
        /// </summary>
        public void Activate()
        {
            if (_isActive)
            {
                return;
            }

            _isActive = true;
            if (_registrar != null)
            {
                _register(_registrar);
            }
        }

        /// <summary>
        ///     音源が無効になったことを受け取り、登録を解除する。
        /// </summary>
        public void Deactivate()
        {
            if (!_isActive)
            {
                return;
            }

            _isActive = false;
            if (_registrar != null)
            {
                _unregister(_registrar);
            }
        }

        private readonly Action<IAudioVolumeRegistrar> _register;
        private readonly Action<IAudioVolumeRegistrar> _unregister;
        private IAudioVolumeRegistrar _registrar;
        private bool _isActive;
    }
}
