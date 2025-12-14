using System;
using UnityEngine;
using QuantumSlice.Core;
using QuantumSlice.Gameplay.Scoring;

namespace QuantumSlice.Gameplay.Difficulty
{
    /// <summary>
    /// Branch 19: Central difficulty controller. Computes difficulty scalar from run time,
    /// selects a cycle from QS_DifficultyConfig, and exposes live gameplay parameters
    /// (spawn intervals, speeds, caps, miss tolerance).
    /// </summary>
    public class QS_DifficultyDirector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QS_GameManager _gameManager;
        [SerializeField] private QS_ScoreSystem _scoreSystem;
        [SerializeField] private QS_StabilitySystem _stabilitySystem;
        [SerializeField] private QS_ShapeSpawner _shapeSpawner;
        [SerializeField] private QS_DifficultyConfig _difficultyConfig;

        [Header("Toggles")]
        [SerializeField] private bool _enableDda = false;
        [SerializeField] private bool _debugLogs = false;

        public float CurrentDifficultyScalar { get; private set; }
        public int CurrentCycleIndex { get; private set; } = -1;
        public QS_DifficultyConfig.CycleConfig CurrentCycle { get; private set; }

        public float CurrentSpawnIntervalMin => CurrentCycle != null ? CurrentCycle.spawnIntervalMin : 0f;
        public float CurrentSpawnIntervalMax => CurrentCycle != null ? CurrentCycle.spawnIntervalMax : 0f;
        public float CurrentFallSpeedMin => CurrentCycle != null ? CurrentCycle.fallSpeedMin : 0f;
        public float CurrentFallSpeedMax => CurrentCycle != null ? CurrentCycle.fallSpeedMax : 0f;
        public int CurrentMaxActiveShapes => CurrentCycle != null ? CurrentCycle.maxActiveShapes : 0;
        public int CurrentPortalLimit => CurrentCycle != null ? CurrentCycle.portalLimit : 0;
        public int CurrentMissTolerance => CurrentCycle != null ? CurrentCycle.missTolerance : 0;

        public event Action<int> OnCycleChanged;

        private void Awake()
        {
            BindReferencesIfMissing();
        }

        private void OnEnable()
        {
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted += HandleRunStarted;
                _gameManager.OnRunEnded += HandleRunEnded;
            }
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted -= HandleRunStarted;
                _gameManager.OnRunEnded -= HandleRunEnded;
            }
        }

        private void Update()
        {
            if (_gameManager != null && _gameManager.CurrentState != QS_GameState.Playing)
            {
                return;
            }

            float runTime = _gameManager != null ? _gameManager.RunTimeSeconds : Time.time;
            UpdateDifficulty(runTime);
        }

        private void HandleRunStarted()
        {
            CurrentCycleIndex = -1;
            CurrentCycle = null;
            CurrentDifficultyScalar = 0f;
            UpdateDifficulty(0f);
        }

        private void HandleRunEnded()
        {
            // No-op; state will be recomputed on next run start.
        }

        private void UpdateDifficulty(float runTimeSeconds)
        {
            float baseD = QS_DifficultyModel.BaseDifficulty(runTimeSeconds);
            float effectiveD = baseD;

            if (_enableDda && _scoreSystem != null)
            {
                float perf = Mathf.Clamp((_scoreSystem.HitRate - _scoreSystem.FailRate), -1f, 1f);
                effectiveD = QS_DifficultyModel.EffectiveDifficulty(runTimeSeconds, perf);
            }

            CurrentDifficultyScalar = Mathf.Clamp01(effectiveD);
            QS_DifficultyConfig.CycleConfig cycle = ResolveCycle(runTimeSeconds, CurrentDifficultyScalar);

            if (cycle != CurrentCycle)
            {
                if (_debugLogs)
                {
                    Debug.Log($"[PIPE][Difficulty] Cycle change: {(CurrentCycle != null ? CurrentCycle.id : "null")} -> {(cycle != null ? cycle.id : "null")}, D={CurrentDifficultyScalar:0.00}, t={runTimeSeconds:0.0}s");
                }
                CurrentCycle = cycle;
                CurrentCycleIndex = ComputeCycleIndex(cycle);
                OnCycleChanged?.Invoke(CurrentCycleIndex);
            }
            else if (_debugLogs)
            {
                Debug.Log($"[PIPE][Difficulty] D={CurrentDifficultyScalar:0.00} t={runTimeSeconds:0.0}s cycle={(CurrentCycle != null ? CurrentCycle.id : "none")}");
            }
        }

        private QS_DifficultyConfig.CycleConfig ResolveCycle(float runTimeSeconds, float difficultyScalar)
        {
            if (_difficultyConfig == null)
            {
                return null;
            }

            // Prefer difficulty-based lookup; fall back to time if needed.
            QS_DifficultyConfig.CycleConfig byDifficulty = _difficultyConfig.GetCycleForDifficulty(difficultyScalar);
            if (byDifficulty != null)
            {
                return byDifficulty;
            }

            return _difficultyConfig.GetCycleForTime(runTimeSeconds);
        }

        private int ComputeCycleIndex(QS_DifficultyConfig.CycleConfig cycle)
        {
            if (cycle == null || _difficultyConfig == null || _difficultyConfig.Cycles == null)
            {
                return -1;
            }

            var arr = _difficultyConfig.Cycles;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == cycle)
                {
                    return i;
                }
            }

            return -1;
        }

        private void BindReferencesIfMissing()
        {
            if (_gameManager == null)
            {
                _gameManager = QS_GameManager.Instance != null ? QS_GameManager.Instance : FindFirstObjectByType<QS_GameManager>();
            }

            if (_scoreSystem == null)
            {
                _scoreSystem = QS_ScoreSystem.Instance != null ? QS_ScoreSystem.Instance : FindFirstObjectByType<QS_ScoreSystem>();
            }

            if (_stabilitySystem == null)
            {
                _stabilitySystem = FindFirstObjectByType<QS_StabilitySystem>();
            }

            if (_shapeSpawner == null)
            {
                _shapeSpawner = FindFirstObjectByType<QS_ShapeSpawner>();
            }
        }

        #region Public bind helpers for scene wiring

        public void SetGameManager(QS_GameManager gm) => _gameManager = gm;
        public void SetScoreSystem(QS_ScoreSystem score) => _scoreSystem = score;
        public void SetStabilitySystem(QS_StabilitySystem stability) => _stabilitySystem = stability;
        public void SetShapeSpawner(QS_ShapeSpawner spawner) => _shapeSpawner = spawner;
        public void SetDifficultyConfig(QS_DifficultyConfig config) => _difficultyConfig = config;

        #endregion
    }
}
