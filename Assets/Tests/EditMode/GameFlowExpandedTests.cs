using System.Reflection;
using NUnit.Framework;
using QuantumSlice.Core;
using QuantumSlice.Gameplay;
using QuantumSlice.Gameplay.Scoring;
using UnityEngine;

namespace Tests.EditMode
{
    public class GameFlowExpandedTests
    {
        private QS_GameManager _gameManager;
        private QS_StabilitySystem _stability;
        private QS_ScoreSystem _scoreSystem;

        [TearDown]
        public void TearDown()
        {
            if (_scoreSystem != null)
            {
                Object.DestroyImmediate(_scoreSystem.gameObject);
                _scoreSystem = null;
            }

            if (_stability != null)
            {
                Object.DestroyImmediate(_stability.gameObject);
                _stability = null;
            }

            if (_gameManager != null)
            {
                Object.DestroyImmediate(_gameManager.gameObject);
                _gameManager = null;
            }

            // Reset static singleton to avoid leakage between tests.
            var gmInstanceField = typeof(QS_GameManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            gmInstanceField?.SetValue(null, null);
        }

        [Test]
        public void GameManager_StartPlayingRaisesEventAndResetsTimer()
        {
            _gameManager = new GameObject("GM").AddComponent<QS_GameManager>();

            bool runStarted = false;
            _gameManager.OnRunStarted += () => runStarted = true;

            _gameManager.StartPlaying();

            Assert.IsTrue(runStarted, "OnRunStarted event should fire when StartPlaying is called.");
            Assert.AreEqual(QS_GameState.Playing, _gameManager.CurrentState, "GameManager should enter Playing state.");
            Assert.AreEqual(0f, _gameManager.RunTimeSeconds, "Run timer should reset to zero on StartPlaying.");
        }

        [Test]
        public void Stability_ResetUsesBaseCapacityWithoutDirector()
        {
            _stability = new GameObject("Stability").AddComponent<QS_StabilitySystem>();

            // Force deterministic capacity: use base caps instead of difficulty scaling.
            SetPrivateField(_stability, "_useDifficultyScaling", false);
            SetPrivateField(_stability, "_baseMaxStabilityPoints", 4);

            _stability.ResetForNewRun(0.75f);

            Assert.AreEqual(4, _stability.MaxStabilityPoints, "Stability max should respect the base cap when difficulty director is absent.");
            Assert.AreEqual(4, _stability.CurrentStabilityPoints, "Current stability should start full after reset.");
            Assert.AreEqual(1f, _stability.NormalizedStability, "Normalized stability should be full after reset.");
        }

        [Test]
        public void ScoreSystem_ScoreAndBestIncreaseOnKill()
        {
            _scoreSystem = new GameObject("Score").AddComponent<QS_ScoreSystem>();
            _scoreSystem.HandleRunStarted(0f);

            bool scoreChanged = false;
            _scoreSystem.OnScoreChanged += (_, __) => scoreChanged = true;

            _scoreSystem.RegisterShapeDestroyed(false, 0, 1f);

            Assert.IsTrue(scoreChanged, "OnScoreChanged should fire when a shape is destroyed.");
            Assert.Greater(_scoreSystem.CurrentScore, 0, "Score should increase after destroying a shape.");
            Assert.AreEqual(_scoreSystem.CurrentScore, _scoreSystem.BestScore, "Best score should track current score in a new run.");
        }

        [Test]
        public void ScoreSystem_LeaksDriveStabilityToGameOver()
        {
            _gameManager = new GameObject("GM").AddComponent<QS_GameManager>();
            _stability = new GameObject("Stability").AddComponent<QS_StabilitySystem>();
            _scoreSystem = new GameObject("Score").AddComponent<QS_ScoreSystem>();

            // Ensure the systems are bound to each other.
            _stability.SetScoreSystem(_scoreSystem);
            SetPrivateField(_scoreSystem, "_gameManager", _gameManager);

            _gameManager.StartPlaying();

            int leaksToFail = _stability.MaxStabilityPoints;
            for (int i = 0; i < leaksToFail; i++)
            {
                _scoreSystem.RegisterShapeLeak(null);
            }

            Assert.AreEqual(QS_GameState.GameOver, _gameManager.CurrentState, "Game should enter GameOver after consuming all stability.");
            Assert.IsTrue(_stability.HasTriggeredFail, "Stability system should report fail after max leaks.");
            Assert.AreEqual(0, _stability.CurrentStabilityPoints, "Stability points should be depleted after enough leaks.");
        }

        private static void SetPrivateField<T>(object target, string fieldName, T value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}
