using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumSlice.UI
{
    /// <summary>
    /// Central scene entry helper. Lives in QS_Bootstrap and exposes static helpers to load menu and main scenes.
    /// </summary>
    public class QS_SceneEntry : MonoBehaviour
    {
        [SerializeField] private string menuSceneName = "QS_Menu";
        [SerializeField] private string mainSceneName = "QS_Main";

        public static QS_SceneEntry Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            // Bootstraps always route to menu first for now.
            LoadMenu();
        }

        /// <summary>
        /// Load the menu scene (QS_Menu by default).
        /// </summary>
        public static void LoadMenu()
        {
            if (Instance == null)
            {
                Debug.LogWarning("[QS_SceneEntry] No instance available to load menu.");
                return;
            }

            Instance.LoadMenuInternal();
        }

        /// <summary>
        /// Load the main gameplay scene (QS_Main by default).
        /// </summary>
        public static void LoadMainGame()
        {
            if (Instance == null)
            {
                Debug.LogWarning("[QS_SceneEntry] No instance available to load main game.");
                return;
            }

            Instance.LoadMainInternal();
        }

        private void LoadMenuInternal()
        {
            if (!string.IsNullOrEmpty(menuSceneName))
            {
                SceneManager.LoadSceneAsync(menuSceneName);
            }
            else
            {
                Debug.LogWarning("[QS_SceneEntry] menuSceneName is empty; cannot load menu.");
            }
        }

        private void LoadMainInternal()
        {
            if (!string.IsNullOrEmpty(mainSceneName))
            {
                SceneManager.LoadSceneAsync(mainSceneName);
            }
            else
            {
                Debug.LogWarning("[QS_SceneEntry] mainSceneName is empty; cannot load main game.");
            }
        }
    }
}
