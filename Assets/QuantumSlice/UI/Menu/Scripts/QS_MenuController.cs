using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuantumSlice.UI
{
    /// <summary>
    /// Handles main menu button wiring and simple stub panels.
    /// </summary>
    public partial class QS_MenuController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button hubButton;

        [Header("Panels (optional)")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject hubPanel;

        [Header("Scene Settings")]
        [SerializeField] private string mainSceneName = "QS_Main";

        private void OnEnable()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (hubButton != null) hubButton.onClick.AddListener(OnHubClicked);
        }

        private void OnDisable()
        {
            if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OnSettingsClicked);
            if (hubButton != null) hubButton.onClick.RemoveListener(OnHubClicked);
        }

        /// <summary>
        /// Main menu -> gameplay entry point.
        /// </summary>
        public void OnPlayClicked()
        {
            // Primary path: use scene entry if available.
            QS_SceneEntry.LoadMainGame();

            // Fallback: direct load using serialized scene name if entry is unavailable.
            if (QS_SceneEntry.Instance == null && !string.IsNullOrEmpty(mainSceneName))
            {
                SceneManager.LoadScene(mainSceneName);
            }
        }

        /// <summary>
        /// Toggle settings stub panel.
        /// </summary>
        public void OnSettingsClicked()
        {
            if (settingsPanel == null) return;

            bool next = !settingsPanel.activeSelf;
            settingsPanel.SetActive(next);

            if (next && hubPanel != null)
            {
                hubPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Toggle neon hub stub panel.
        /// </summary>
        public void OnHubClicked()
        {
            if (hubPanel == null) return;

            bool next = !hubPanel.activeSelf;
            hubPanel.SetActive(next);

            if (next && settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }
    }
}
