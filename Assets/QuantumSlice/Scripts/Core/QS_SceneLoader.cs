using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumSlice.Core
{
    /// <summary>
    /// Centralized wrapper over SceneManager to control scene loading access.
    /// </summary>
    public static class QS_SceneLoader
    {
        public static void LoadScene(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
        {
            SceneManager.LoadScene(sceneName, mode);
        }

        public static void LoadScene(int buildIndex, LoadSceneMode mode = LoadSceneMode.Single)
        {
            SceneManager.LoadScene(buildIndex, mode);
        }

        public static AsyncOperation LoadSceneAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
        {
            return SceneManager.LoadSceneAsync(sceneName, mode);
        }

        public static AsyncOperation LoadSceneAsync(int buildIndex, LoadSceneMode mode = LoadSceneMode.Single)
        {
            return SceneManager.LoadSceneAsync(buildIndex, mode);
        }
    }
}
