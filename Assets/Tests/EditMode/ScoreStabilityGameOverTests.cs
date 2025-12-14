using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using QuantumSlice.Core;
using QuantumSlice.Gameplay;
using QuantumSlice.Gameplay.Scoring;

namespace Tests.EditMode
{
    public class ScoreStabilityGameOverTests
    {
        private QS_GameManager _gameManager;
        private QS_StabilitySystem _stability;
        private QS_ScoreSystem _score;

        [TearDown]
        public void TearDown()
        {
            if (_score != null)
            {
                Object.DestroyImmediate(_score.gameObject);
                _score = null;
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
        public void LeaksTriggerGameOverWhenPlaying()
        {
            CreateSystemsAndStartRun(testMode: false);

            int leaksToFail = _stability.MaxStabilityPoints;
            for (int i = 0; i < leaksToFail; i++)
            {
                _score.RegisterShapeLeak(null);
            }

            Assert.AreEqual(QS_GameState.GameOver, _gameManager.CurrentState, "Game should be in GameOver after enough leaks.");
            Assert.IsTrue(_stability.HasTriggeredFail, "Stability should have triggered fail.");
            Assert.AreEqual(0, _stability.CurrentStabilityPoints, "Stability should be depleted.");
        }

        [Test]
        public void TestModeDoesNotContinueAfterGameOver()
        {
            CreateSystemsAndStartRun(testMode: true);

            int leaksToFail = _stability.MaxStabilityPoints;
            for (int i = 0; i < leaksToFail; i++)
            {
                _score.RegisterShapeLeak(null);
            }

            Assert.AreEqual(QS_GameState.GameOver, _gameManager.CurrentState, "Game should be in GameOver after enough leaks.");

            // Additional leak attempts in GameOver should be ignored even in test mode.
            int leaksUsedBefore = _stability.LeaksUsed;
            _score.RegisterShapeLeak(null);

            Assert.AreEqual(QS_GameState.GameOver, _gameManager.CurrentState, "GameOver should persist after extra leaks.");
            Assert.AreEqual(leaksUsedBefore, _stability.LeaksUsed, "No extra leaks should be consumed after GameOver.");
        }

        private void CreateSystemsAndStartRun(bool testMode)
        {
            _gameManager = new GameObject("GM").AddComponent<QS_GameManager>();
            _stability = new GameObject("Stability").AddComponent<QS_StabilitySystem>();
            _score = new GameObject("Score").AddComponent<QS_ScoreSystem>();

            SetPrivateField(_score, "_testMode", testMode);

            // Ensure all systems see each other before starting the run.
            _gameManager.StartPlaying();
        }

        private static void SetPrivateField<T>(object target, string fieldName, T value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}
