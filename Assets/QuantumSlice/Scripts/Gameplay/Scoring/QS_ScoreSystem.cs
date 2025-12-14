using System;
using System.Collections.Generic;
using UnityEngine;
using QuantumSlice.Core;
using QuantumSlice.Gameplay;

namespace QuantumSlice.Gameplay.Scoring
{
    public enum ComboChangeReason
    {
        Increased,
        Decreased,
        Reset
    }

    public struct HitContext
    {
        public int sliceHits;
        public float sliceLength;
        public float sliceDuration;
    }

    public struct LeakContext
    {
        public int leakedCount;
    }

    public class QS_ScoreSystem : MonoBehaviour
    {
        [SerializeField] private QS_ScoreConfig _config;
        [SerializeField, Range(0f, 1f)] private float _debugDifficultyForScoring = 0.5f;
        [SerializeField] private bool _debugShowOverlay = false;
        [SerializeField] private bool _testMode = false;
        [SerializeField] private QS_GameManager _gameManager;

        public static QS_ScoreSystem Instance { get; private set; }

        private long _totalScore;
        private long _bestScore;
        private float _comboMultiplier = 1f;
        private int _comboTier = 0;
        private int _shapesDestroyed;
        private int _shapesLeaked;
        private int _portalTeleports;
        private int _portalChainsResolved;
        private int _bestChainLength;
        private float _runTimeSecondsAtBestCombo;

        private float _comboMomentum;
        private float _timeSinceLastPositiveEvent;
        private bool _runActive;
        private bool _hasWarnedLeakWhileInactive;
        private bool _hasWarnedRunInactiveForScore;

        private float _rollingHitSlices;
        private float _rollingTotalSlices;
        private float _rollingFailEvents;
        private float _rollingChainLengthSum;
        private float _rollingChainSamples;

        private readonly List<string> _recentEvents = new List<string>(8);

        public long TotalScore => _totalScore;
        public long CurrentScore => _totalScore;
        public long BestScore => _bestScore;
        public float ComboMultiplier => _comboMultiplier;
        public float CurrentComboMultiplier => _comboMultiplier;
        public int ComboTier => _comboTier;
        public int CurrentComboTier => _comboTier;
        public int ShapesDestroyed => _shapesDestroyed;
        public int ShapesLeaked => _shapesLeaked;
        public int BestChainLength => _bestChainLength;

        public float HitRate => _rollingTotalSlices > 0f ? _rollingHitSlices / _rollingTotalSlices : 0f;
        public float FailRate => _rollingTotalSlices > 0f ? _rollingFailEvents / _rollingTotalSlices : 0f;
        public float AverageChainLength => _rollingChainSamples > 0f ? _rollingChainLengthSum / _rollingChainSamples : 0f;

        public event Action<long, long> OnScoreChanged; // current, best
        public event Action<float, int> OnComboChanged; // multiplier, tier
        public event Action OnRunReset;
        public event Action<HitContext> OnHitRegistered;
        public event Action<QS_Shape> OnShapeLeaked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("[QS_ScoreSystem] Multiple instances detected; using existing Instance.");
            }
            else
            {
                Instance = this;
            }

            // Ensure stability system can listen for leak events even if it was created earlier.
            var stability = FindFirstObjectByType<QS_StabilitySystem>();
            if (stability != null)
            {
                stability.SetScoreSystem(this);
            }

            if (_config == null)
            {
                Debug.LogWarning("[QS_ScoreSystem] ScoreConfig is missing; using defaults.");
                _config = ScriptableObject.CreateInstance<QS_ScoreConfig>();
            }

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<QS_GameManager>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnEnable()
        {
            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<QS_GameManager>();
            }

            if (_gameManager != null)
            {
                _gameManager.OnRunStarted += HandleRunStartedInternal;
                _gameManager.OnRunEnded += HandleRunEndedInternal;

                if (_gameManager.CurrentState == QS_GameState.Playing && !_runActive)
                {
                    Debug.Log("[QS_ScoreSystem] Auto-starting run because GameManager is already in Playing.");
                    HandleRunStarted(0f);
                }
            }
            else
            {
                // Fallback for direct scene play without GameManager
                if (!_runActive)
                {
                    Debug.Log("[QS_ScoreSystem] No GameManager found; starting run for direct scene play.");
                    HandleRunStarted(0f);
                }
            }
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted -= HandleRunStartedInternal;
                _gameManager.OnRunEnded -= HandleRunEndedInternal;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_runActive)
            {
                _timeSinceLastPositiveEvent += dt;

                if (_config != null)
                {
                    _comboMomentum = Mathf.Max(0f, _comboMomentum - _config.momentumLossPerIdleSecond * dt);
                }

                UpdateComboFromMomentum();
                UpdateRollingStatsDecay(dt);
            }

#if UNITY_EDITOR
            HandleEditorTestInput();
#endif
        }

        public void HandleRunStarted(float runTimeSecondsStart)
        {
            EnsureConfig();

            _runActive = true;
            _totalScore = 0;
            _comboMultiplier = 1f;
            _comboTier = 0;
            _shapesDestroyed = 0;
            _shapesLeaked = 0;
            _portalTeleports = 0;
            _portalChainsResolved = 0;
            _bestChainLength = 0;
            _runTimeSecondsAtBestCombo = 0f;

            _comboMomentum = 0f;
            _timeSinceLastPositiveEvent = 0f;
            _hasWarnedLeakWhileInactive = false;
            _hasWarnedRunInactiveForScore = false;

            _rollingHitSlices = 0f;
            _rollingTotalSlices = 0f;
            _rollingFailEvents = 0f;
            _rollingChainLengthSum = 0f;
            _rollingChainSamples = 0f;

            _recentEvents.Clear();

            OnRunReset?.Invoke();
            OnScoreChanged?.Invoke(_totalScore, _bestScore);
            OnComboChanged?.Invoke(_comboMultiplier, _comboTier);
        }

        private void HandleRunStartedInternal()
        {
            if (_runActive)
            {
                return;
            }

            HandleRunStarted(0f);
        }

        public QS_RunStats HandleRunEnded(float runTimeSeconds)
        {
            _runActive = false;

            return new QS_RunStats
            {
                totalScore = _totalScore,
                comboMultiplier = _comboMultiplier,
                comboTier = _comboTier,
                shapesDestroyed = _shapesDestroyed,
                shapesLeaked = _shapesLeaked,
                portalTeleports = _portalTeleports,
                portalChainsResolved = _portalChainsResolved,
                bestChainLength = _bestChainLength,
                runTimeSecondsAtBestCombo = _runTimeSecondsAtBestCombo,
                hitRate = HitRate,
                failRate = FailRate,
                avgChainLength = AverageChainLength
            };
        }

        private void HandleRunEndedInternal()
        {
            HandleRunEnded(Time.time);
        }

        public void RegisterSliceResult(int sliceHitsCount, float sliceLength, float sliceDuration)
        {
            _rollingTotalSlices += 1f;

            var ctx = new HitContext
            {
                sliceHits = sliceHitsCount,
                sliceLength = sliceLength,
                sliceDuration = sliceDuration
            };

            if (sliceHitsCount > 0)
            {
                _rollingHitSlices += 1f;
                _timeSinceLastPositiveEvent = 0f;
            }
            else
            {
                _rollingFailEvents += 1f;
                if (_config != null)
                {
                    _comboMomentum = Mathf.Max(0f, _comboMomentum - _config.momentumLossPerWhiff);
                }
                AddDebugEvent("Whiff slice");
            }

            OnHitRegistered?.Invoke(ctx);
        }

        public void RegisterShapeDestroyed(bool viaChain, int chainLength, float chainScoreMultiplier)
        {
            if (!EnsureRunIsActiveForScoring())
            {
                return;
            }

            QS_ScoreConfig cfg = EnsureConfig();

            float t = Mathf.Clamp01(_debugDifficultyForScoring);
            float baseScore = Mathf.Lerp(cfg.shapeScoreMin, cfg.shapeScoreMax, t);

            if (viaChain)
            {
                baseScore *= Mathf.Max(1f, chainScoreMultiplier);
            }

            float finalScore = baseScore * _comboMultiplier;
            long delta = (long)Mathf.Round(finalScore);
            _totalScore += delta;
            _shapesDestroyed++;

            if (chainLength > 0)
            {
                _portalChainsResolved++;
                _rollingChainLengthSum += chainLength;
                _rollingChainSamples += 1f;
                if (chainLength > _bestChainLength)
                {
                    _bestChainLength = chainLength;
                }
            }

            _comboMomentum += cfg.momentumGainPerKill;
            if (viaChain && chainLength >= 2)
            {
                _comboMomentum += cfg.momentumBonusPerChain;
            }
            _timeSinceLastPositiveEvent = 0f;

            if (_totalScore > _bestScore)
            {
                _bestScore = _totalScore;
            }

            UpdateComboFromMomentum(cfg);
            OnScoreChanged?.Invoke(_totalScore, _bestScore);
            AddDebugEvent($"Kill +{delta} (combo x{_comboMultiplier:0.00})");
        }

        public void RegisterShapeLeak(QS_Shape shape)
        {
            bool allowTestBypass = _testMode;

            QS_GameState gmState = _gameManager != null ? _gameManager.CurrentState : QS_GameState.Playing;
            bool isPlaying = gmState == QS_GameState.Playing;
            bool isGameOver = gmState == QS_GameState.GameOver;

            if (isGameOver)
            {
                if (!_hasWarnedLeakWhileInactive)
                {
                    Debug.LogWarning("[QS_ScoreSystem] Ignoring leak because GameManager is already in GameOver.");
                    _hasWarnedLeakWhileInactive = true;
                }
                return;
            }

            if (allowTestBypass && !isPlaying && _gameManager != null)
            {
                Debug.Log("[QS_ScoreSystem] Test mode: starting a run to process leaks.");
                _gameManager.StartPlaying();
                isPlaying = true;
            }

            if (!allowTestBypass && !isPlaying)
            {
                if (!_hasWarnedLeakWhileInactive)
                {
                    Debug.LogWarning($"[QS_ScoreSystem] Ignoring leak because GameManager is {_gameManager.CurrentState}.");
                    _hasWarnedLeakWhileInactive = true;
                }
                return;
            }

            if (!_runActive)
            {
                if (isPlaying)
                {
                    Debug.LogWarning("[QS_ScoreSystem] Run was inactive while GameManager is Playing. Auto-starting run for leak processing.");
                    HandleRunStarted(0f);
                }
                else if (allowTestBypass)
                {
                    Debug.Log("[QS_ScoreSystem] Test mode ensuring run is active for leak processing.");
                    HandleRunStarted(0f);
                }

                if (!_runActive)
                {
                    if (!_hasWarnedLeakWhileInactive)
                    {
                        Debug.LogWarning("[QS_ScoreSystem] Ignoring leak because run is not active.");
                        _hasWarnedLeakWhileInactive = true;
                    }
                    return;
                }
            }

            if (allowTestBypass && _gameManager != null && _gameManager.CurrentState != QS_GameState.Playing && !_hasWarnedLeakWhileInactive)
            {
                Debug.LogWarning($"[QS_ScoreSystem] Test mode processing leak while GameManager is {_gameManager.CurrentState}.");
                _hasWarnedLeakWhileInactive = true;
            }

            _shapesLeaked++;
            _rollingFailEvents += 1f;
            _rollingTotalSlices += 1f;

            if (_config != null)
            {
                _comboMomentum = Mathf.Max(0f, _comboMomentum - _config.momentumLossPerLeak);
            }

            Debug.Log($"[PIPE][ScoreSystem] Leak registered. totalLeaks={_shapesLeaked}");
            if (OnShapeLeaked != null)
            {
                OnShapeLeaked.Invoke(shape);
            }
            else
            {
                // Safety net for cases where stability hasn't subscribed yet (e.g., edit mode tests).
                var stability = FindFirstObjectByType<QS_StabilitySystem>();
                stability?.RegisterHardLeak();
            }
            AddDebugEvent("Leak!");
        }

        /// <summary>
        /// Alias for external leak notifications (e.g., danger line crosses).
        /// </summary>
        public void RegisterShapeLeaked(QS_Shape shape)
        {
            RegisterShapeLeak(shape);
        }

        /// <summary>
        /// Allows tests or bootstrap code to inject a config at runtime.
        /// </summary>
        public void SetConfig(QS_ScoreConfig config)
        {
            _config = config;
        }

        public void RegisterChainResolved(int chainLength, float chainScoreMultiplier)
        {
            if (!_runActive)
            {
                return;
            }

            _portalChainsResolved++;
            _rollingChainLengthSum += chainLength;
            _rollingChainSamples += 1f;

            if (chainLength > _bestChainLength)
            {
                _bestChainLength = chainLength;
            }
        }

        private QS_ScoreConfig EnsureConfig()
        {
            if (_config == null)
            {
                Debug.LogWarning("[QS_ScoreSystem] ScoreConfig is missing; creating a temporary default.");
                _config = ScriptableObject.CreateInstance<QS_ScoreConfig>();
            }

            return _config;
        }

        private bool EnsureRunIsActiveForScoring()
        {
            if (_runActive)
            {
                return true;
            }

            QS_GameState gmState = _gameManager != null ? _gameManager.CurrentState : QS_GameState.Playing;
            bool canAutoStart = gmState == QS_GameState.Playing || _testMode || _gameManager == null;
            if (canAutoStart)
            {
                Debug.Log("[QS_ScoreSystem] Run was inactive while processing score events. Auto-starting run.");
                HandleRunStarted(0f);
            }

            if (!_runActive)
            {
                if (!_hasWarnedRunInactiveForScore)
                {
                    Debug.LogWarning($"[QS_ScoreSystem] Ignoring score event because run is not active (state {gmState}).");
                    _hasWarnedRunInactiveForScore = true;
                }

                return false;
            }

            return true;
        }

        private void UpdateComboFromMomentum(QS_ScoreConfig cfg = null)
        {
            cfg ??= EnsureConfig();
            int previousTier = _comboTier;
            float previousCombo = _comboMultiplier;

            float threshold = cfg.comboHitThreshold > 0 ? cfg.comboHitThreshold : 1f;
            float step = Mathf.Max(0.0001f, cfg.comboStep);
            float maxCombo = Mathf.Max(1f, cfg.maxComboMultiplier);

            float tierFloat = _comboMomentum / threshold;
            int newTier = Mathf.Max(0, Mathf.FloorToInt(tierFloat));
            float newCombo = 1f + newTier * step;
            newCombo = Mathf.Clamp(newCombo, 1f, maxCombo);

            _comboTier = newTier;
            _comboMultiplier = newCombo;

            if (!Mathf.Approximately(_comboMultiplier, previousCombo) || _comboTier != previousTier)
            {
                OnComboChanged?.Invoke(_comboMultiplier, _comboTier);
                AddDebugEvent($"Combo {_comboMultiplier:0.00} (tier {_comboTier})");
                if (_comboMultiplier > previousCombo)
                {
                    _runTimeSecondsAtBestCombo = Time.time;
                }
            }
        }

        private void UpdateRollingStatsDecay(float deltaTime)
        {
            float window = Mathf.Max(0.001f, _config != null ? _config.rollingWindowSeconds : 25f);
            float decay = Mathf.Exp(-deltaTime / window);

            _rollingHitSlices *= decay;
            _rollingTotalSlices *= decay;
            _rollingFailEvents *= decay;
            _rollingChainLengthSum *= decay;
            _rollingChainSamples *= decay;
        }

        private void AddDebugEvent(string msg)
        {
            if (string.IsNullOrEmpty(msg))
            {
                return;
            }

            _recentEvents.Add(msg);
            const int max = 5;
            if (_recentEvents.Count > max)
            {
                _recentEvents.RemoveRange(0, _recentEvents.Count - max);
            }
        }

        private void OnGUI()
        {
            if (!_debugShowOverlay)
            {
                return;
            }

            const float width = 260f;
            const float height = 200f;
            GUILayout.BeginArea(new Rect(10f, 10f, width, height), GUI.skin.box);

            GUILayout.Label($"Score: {_totalScore}");
            GUILayout.Label($"Combo: x{_comboMultiplier:F2} (Tier {_comboTier})");
            GUILayout.Label($"Destroyed: {_shapesDestroyed}  Leaked: {_shapesLeaked}");
            GUILayout.Label($"HitRate: {HitRate:P1}  FailRate: {FailRate:P1}");
            GUILayout.Label($"AvgChain: {AverageChainLength:F2}");

            GUILayout.Label("Recent:");
            for (int i = 0; i < _recentEvents.Count; i++)
            {
                GUILayout.Label(_recentEvents[i]);
            }

            GUILayout.EndArea();
        }

#if UNITY_EDITOR
        private void HandleEditorTestInput()
        {
            if (!_testMode)
                return;

            // Ensure a run is "active" for editor testing so score/combo logic runs
            if (!_runActive)
            {
                HandleRunStarted(0f);
            }

            // Use UnityEngine.Input - not QuantumSlice.Input
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1))
            {
                // basic kill, no chain
                RegisterShapeDestroyed(false, 0, 1f);
                AddDebugEvent("Test: basic kill (1)");
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2))
            {
                // chain kill, length 3, 2x multiplier
                RegisterShapeDestroyed(true, 3, 2f);
                AddDebugEvent("Test: chain kill (2)");
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3))
            {
                // leak
                RegisterShapeLeak(null);
                AddDebugEvent("Test: leak (3)");
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha4))
            {
                // whiff slice
                RegisterSliceResult(0, 1f, 0.2f);
                AddDebugEvent("Test: whiff slice (4)");
            }
        }
#endif
    }
}
