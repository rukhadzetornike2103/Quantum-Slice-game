using System;
using QuantumSlice.Core;
using QuantumSlice.Gameplay;
using QuantumSlice.Gameplay.Difficulty;
using QuantumSlice.Gameplay.Scoring;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace QuantumSlice.UI
{
    /// <summary>
    /// Drives the in-run HUD: score, best, combo, cycle, and stability.
    /// View-only: listens to gameplay systems and mirrors their state into UI.
    /// </summary>
    public class QS_HUDController : MonoBehaviour
    {
        [Header("Top Bar")]
        [FormerlySerializedAs("textScore")]
        [SerializeField] private TMP_Text _textScore;
        [FormerlySerializedAs("textHighScore")]
        [SerializeField] private TMP_Text _textHighScore;

        [Header("Cycle")]
        [FormerlySerializedAs("iconCycle")]
        [SerializeField] private Image _iconCycle;
        [FormerlySerializedAs("textCycle")]
        [SerializeField] private TMP_Text _textCycle;

        [Header("Combo")]
        [FormerlySerializedAs("iconCombo")]
        [SerializeField] private Image _iconCombo;
        [FormerlySerializedAs("textCombo")]
        [SerializeField] private TMP_Text _textCombo;

        [Header("Stability")]
        [FormerlySerializedAs("barStabilityFill")]
        [SerializeField] private Image _barStabilityFill;
        [FormerlySerializedAs("textStability")]
        [SerializeField] private TMP_Text _textStability;

        [Header("Systems")]
        [FormerlySerializedAs("scoreSystem")]
        [SerializeField] private QS_ScoreSystem _scoreSystem;
        [FormerlySerializedAs("stabilitySystem")]
        [SerializeField] private QS_StabilitySystem _stabilitySystem;
        [FormerlySerializedAs("difficultyDirector")]
        [SerializeField] private QS_DifficultyDirector _difficultyDirector;
        [FormerlySerializedAs("gameManager")]
        [SerializeField] private QS_GameManager _gameManager;

        [Header("Behaviour")]
        [FormerlySerializedAs("hudRoot")]
        [SerializeField] private GameObject _hudRoot;
        [FormerlySerializedAs("hideWhenNotPlaying")]
        [SerializeField] private bool _hideWhenNotPlaying = true;
        [SerializeField] private bool _enablePollingFallback = true;
        [SerializeField] private bool _autoRebindSystems = true;
        [SerializeField] private bool _debugLogs = false;

        private long _bestScore;
        private long _lastScore = long.MinValue;
        private float _lastComboMultiplier = -1f;
        private int _lastComboTier = -1;
        private float _lastStabilityNormalized = -1f;
        private int _lastCycleIndex = int.MinValue;
        private float _lastDifficultyScalar = -1f;
        private bool _warnedMissingUi;
        private bool _warnedMissingScore;
        private bool _warnedMissingStability;
        private bool _warnedMissingDifficulty;
        private bool _warnedMissingGameManager;

        private void Awake()
        {
            if (_hudRoot == null)
            {
                _hudRoot = gameObject;
            }

            ValidateUiBindings();
            BindSystemsIfMissing();
        }

        private void OnEnable()
        {
            bool bound = BindSystemsIfMissing();
            Subscribe();
            RefreshAll();
            UpdateHudVisibility(_gameManager != null ? _gameManager.CurrentState : QS_GameState.Playing);

            if (bound && !_enablePollingFallback)
            {
                PollForChanges();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            bool bound = _autoRebindSystems && BindSystemsIfMissing();
            if (bound)
            {
                Subscribe();
                RefreshAll();
            }

            if (!_enablePollingFallback && !bound)
            {
                return;
            }

            PollForChanges();
        }

        private bool BindSystemsIfMissing()
        {
            bool bound = false;

            if (_scoreSystem == null)
            {
                _scoreSystem = QS_ScoreSystem.Instance != null ? QS_ScoreSystem.Instance : FindFirstObjectByType<QS_ScoreSystem>();
                if (_scoreSystem != null)
                {
                    bound = true;
                    _warnedMissingScore = false;
                }
                else if (!_warnedMissingScore)
                {
                    Debug.LogWarning("[QS_HUD] ScoreSystem reference missing; HUD will stay idle until it appears.");
                    _warnedMissingScore = true;
                }
            }

            if (_stabilitySystem == null)
            {
                _stabilitySystem = FindFirstObjectByType<QS_StabilitySystem>();
                if (_stabilitySystem != null)
                {
                    bound = true;
                    _warnedMissingStability = false;
                }
                else if (!_warnedMissingStability)
                {
                    Debug.LogWarning("[QS_HUD] StabilitySystem reference missing; stability UI will not update until it is found.");
                    _warnedMissingStability = true;
                }
            }

            if (_difficultyDirector == null)
            {
                _difficultyDirector = FindFirstObjectByType<QS_DifficultyDirector>();
                if (_difficultyDirector != null)
                {
                    bound = true;
                    _warnedMissingDifficulty = false;
                }
                else if (!_warnedMissingDifficulty)
                {
                    Debug.LogWarning("[QS_HUD] DifficultyDirector reference missing; cycle UI will not update until it is found.");
                    _warnedMissingDifficulty = true;
                }
            }

            if (_gameManager == null)
            {
                _gameManager = QS_GameManager.Instance != null ? QS_GameManager.Instance : FindFirstObjectByType<QS_GameManager>();
                if (_gameManager != null)
                {
                    bound = true;
                    _warnedMissingGameManager = false;
                }
                else if (!_warnedMissingGameManager)
                {
                    Debug.LogWarning("[QS_HUD] GameManager reference missing; HUD visibility may not track game state.");
                    _warnedMissingGameManager = true;
                }
            }

            return bound;
        }

        private void Subscribe()
        {
            BindSystemsIfMissing();

            if (_scoreSystem != null)
            {
                _scoreSystem.OnScoreChanged -= HandleScoreChanged;
                _scoreSystem.OnScoreChanged += HandleScoreChanged;
                _scoreSystem.OnComboChanged -= HandleComboChanged;
                _scoreSystem.OnComboChanged += HandleComboChanged;
                _scoreSystem.OnRunReset -= HandleRunReset;
                _scoreSystem.OnRunReset += HandleRunReset;

                _bestScore = Math.Max(_bestScore, _scoreSystem.BestScore);
            }

            if (_stabilitySystem != null)
            {
                _stabilitySystem.OnStabilityChanged -= HandleStabilityChanged;
                _stabilitySystem.OnStabilityChanged += HandleStabilityChanged;
            }

            if (_difficultyDirector != null)
            {
                _difficultyDirector.OnCycleChanged -= HandleCycleChanged;
                _difficultyDirector.OnCycleChanged += HandleCycleChanged;
            }

            if (_gameManager != null)
            {
                _gameManager.OnGameStateChanged -= HandleGameStateChanged;
                _gameManager.OnGameStateChanged += HandleGameStateChanged;
                _gameManager.OnRunStarted -= HandleRunStarted;
                _gameManager.OnRunStarted += HandleRunStarted;
            }
        }

        private void Unsubscribe()
        {
            if (_scoreSystem != null)
            {
                _scoreSystem.OnScoreChanged -= HandleScoreChanged;
                _scoreSystem.OnComboChanged -= HandleComboChanged;
                _scoreSystem.OnRunReset -= HandleRunReset;
            }

            if (_stabilitySystem != null)
            {
                _stabilitySystem.OnStabilityChanged -= HandleStabilityChanged;
            }

            if (_difficultyDirector != null)
            {
                _difficultyDirector.OnCycleChanged -= HandleCycleChanged;
            }

            if (_gameManager != null)
            {
                _gameManager.OnGameStateChanged -= HandleGameStateChanged;
                _gameManager.OnRunStarted -= HandleRunStarted;
            }
        }

        private void RefreshAll()
        {
            if (_scoreSystem != null)
            {
                _bestScore = Math.Max(_bestScore, _scoreSystem.BestScore);
            }

            long score = _scoreSystem != null ? _scoreSystem.CurrentScore : 0;
            long? bestScore = _scoreSystem != null ? _scoreSystem.BestScore : (long?)null;
            SetScore(score, bestScore, true);

            float combo = _scoreSystem != null ? _scoreSystem.CurrentComboMultiplier : 1f;
            int comboTier = _scoreSystem != null ? _scoreSystem.CurrentComboTier : 0;
            SetCombo(combo, comboTier, true);

            int cycleIndex = _difficultyDirector != null ? _difficultyDirector.CurrentCycleIndex : -1;
            float? difficultyScalar = _difficultyDirector != null ? _difficultyDirector.CurrentDifficultyScalar : (float?)null;
            SetCycle(cycleIndex, difficultyScalar, true);

            float stabilityNormalized = _stabilitySystem != null ? _stabilitySystem.NormalizedStability : 1f;
            SetStability(stabilityNormalized, true);
        }

        private void PollForChanges()
        {
            if (_scoreSystem != null)
            {
                SetScore(_scoreSystem.CurrentScore, _scoreSystem.BestScore);
                SetCombo(_scoreSystem.CurrentComboMultiplier, _scoreSystem.CurrentComboTier);
            }

            if (_stabilitySystem != null)
            {
                SetStability(_stabilitySystem.NormalizedStability);
            }

            if (_difficultyDirector != null)
            {
                SetCycle(_difficultyDirector.CurrentCycleIndex, _difficultyDirector.CurrentDifficultyScalar);
            }
        }

        private void HandleScoreChanged(long current, long best)
        {
            if (_debugLogs)
            {
                Debug.Log($"[QS_HUD] Score update -> current={current}, best={best}");
            }
            SetScore(current, best, true);
        }

        private void HandleComboChanged(float multiplier, int tier)
        {
            if (_debugLogs)
            {
                Debug.Log($"[QS_HUD] Combo update -> x{multiplier:0.00} tier={tier}");
            }
            SetCombo(multiplier, tier, true);
        }

        private void HandleStabilityChanged(float normalized)
        {
            if (_debugLogs)
            {
                Debug.Log($"[QS_HUD] Stability update -> normalized={normalized:0.00}");
            }
            SetStability(normalized, true);
        }

        private void HandleCycleChanged(int cycleIndex)
        {
            if (_debugLogs)
            {
                Debug.Log($"[QS_HUD] Cycle update -> C{cycleIndex}");
            }
            SetCycle(cycleIndex, _difficultyDirector != null ? _difficultyDirector.CurrentDifficultyScalar : (float?)null, true);
        }

        private void HandleGameStateChanged(QS_GameState previous, QS_GameState next)
        {
            SetGameState(next);
        }

        private void HandleRunStarted()
        {
            RefreshAll();
            UpdateHudVisibility(_gameManager != null ? _gameManager.CurrentState : QS_GameState.Playing);
        }

        private void HandleRunReset()
        {
            RefreshAll();
        }

        private void UpdateHudVisibility(QS_GameState state)
        {
            if (_hudRoot == null || !_hideWhenNotPlaying)
            {
                return;
            }

            bool visible = state == QS_GameState.Playing || state == QS_GameState.Countdown;
            if (_hudRoot.activeSelf != visible)
            {
                _hudRoot.SetActive(visible);
            }
        }

        public void SetScore(long totalScore, long? bestOverride = null, bool force = false)
        {
            long bestCandidate = bestOverride ?? (_scoreSystem != null ? _scoreSystem.BestScore : _bestScore);
            bestCandidate = Math.Max(bestCandidate, totalScore);

            bool scoreChanged = force || totalScore != _lastScore;
            bool bestChanged = force || bestCandidate != _bestScore;
            if (!scoreChanged && !bestChanged)
            {
                return;
            }

            _lastScore = totalScore;
            _bestScore = Math.Max(_bestScore, bestCandidate);

            if ((scoreChanged || force) && _textScore != null)
            {
                _textScore.text = FormatScore(totalScore);
            }

            if (bestChanged || scoreChanged || force)
            {
                UpdateBestScoreLabel(_bestScore);
            }
        }

        public void SetHighScore(long bestScore, bool force = false)
        {
            if (!force && bestScore <= _bestScore)
            {
                return;
            }

            _bestScore = Math.Max(_bestScore, bestScore);
            UpdateBestScoreLabel(_bestScore);
        }

        public void SetCombo(float multiplier, int tier, bool force = false)
        {
            bool changed = force || !Mathf.Approximately(multiplier, _lastComboMultiplier) || tier != _lastComboTier;
            if (!changed)
            {
                return;
            }

            _lastComboMultiplier = multiplier;
            _lastComboTier = tier;

            if (_textCombo != null)
            {
                _textCombo.text = FormatCombo(multiplier, tier);
            }
        }

        public void SetCombo(int combo, bool showNow)
        {
            SetCombo(combo, combo, showNow);
        }

        public void SetCycle(int cycleIndex, float? currentD = null, bool force = false)
        {
            bool cycleChanged = cycleIndex != _lastCycleIndex;
            bool difficultyChanged = currentD.HasValue && !Mathf.Approximately(currentD.Value, _lastDifficultyScalar);
            if (!force && !cycleChanged && !difficultyChanged)
            {
                return;
            }

            _lastCycleIndex = cycleIndex;
            if (currentD.HasValue)
            {
                _lastDifficultyScalar = currentD.Value;
            }

            if (_textCycle != null)
            {
                if (cycleIndex < 0)
                {
                    _textCycle.text = "C?";
                }
                else if (currentD.HasValue)
                {
                    _textCycle.text = $"C{cycleIndex} (D{currentD.Value:0.00})";
                }
                else
                {
                    _textCycle.text = $"C{cycleIndex}";
                }
            }
        }

        public void SetStability(float normalized, bool force = false)
        {
            float clamped = Mathf.Clamp01(normalized);
            if (!force && Mathf.Approximately(clamped, _lastStabilityNormalized))
            {
                return;
            }

            _lastStabilityNormalized = clamped;

            if (_barStabilityFill != null)
            {
                _barStabilityFill.fillAmount = clamped;
            }

            if (_textStability != null)
            {
                int percent = Mathf.RoundToInt(clamped * 100f);
                _textStability.text = $"STABILITY {percent}%";
            }
        }

        public void SetGameState(QS_GameState state)
        {
            UpdateHudVisibility(state);
        }

        public void SetScoreSystem(QS_ScoreSystem system)
        {
            if (_scoreSystem == system)
            {
                return;
            }

            bool wasEnabled = isActiveAndEnabled;
            if (wasEnabled)
            {
                Unsubscribe();
            }

            _scoreSystem = system;
            _warnedMissingScore = false;

            if (wasEnabled)
            {
                Subscribe();
                RefreshAll();
            }
        }

        public void SetStabilitySystem(QS_StabilitySystem system)
        {
            if (_stabilitySystem == system)
            {
                return;
            }

            bool wasEnabled = isActiveAndEnabled;
            if (wasEnabled)
            {
                Unsubscribe();
            }

            _stabilitySystem = system;
            _warnedMissingStability = false;

            if (wasEnabled)
            {
                Subscribe();
                RefreshAll();
            }
        }

        public void SetDifficultyDirector(QS_DifficultyDirector director)
        {
            if (_difficultyDirector == director)
            {
                return;
            }

            bool wasEnabled = isActiveAndEnabled;
            if (wasEnabled)
            {
                Unsubscribe();
            }

            _difficultyDirector = director;
            _warnedMissingDifficulty = false;

            if (wasEnabled)
            {
                Subscribe();
                RefreshAll();
            }
        }

        public void SetGameManager(QS_GameManager manager)
        {
            if (_gameManager == manager)
            {
                return;
            }

            bool wasEnabled = isActiveAndEnabled;
            if (wasEnabled)
            {
                Unsubscribe();
            }

            _gameManager = manager;
            _warnedMissingGameManager = false;

            if (wasEnabled)
            {
                Subscribe();
                RefreshAll();
            }
        }

        private void UpdateBestScoreLabel(long bestScore)
        {
            if (_textHighScore != null)
            {
                _textHighScore.text = $"BEST: {FormatScore(bestScore)}";
            }
        }

        private void ValidateUiBindings()
        {
            if (_warnedMissingUi)
            {
                return;
            }

            string missing = string.Empty;

            if (_textScore == null) missing += "scoreText, ";
            if (_textHighScore == null) missing += "highScoreText, ";
            if (_textCombo == null) missing += "comboText, ";
            if (_textCycle == null) missing += "cycleText, ";
            if (_barStabilityFill == null) missing += "stabilityFill, ";
            if (_textStability == null) missing += "stabilityText, ";

            if (string.IsNullOrEmpty(missing))
            {
                return;
            }

            missing = missing.TrimEnd(' ', ',');
            Debug.LogWarning($"[QS_HUD] Missing HUD UI references: {missing}. Assign them on QS_HUDController.");
            _warnedMissingUi = true;
        }

        private static string FormatScore(long score)
        {
            return score.ToString("N0");
        }

        private static string FormatCombo(float multiplier, int tier)
        {
            if (tier <= 1 || multiplier <= 1f)
            {
                return "x1 COMBO";
            }

            if (Mathf.Approximately(multiplier, Mathf.Round(multiplier)))
            {
                return $"x{Mathf.RoundToInt(multiplier)} COMBO";
            }

            return $"x{multiplier:0.0} COMBO";
        }
    }
}
