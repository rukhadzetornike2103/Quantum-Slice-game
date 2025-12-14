using UnityEngine;
using QuantumSlice.Gameplay;
using QuantumSlice.Gameplay.Difficulty;
using QuantumSlice.Gameplay.Scoring;

namespace QuantumSlice.Core
{
    public sealed class QS_MainSceneBinder : MonoBehaviour
    {
        [Header("Gameplay behaviours toggled by Game State")]
        [SerializeField] private Behaviour[] _enableDuringRun;
        [Header("Difficulty Wiring")]
        [SerializeField] private Gameplay.Difficulty.QS_DifficultyDirector _difficultyDirector;
        [SerializeField] private Gameplay.Scoring.QS_ScoreSystem _scoreSystem;
        [SerializeField] private Gameplay.QS_StabilitySystem _stabilitySystem;
        [SerializeField] private Gameplay.QS_ShapeSpawner _shapeSpawner;
        [SerializeField] private Gameplay.Difficulty.QS_DifficultyConfig _difficultyConfig;
        [SerializeField] private QS_GameManager _gameManager;

        private void OnEnable()
        {
            if (QS_GameManager.Instance != null)
            {
                QS_GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
        }

        private void OnDisable()
        {
            if (QS_GameManager.Instance != null)
            {
                QS_GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void Start()
        {
            WireDifficultyDirector();

            if (QS_GameManager.Instance != null)
            {
                ApplyState(QS_GameManager.Instance.CurrentState);
            }
        }

        private void HandleGameStateChanged(QS_GameState previous, QS_GameState next)
        {
            ApplyState(next);
        }

        private void ApplyState(QS_GameState state)
        {
            // Disable gameplay only in Boot and GameOver; allow Menu/Countdown/Playing so QS_Main direct runs keep working.
            bool enable = state != QS_GameState.Boot && state != QS_GameState.GameOver;

            if (_enableDuringRun == null)
            {
                return;
            }

            for (int i = 0; i < _enableDuringRun.Length; i++)
            {
                var beh = _enableDuringRun[i];
                if (beh != null)
                {
                    beh.enabled = enable;
                }
            }
        }

        private void WireDifficultyDirector()
        {
            var gm = _gameManager != null ? _gameManager : QS_GameManager.Instance;
            if (_difficultyDirector == null)
            {
                _difficultyDirector = FindFirstObjectByType<Gameplay.Difficulty.QS_DifficultyDirector>();
            }

            if (_difficultyDirector != null)
            {
                if (gm != null)
                {
                    _difficultyDirector.SetGameManager(gm);
                }

                if (_scoreSystem != null)
                {
                    _difficultyDirector.SetScoreSystem(_scoreSystem);
                }

                if (_stabilitySystem != null)
                {
                    _difficultyDirector.SetStabilitySystem(_stabilitySystem);
                }

                if (_shapeSpawner != null)
                {
                    _difficultyDirector.SetShapeSpawner(_shapeSpawner);
                    _shapeSpawner.SetDifficultyDirector(_difficultyDirector);
                    _shapeSpawner.SetGameManager(gm);
                }

                if (_difficultyConfig != null)
                {
                    _difficultyDirector.SetDifficultyConfig(_difficultyConfig);
                }
            }

            if (_stabilitySystem != null)
            {
                _stabilitySystem.SetDifficultyDirector(_difficultyDirector);
            }
        }
    }
}
