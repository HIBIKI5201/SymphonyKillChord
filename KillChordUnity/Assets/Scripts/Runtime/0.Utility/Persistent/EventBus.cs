using System;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace KillChord.Runtime.Utility.Persistent
{
    /// <summary>
    ///     EventBus
    /// </summary>
    /// <typeparam name="T">イベント定義構造体</typeparam>
    [NoAutoStaticsCleanup]
    public static partial class EventBus<T> where T : struct, IEvent
    {
        /// <summary>
        ///     ジェネリック型には[RuntimeInitializeOnLoadMethod]を付けられないため、
        ///     静的コンストラクタでリセット処理をEventBusResetRegistryへ登録する。
        /// </summary>
        static EventBus()
        {
            EventBusResetRegistry.Register(Reset);
        }

        /// <summary>
        ///     サブシステム初期化時に静的リスナーをクリアする。
        /// </summary>
        private static void Reset()
        {
            OnEvent = null;
        }

        /// <summary>
        ///     イベントを登録する。
        /// </summary>
        /// <param name="listener"></param>
        public static void Register(Action<T> listener)
        {
            OnEvent += listener;
        }

        /// <summary>
        ///     イベントの登録を解除する。
        /// </summary>
        /// <param name="listener"></param>
        public static void Unregister(Action<T> listener)
        {
            OnEvent -= listener;
        }

        /// <summary>
        ///     登録済みイベントをすべて解除する。
        /// </summary>
        public static void Clear()
        {
            OnEvent = null;
        }

        /// <summary>
        ///     イベントを発火する。
        /// </summary>
        /// <param name="eventData"></param>
        public static void Raise(T eventData)
        {
            Action<T> handlers = OnEvent;
            if (handlers is null) return;

            foreach (Action<T> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(eventData);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private static event Action<T> OnEvent;
    }
}
