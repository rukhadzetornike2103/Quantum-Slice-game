using System;
using System.Collections.Generic;
using UnityEngine;
using QuantumSlice.Core;

namespace QuantumSlice.Gameplay
{
    public class QS_ShapeSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QS_PlayfieldConfig playfieldConfig;
        [SerializeField] private Transform shapesRoot;
        [SerializeField] private QS_ShapePool shapePool;
        [SerializeField] private QS_Shape[] shapePrefabs;
        [SerializeField] private QuantumSlice.Gameplay.Difficulty.QS_DifficultyDirector _difficultyDirector;
        [SerializeField] private QS_GameManager _gameManager;

        [Header("Spawn Timing (shapes / second)")]
        [SerializeField] private float spawnRateMin = 1.5f;
        [SerializeField] private float spawnRateMax = 3.0f;
        [SerializeField] private bool useConstantRate = true;

        [Header("Speed (units / second)")]
        [SerializeField] private float speedMin = 3f;
        [SerializeField] private float speedMax = 5f;

        [Header("Lanes")]
        [SerializeField] private bool[] laneEnabled;

        [Header("Capacity")]
        [SerializeField] private int maxActiveShapes = 6;

        [Header("Debug")]
        [SerializeField] private bool spawnerEnabled = true;
        [SerializeField] private bool useRandomSeed = false;
        [SerializeField] private int randomSeed = 0;

        private float timeSinceLastSpawn;
        private readonly List<QS_ShapeMotion> activeShapes = new List<QS_ShapeMotion>();
        private System.Random seededRandom;

        public int ActiveShapeCount => activeShapes.Count;

        private void Awake()
        {
            if (_gameManager == null)
            {
                _gameManager = QS_GameManager.Instance != null ? QS_GameManager.Instance : FindFirstObjectByType<QS_GameManager>();
            }

            if (useRandomSeed)
            {
                seededRandom = new System.Random(randomSeed);
            }
        }

        private void Update()
        {
            if (!spawnerEnabled)
            {
                return;
            }

            if (_gameManager != null && _gameManager.CurrentState != QS_GameState.Playing)
            {
                return;
            }

            if (playfieldConfig == null || shapePrefabs == null || shapePrefabs.Length == 0)
            {
                return;
            }

            timeSinceLastSpawn += Time.deltaTime;
            float interval = GetCurrentSpawnIntervalSeconds();
            int maxActive = ResolveMaxActiveShapes();

            if (timeSinceLastSpawn >= interval && activeShapes.Count < maxActive)
            {
                TrySpawnShape();
                timeSinceLastSpawn = 0f;
            }
        }

        private float GetCurrentSpawnIntervalSeconds()
        {
            float intervalMin = 0f;
            float intervalMax = 0f;

            if (_difficultyDirector != null && _difficultyDirector.CurrentSpawnIntervalMin > 0f && _difficultyDirector.CurrentSpawnIntervalMax > 0f)
            {
                intervalMin = _difficultyDirector.CurrentSpawnIntervalMin;
                intervalMax = _difficultyDirector.CurrentSpawnIntervalMax;
            }

            if (intervalMin <= 0f || intervalMax <= 0f)
            {
                float spawnRate = Mathf.Clamp((spawnRateMin + spawnRateMax) * 0.5f, 0.01f, 100f);
                return 1f / spawnRate;
            }

            if (useConstantRate)
            {
                return Mathf.Lerp(intervalMin, intervalMax, 0.5f);
            }

            return Mathf.Lerp(intervalMin, intervalMax, RandomValue());
        }

        private void TrySpawnShape()
        {
            if (shapePool == null)
            {
                return;
            }

            float[] lanes = playfieldConfig.LaneX;
            if (lanes == null || lanes.Length == 0)
            {
                return;
            }

            int laneIndex = ChooseLaneIndex(lanes.Length);
            laneIndex = Mathf.Clamp(laneIndex, 0, lanes.Length - 1);

            float x = lanes[laneIndex];
            float y = playfieldConfig.SpawnLineY;
            Vector3 spawnPos = new Vector3(x, y, 0f);

            QS_Shape prefab = ChooseShapePrefab();
            if (prefab == null)
            {
                return;
            }

            QS_ShapeMotion motion = shapePool.BorrowShape(GetShapeId(prefab));
            if (motion == null)
            {
                return;
            }

            float speed = ChooseSpeed();
            motion.transform.position = spawnPos;
            motion.Activate(shapePool, playfieldConfig, motion.GetComponent<QS_Shape>(), speed, this);
            RegisterActiveShape(motion);
        }

        private int ChooseLaneIndex(int laneCount)
        {
            List<int> enabled = new List<int>();
            if (laneEnabled == null || laneEnabled.Length < laneCount)
            {
                for (int i = 0; i < laneCount; i++)
                {
                    enabled.Add(i);
                }
            }
            else
            {
                for (int i = 0; i < laneCount; i++)
                {
                    if (laneEnabled[i])
                    {
                        enabled.Add(i);
                    }
                }
            }

            if (enabled.Count == 0)
            {
                return laneCount / 2;
            }

            int idx = RandomRangeInt(0, enabled.Count);
            return enabled[idx];
        }

        private QS_Shape ChooseShapePrefab()
        {
            if (shapePrefabs == null || shapePrefabs.Length == 0)
            {
                return null;
            }

            int idx = RandomRangeInt(0, shapePrefabs.Length);
            return shapePrefabs[idx];
        }

        private float ChooseSpeed()
        {
            float min = speedMin;
            float max = speedMax;

            if (_difficultyDirector != null && _difficultyDirector.CurrentFallSpeedMin > 0f && _difficultyDirector.CurrentFallSpeedMax > 0f)
            {
                min = _difficultyDirector.CurrentFallSpeedMin;
                max = _difficultyDirector.CurrentFallSpeedMax;
            }

            if (max <= min)
            {
                return min;
            }

            float t = RandomValue();
            return Mathf.Lerp(min, max, t);
        }

        public void RegisterActiveShape(QS_ShapeMotion motion)
        {
            if (motion != null && !activeShapes.Contains(motion))
            {
                activeShapes.Add(motion);
            }
        }

        public void OnShapeDespawned(QS_ShapeMotion motion)
        {
            if (motion != null)
            {
                activeShapes.Remove(motion);
            }
        }

        private int ResolveMaxActiveShapes()
        {
            if (_difficultyDirector != null && _difficultyDirector.CurrentMaxActiveShapes > 0)
            {
                return _difficultyDirector.CurrentMaxActiveShapes;
            }

            return maxActiveShapes;
        }

        public void SetDifficultyDirector(QuantumSlice.Gameplay.Difficulty.QS_DifficultyDirector director)
        {
            _difficultyDirector = director;
        }

        public void SetGameManager(QS_GameManager gm)
        {
            _gameManager = gm;
        }

        private int RandomRangeInt(int minInclusive, int maxExclusive)
        {
            if (seededRandom != null)
            {
                return seededRandom.Next(minInclusive, maxExclusive);
            }

            return UnityEngine.Random.Range(minInclusive, maxExclusive);
        }

        private float RandomValue()
        {
            if (seededRandom != null)
            {
                return (float)seededRandom.NextDouble();
            }

            return UnityEngine.Random.value;
        }

        private string GetShapeId(QS_Shape prefab)
        {
            if (prefab == null)
            {
                return string.Empty;
            }

            return prefab.ShapeType.ToString();
        }
    }
}
