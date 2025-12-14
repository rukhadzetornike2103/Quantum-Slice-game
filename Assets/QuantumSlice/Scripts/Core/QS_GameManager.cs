using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using QuantumSlice.Gameplay;

namespace QuantumSlice.Core
{
    public enum QS_GameState
    {
        Boot,
        Menu,
        Countdown,
        Playing,
        GameOver
    }

    public class QS_GameManager : MonoBehaviour
    {
        [SerializeField] private QS_GameState _initialState = QS_GameState.Menu;
        [SerializeField] private float _countdownDurationSeconds = 3f;
        [SerializeField] private QuantumSlice.Gameplay.QS_StabilitySystem _stabilitySystem;

        public static QS_GameManager Instance { get; private set; }

        public QS_GameState CurrentState { get; private set; }
        public float RunTimeSeconds { get; private set; }
        public float CountdownRemainingSeconds { get; private set; }

        public event Action<QS_GameState, QS_GameState> OnGameStateChanged;
        public event Action OnRunStarted;
        public event Action OnRunEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            RunTimeSeconds = 0f;
            CountdownRemainingSeconds = 0f;
            CurrentState = _initialState;

            BindStabilitySystem();
        }

        private void Update()
        {
            if (CurrentState == QS_GameState.Playing)
            {
                RunTimeSeconds += Time.deltaTime;
            }
            else if (CurrentState == QS_GameState.Countdown)
            {
                CountdownRemainingSeconds = Mathf.Max(0f, CountdownRemainingSeconds - Time.deltaTime);
                if (CountdownRemainingSeconds <= 0f)
                {
                    StartPlaying();
                }
            }
        }

        public void EnterMenu()
        {
            RunTimeSeconds = 0f;
            CountdownRemainingSeconds = 0f;
            SetState(QS_GameState.Menu);
        }

        public void StartCountdown()
        {
            RunTimeSeconds = 0f;
            CountdownRemainingSeconds = _countdownDurationSeconds;
            SetState(QS_GameState.Countdown);
        }

        public void StartPlaying()
        {
            SetState(QS_GameState.Playing);
            // TODO (Branch 19): pass real difficulty scalar instead of placeholder
            BindStabilitySystem();

            if (_stabilitySystem != null)
            {
                _stabilitySystem.ResetForNewRun(0f);
            }
        }

        public void TriggerGameOver()
        {
            SetState(QS_GameState.GameOver);
        }

        private void OnDestroy()
        {
            if (_stabilitySystem != null)
            {
                _stabilitySystem.OnFailTriggered -= HandleRunFailed;
            }
        }

        private void SetState(QS_GameState newState)
        {
            if (CurrentState == newState)
            {
                return;
            }

            QS_GameState previous = CurrentState;
            CurrentState = newState;

            if (previous != QS_GameState.Playing && newState == QS_GameState.Playing)
            {
                RunTimeSeconds = 0f;
                CountdownRemainingSeconds = 0f;
                OnRunStarted?.Invoke();
            }

            if (previous != QS_GameState.GameOver && newState == QS_GameState.GameOver)
            {
                OnRunEnded?.Invoke();
            }

            OnGameStateChanged?.Invoke(previous, newState);
        }

        private void BindStabilitySystem()
        {
            if (_stabilitySystem == null)
            {
                _stabilitySystem = FindFirstObjectByType<QuantumSlice.Gameplay.QS_StabilitySystem>();
            }

            if (_stabilitySystem != null)
            {
                _stabilitySystem.OnFailTriggered -= HandleRunFailed;
                _stabilitySystem.OnFailTriggered += HandleRunFailed;
            }
        }

        private void HandleRunFailed(FailReason reason)
        {
            if (CurrentState == QS_GameState.GameOver)
            {
                return;
            }

            TriggerGameOver();
        }
    }
}
