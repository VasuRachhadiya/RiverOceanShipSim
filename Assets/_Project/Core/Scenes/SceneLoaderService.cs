using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShipSim.Core
{
    /// <summary>
    /// Asynchronous scene transition service enforcing minimum smooth load timing
    /// and clean state machine synchronization.
    /// </summary>
    public sealed class SceneLoaderService : MonoBehaviour
    {
        [SerializeField] private float minimumTransitionSeconds = 0.25f;

        public bool IsLoading { get; private set; }
        public float LastProgress { get; private set; }

        public event Action<string, float> OnLoadProgress;
        public event Action<string> OnSceneLoaded;

        public void LoadSceneAsync(string sceneName, GameState targetStateAfterLoad, GameStateMachine stateMachine = null)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"[SceneLoaderService] Ignored duplicate load request for '{sceneName}'.");
                return;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[SceneLoaderService] Scene name is empty.");
                return;
            }

            StartCoroutine(LoadRoutine(sceneName, targetStateAfterLoad, stateMachine));
        }

        private IEnumerator LoadRoutine(string sceneName, GameState targetStateAfterLoad, GameStateMachine stateMachine)
        {
            IsLoading = true;
            LastProgress = 0f;
            stateMachine?.TryTransitionTo(GameState.Loading);

            float startTime = Time.unscaledTime;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                Debug.LogError($"[SceneLoaderService] Failed to start loading scene '{sceneName}'. Verify Build Settings.");
                IsLoading = false;
                yield break;
            }

            operation.allowSceneActivation = false;

            while (operation.progress < 0.9f)
            {
                LastProgress = Mathf.Clamp01(operation.progress / 0.9f);
                OnLoadProgress?.Invoke(sceneName, LastProgress);
                yield return null;
            }

            // Respect minimum transition time to avoid single-frame UI flashes.
            while (Time.unscaledTime - startTime < minimumTransitionSeconds)
            {
                LastProgress = 0.95f;
                OnLoadProgress?.Invoke(sceneName, LastProgress);
                yield return null;
            }

            LastProgress = 1f;
            OnLoadProgress?.Invoke(sceneName, LastProgress);
            operation.allowSceneActivation = true;

            while (!operation.isDone)
            {
                yield return null;
            }

            IsLoading = false;
            stateMachine?.ForceState(targetStateAfterLoad);
            OnSceneLoaded?.Invoke(sceneName);
        }
    }
}
