using System.Reflection;
using NUnit.Framework;
using QuantumSlice.Core;
using QuantumSlice.Gameplay;
using QuantumSlice.Gameplay.Difficulty;
using QuantumSlice.Gameplay.Scoring;
using UnityEngine;

namespace Tests.EditMode
{
    public class GameSystemsComprehensiveTests
    {
        private QS_GameManager _gameManager;
        private QS_StabilitySystem _stability;
        private QS_ScoreSystem _scoreSystem;
        private QS_DifficultyDirector _difficultyDirector;

        [TearDown]
        public void TearDown()
        {
            if (_difficultyDirector != null)
            {
                Object.DestroyImmediate(_difficultyDirector.gameObject);
                _difficultyDirector = null;
            }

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

            var gmInstanceField = typeof(QS_GameManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            gmInstanceField?.SetValue(null, null);
        }

        [Test]
        public void GameManager_FiresEventsAcrossStateChanges()
        {
            _gameManager = new GameObject("GM").AddComponent<QS_GameManager>();

            int gameStateChanges = 0;
            int runStarted = 0;
            int runEnded = 0;

            _gameManager.OnGameStateChanged += (_, __) => gameStateChanges++;
            _gameManager.OnRunStarted += () => runStarted++;
            _gameManager.OnRunEnded += () => runEnded++;

            _gameManager.StartPlaying();
            _gameManager.TriggerGameOver();

            Assert.AreEqual(QS_GameState.GameOver, _gameManager.CurrentState, "GameManager should end in GameOver.");
            Assert.AreEqual(2, gameStateChanges, "Two state changes expected: Menu->Playing and Playing->GameOver.");
            Assert.AreEqual(1, runStarted, "Run start should fire once.");
            Assert.AreEqual(1, runEnded, "Run end should fire once.");
        }

        [Test]
        public void DifficultyDirector_CycleChangesRaiseEvent()
        {
            _gameManager = new GameObject("GM").AddComponent<QS_GameManager>();
            _difficultyDirector = new GameObject("Difficulty").AddComponent<QS_DifficultyDirector>();

            var config = ScriptableObject.CreateInstance<QS_DifficultyConfig>();
            var cycles = new[]
            {
                new QS_DifficultyConfig.CycleConfig
                {
                    id = "C0",
                    minDifficulty = 0f,
                    maxDifficulty = 0.3f
                },
                new QS_DifficultyConfig.CycleConfig
                {
                    id = "C1",
                    minDifficulty = 0.31f,
                    maxDifficulty = 1f
                }
            };
            SetPrivateField(config, "_cycles", cycles);

            _difficultyDirector.SetGameManager(_gameManager);
            _difficultyDirector.SetDifficultyConfig(config);
            _gameManager.StartPlaying();

            int cycleChanges = 0;
            _difficultyDirector.OnCycleChanged += _ => cycleChanges++;

            InvokePrivateUpdateDifficulty(_difficultyDirector, 0f);
            InvokePrivateUpdateDifficulty(_difficultyDirector, 120f);

            Assert.GreaterOrEqual(cycleChanges, 1, "At least one cycle change should be observed.");
            Assert.AreEqual(1, _difficultyDirector.CurrentCycleIndex, "Final cycle index should be the second cycle after high difficulty.");
            Assert.IsNotNull(_difficultyDirector.CurrentCycle, "Current cycle should be set.");
        }

        [Test]
        public void ScoreSystem_ComboRampsWithMomentum()
        {
            _scoreSystem = new GameObject("Score").AddComponent<QS_ScoreSystem>();
            // Provide a test-friendly config to trigger combo growth quickly.
            var cfg = ScriptableObject.CreateInstance<QS_ScoreConfig>();
            cfg.comboHitThreshold = 1;
            cfg.comboStep = 0.5f;
            cfg.momentumGainPerKill = 1f;
            _scoreSystem.SetConfig(cfg);
            _scoreSystem.HandleRunStarted(0f);

            int comboEvents = 0;
            float lastCombo = 1f;
            _scoreSystem.OnComboChanged += (mult, _) =>
            {
                comboEvents++;
                lastCombo = mult;
            };

            for (int i = 0; i < 6; i++)
            {
                _scoreSystem.RegisterShapeDestroyed(false, 0, 1f);
            }

            Assert.Greater(comboEvents, 0, "Combo should emit events after enough kills.");
            Assert.Greater(lastCombo, 1f, "Combo multiplier should be above the base 1x after sustained kills.");
        }

        [Test]
        public void Stability_SoftStrainClampsAndEmits()
        {
            _stability = new GameObject("Stability").AddComponent<QS_StabilitySystem>();
            SetPrivateField(_stability, "_enableSoftStrain", true);

            float lastStrain = -1f;
            _stability.OnSoftStrainChanged += value => lastStrain = value;

            _stability.RegisterSoftStrain(0.6f);
            Assert.AreEqual(0.6f, lastStrain, 0.001f, "Soft strain should update to 0.6 when applied.");

            _stability.RegisterSoftStrain(2f);
            Assert.AreEqual(1f, lastStrain, 0.001f, "Soft strain should clamp to 1.0 when over-applied.");
        }

        [Test]
        public void ScoreSystem_RunResetClearsStats()
        {
            _scoreSystem = new GameObject("Score").AddComponent<QS_ScoreSystem>();
            _scoreSystem.HandleRunStarted(0f);
            _scoreSystem.RegisterShapeDestroyed(false, 0, 1f);

            Assert.Greater(_scoreSystem.CurrentScore, 0, "Score should be non-zero after a kill.");

            _scoreSystem.HandleRunStarted(0f);

            Assert.AreEqual(0, _scoreSystem.CurrentScore, "Score should reset to zero on run reset.");
            Assert.AreEqual(1f, _scoreSystem.CurrentComboMultiplier, "Combo multiplier should reset to base after run reset.");
            Assert.AreEqual(0, _scoreSystem.CurrentComboTier, "Combo tier should reset after run reset.");
        }

        private static void SetPrivateField<T>(object target, string fieldName, T value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }

        private static void InvokePrivateUpdateDifficulty(QS_DifficultyDirector director, float runTimeSeconds)
        {
            var method = typeof(QS_DifficultyDirector).GetMethod("UpdateDifficulty", BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(director, new object[] { runTimeSeconds });
        }
    }
}
