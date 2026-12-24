using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KillChord.Runtime.Composition.Bootstrap
{
    /// <summary>
    ///     初期化モジュールの終了処理を、登録の逆順でまとめて行う。
    /// </summary>
    public static class InitializationModuleShutdown
    {
        /// <summary>
        ///     モジュールを登録の逆順で終了する。1つが例外を出しても、残りの終了処理を続ける。
        /// </summary>
        /// <typeparam name="TModule"> 終了するモジュールの型。 </typeparam>
        /// <param name="modules"> 登録順に並んだモジュール一覧。 </param>
        /// <param name="ownerName"> ログに出す呼び出し元の名前。 </param>
        /// <param name="context"> ログに添えるオブジェクト。 </param>
        public static void ShutdownAll<TModule>(IReadOnlyList<TModule> modules, string ownerName, Object context)
            where TModule : IInitializationModule
        {
            if (modules == null)
            {
                return;
            }

            for (int i = modules.Count - 1; i >= 0; i--)
            {
                TModule module = modules[i];
                if (module == null)
                {
                    continue;
                }

                try
                {
                    module.Shutdown();
                }
                catch (Exception exception)
                {
                    // 初期化途中のモジュールが失敗しても、残りの登録解除を続ける。
                    Debug.LogError($"[{nameof(InitializationModuleShutdown)}] [{ownerName}] {module.ModuleName} の終了処理に失敗しました。", context);
                    Debug.LogException(exception, context);
                }
            }
        }
    }
}
