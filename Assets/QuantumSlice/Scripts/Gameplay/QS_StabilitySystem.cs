using System;
using UnityEngine;
using QuantumSlice.Core;
using QuantumSlice.Gameplay;
using QuantumSlice.Gameplay.Scoring;

namespace QuantumSlice.Gameplay
{
    public enum FailReason
    {
        StabilityDepleted
    }

    /// <summary>
    /// Tracks run stability (leak tolerance) and triggers GameOver when depleted.
    /// Pure logic: no UI/VFX. Subscribes to leak events and run start.
    /// </summary>
    public class QS_StabilitySystem : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private QS_GameManager _gameManager;
        [SerializeField] private QS_ScoreSystem _scoreSystem;
        [SerializeField] private QuantumSlice.Gameplay.Difficulty.QS_DifficultyDirector _difficultyDirector;

        [Header("Stability Caps")]
        [SerializeField] private int _baseMaxStabilityPoints = 5;
        [SerializeField] private int _minStabilityPoints = 1;
        [SerializeField] private int _maxStabilityPointsCap = 9;
        [SerializeField] private bool _useDifficultyScaling = true;

        [Header("Soft Strain")]
        [SerializeField] private bool _enableSoftStrain = false;
        [SerializeField] private float _softStrainDecayPerSecond = 0.5f;
        [SerializeField] private bool _debugLogs = false;

        private int _maxStabilityPoints;
        private int _currentStabilityPoints;
        private int _leaksUsed;
        private float _softStrain;
        private bool _hasTriggeredFail;

        public int MaxStabilityPoints => _maxStabilityPoints;
        public int CurrentStabilityPoints => _currentStabilityPoints;
        public int LeaksUsed => _leaksUsed;
        public float SoftStrain => _softStrain;
        public float NormalizedStability { get; private set; }
        public bool HasTriggeredFail => _hasTriggeredFail;

        public event Action<float> OnStabilityChanged; // normalized 0..1
        public event Action<int> OnLeakConsumed; // leaksUsed
        public event Action<float> OnSoftStrainChanged;
        public event Action OnStabilityDepleted;
        public event Action<FailReason> OnFailTriggered;

        private void Awake()
        {
            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<QS_GameManager>();
            }

            BindScoreSystem();
            BindDifficultyDirector();
        }

        private void OnEnable()
        {
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted += HandleRunStarted;
            }

            BindScoreSystem();

            // Fallback for direct scene play without GameManager: ensure stability is initialized.
            if (_gameManager == null && _maxStabilityPoints <= 0)
            {
                ResetForNewRun(0f);
            }
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted -= HandleRunStarted;
            }

            if (_scoreSystem != null)
            {
                _scoreSystem.OnShapeLeaked -= HandleShapeLeaked;
            }
        }

        private void Update()
        {
            if (!_enableSoftStrain || _softStrain <= 0f)
            {
                return;
            }

            float decay = _softStrainDecayPerSecond * Time.deltaTime;
            if (decay <= 0f)
            {
                return;
            }

            _softStrain = Mathf.Max(0f, _softStrain - decay);
            OnSoftStrainChanged?.Invoke(_softStrain);
        }

        /// <summary>
        /// Reset stability at the start of a run. difficultyScalar in [0,1].
        /// </summary>
        public void ResetForNewRun(float difficultyScalar)
        {
            _hasTriggeredFail = false;
            _leaksUsed = 0;
            _softStrain = 0f;

            int externalTolerance = _difficultyDirector != null ? _difficultyDirector.CurrentMissTolerance : 0;

            if (externalTolerance > 0)
            {
                _maxStabilityPoints = Mathf.Clamp(externalTolerance, _minStabilityPoints, _maxStabilityPointsCap);
            }
            else if (_useDifficultyScaling)
            {
                int target = Mathf.RoundToInt(Mathf.Lerp(_baseMaxStabilityPoints, _minStabilityPoints, Mathf.Clamp01(difficultyScalar)));
                _maxStabilityPoints = Mathf.Clamp(target, _minStabilityPoints, _maxStabilityPointsCap);
            }
            else
            {
                _maxStabilityPoints = Mathf.Clamp(_baseMaxStabilityPoints, _minStabilityPoints, _maxStabilityPointsCap);
            }

            _currentStabilityPoints = _maxStabilityPoints;

            UpdateNormalizedStability();
            OnStabilityChanged?.Invoke(NormalizedStability);
            OnSoftStrainChanged?.Invoke(_softStrain);

            if (_debugLogs)
            {
                Debug.Log($"[PIPE] ResetForNewRun: diff={difficultyScalar} max={_maxStabilityPoints}, current={_currentStabilityPoints}, leaksUsed={_leaksUsed}");
            }
        }

        /// <summary>
        /// Consume one stability point for a hard leak (threat crosses danger/kill line).
        /// Triggers GameOver once when depleted.
        /// </summary>
        public void RegisterHardLeak()
        {
            if (_hasTriggeredFail)
            {
                return;
            }

            _leaksUsed++;
            _currentStabilityPoints = Mathf.Max(0, _currentStabilityPoints - 1);

            OnLeakConsumed?.Invoke(_leaksUsed);
            UpdateNormalizedStability();
            OnStabilityChanged?.Invoke(NormalizedStability);
            Debug.Log($"[PIPE][Stability] Leak #{_leaksUsed}, stability {_currentStabilityPoints}/{_maxStabilityPoints}");

            if (_currentStabilityPoints <= 0 && !_hasTriggeredFail)
            {
                _hasTriggeredFail = true;
                OnStabilityDepleted?.Invoke();
                Debug.Log($"[PIPE][Stability] Run failed: StabilityDepleted after {_leaksUsed} leaks");
                OnFailTriggered?.Invoke(FailReason.StabilityDepleted);
                if (_gameManager != null && _gameManager.CurrentState != QS_GameState.GameOver)
                {
                    _gameManager.TriggerGameOver();
                }
            }
        }

        /// <summary>
        /// Optional soft strain (near-misses/whiffs). Clamped 0-1 and decays over time if enabled.
        /// </summary>
        public void RegisterSoftStrain(float amount)
        {
            if (!_enableSoftStrain)
            {
                return;
            }

            float clamped = Mathf.Clamp01(amount);
            _softStrain = Mathf.Clamp01(_softStrain + clamped);
            OnSoftStrainChanged?.Invoke(_softStrain);
        }

        private void HandleRunStarted()
        {
            // Placeholder difficulty scalar until Branch 19 hooks real D(t)
            ResetForNewRun(0f);
        }

        private void HandleShapeLeaked(QS_Shape shape)
        {
            if (_hasTriggeredFail)
            {
                return;
            }

            if (_debugLogs)
            {
                Debug.Log("[PIPE][Stability] Shape leak received, applying hard leak.");
            }
            RegisterHardLeak();
        }

        private void BindScoreSystem()
        {
            var score = QS_ScoreSystem.Instance != null ? QS_ScoreSystem.Instance : FindFirstObjectByType<QS_ScoreSystem>();
            SetScoreSystem(score);
        }

        private void BindDifficultyDirector()
        {
            if (_difficultyDirector == null)
            {
                _difficultyDirector = FindFirstObjectByType<QuantumSlice.Gameplay.Difficulty.QS_DifficultyDirector>();
            }
        }

        public void SetDifficultyDirector(QuantumSlice.Gameplay.Difficulty.QS_DifficultyDirector director)
        {
            _difficultyDirector = director;
        }

        public void SetScoreSystem(QS_ScoreSystem scoreSystem)
        {
            if (_scoreSystem == scoreSystem)
            {
                return;
            }

            if (_scoreSystem != null)
            {
                _scoreSystem.OnShapeLeaked -= HandleShapeLeaked;
            }

            _scoreSystem = scoreSystem;

            if (isActiveAndEnabled && _scoreSystem != null)
            {
                _scoreSystem.OnShapeLeaked -= HandleShapeLeaked;
                _scoreSystem.OnShapeLeaked += HandleShapeLeaked;
            }
            else if (_debugLogs && _scoreSystem == null)
            {
                Debug.LogWarning("[PIPE] QS_StabilitySystem could not find QS_ScoreSystem to subscribe.");
            }
        }

        private void UpdateNormalizedStability()
        {
            NormalizedStability = _maxStabilityPoints > 0 ? Mathf.Clamp01((float)_currentStabilityPoints / _maxStabilityPoints) : 0f;
        }
    }
}
