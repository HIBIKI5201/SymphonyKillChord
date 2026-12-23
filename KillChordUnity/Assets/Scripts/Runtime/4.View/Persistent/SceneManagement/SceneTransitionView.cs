using KillChord.Runtime.Adaptor.Persistent.SceneManagement;
using KillChord.Runtime.Utility.Diagnostics;
using SymphonyFramework.Attribute;
using System;
using UnityEngine;

namespace KillChord.Runtime.View.Persistent.SceneManagement
{
    /// <summary>
    ///     デバッグ用のボタンなどにつけるシーン遷移のView。
    /// </summary>
    [AddComponentMenu("KillChord/View/SceneManagement/SceneTransitionView")]
    public class SceneTransitionView : MonoBehaviour
    {
        /// <summary>
        ///     シーン遷移Controllerを初期化する。
        /// </summary>
        /// <param name="controller"> シーン遷移Controller。 </param>
        public void Initialize(SceneTransitionController controller)
        {
            _controller = controller;
        }

        /// <summary>
        ///     シーン遷移を実行する。
        /// </summary>
        public async void ChangeScene()
        {
            try
            {
                bool success = await _controller.ChangeSceneAsync(
                    _fromSceneName,
                    _toSceneName,
                    default);

                if (!success)
                {
                    Debug.LogError($"[{nameof(SceneTransitionView)}] シーン遷移失敗: {_fromSceneName} -> {_toSceneName}");
                }
                else
                {
                    DevLog.Log($"シーン遷移成功: {_fromSceneName} -> {_toSceneName}");
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        [SerializeField, Tooltip("遷移元のシーン名。"), SceneNameSelector] private string _fromSceneName;
        [SerializeField, Tooltip("遷移先のシーン名。"), SceneNameSelector] private string _toSceneName;

        private SceneTransitionController _controller;
    }
}
