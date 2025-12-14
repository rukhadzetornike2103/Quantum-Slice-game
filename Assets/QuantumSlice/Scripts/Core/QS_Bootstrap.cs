using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumSlice.Core
{
    public sealed class QS_Bootstrap : MonoBehaviour
    {
        [SerializeField]
        private string menuSceneName = "QS_Menu";

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            LoadNextSceneIfNeeded();
        }

        private void LoadNextSceneIfNeeded()
        {
            if (string.IsNullOrEmpty(menuSceneName))
            {
                Debug.LogError("[QS_Bootstrap] Menu scene name is not set.");
                return;
            }

            var current = SceneManager.GetActiveScene().name;
            if (current == menuSceneName)
            {
                return;
            }

            SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
        }
    }
}
