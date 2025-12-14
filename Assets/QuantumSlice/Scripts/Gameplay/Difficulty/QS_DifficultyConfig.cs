using System;
using UnityEngine;

namespace QuantumSlice.Gameplay.Difficulty
{
    [CreateAssetMenu(fileName = "QS_DifficultyConfig", menuName = "QuantumSlice/Difficulty Config", order = 0)]
    public class QS_DifficultyConfig : ScriptableObject
    {
        [Serializable]
        public class CycleConfig
        {
            [Header("Identification")]
            public string id = "cycle";
            public string displayName = "Cycle";

            [Header("Timing / Difficulty Range")]
            public float startTimeSeconds = 0f;
            public float endTimeSeconds = 30f;
            public float minDifficulty = 0f;
            public float maxDifficulty = 0.25f;

            [Header("Spawn / Speed")]
            public float spawnIntervalMin = 0.8f;
            public float spawnIntervalMax = 1.2f;
            public float fallSpeedMin = 3f;
            public float fallSpeedMax = 5f;

            [Header("Limits")]
            public int maxActiveShapes = 6;
            public int portalLimit = 2;
            public int missTolerance = 5;

            [Header("Pattern Weights (optional)")]
            public float easyWeight = 1f;
            public float mediumWeight = 0f;
            public float hardWeight = 0f;
        }

        [SerializeField] private CycleConfig[] _cycles = Array.Empty<CycleConfig>();

        public CycleConfig[] Cycles => _cycles;

        public CycleConfig GetCycleForTime(float tSeconds)
        {
            if (_cycles == null || _cycles.Length == 0)
            {
                return null;
            }

            float t = Mathf.Max(0f, tSeconds);
            CycleConfig best = _cycles[0];

            for (int i = 0; i < _cycles.Length; i++)
            {
                CycleConfig c = _cycles[i];
                if (c == null)
                {
                    continue;
                }

                if (t >= c.startTimeSeconds && t < c.endTimeSeconds)
                {
                    return c;
                }

                if (t >= c.startTimeSeconds && c.startTimeSeconds >= best.startTimeSeconds)
                {
                    best = c;
                }
            }

            return best;
        }

        public CycleConfig GetCycleForDifficulty(float difficulty)
        {
            if (_cycles == null || _cycles.Length == 0)
            {
                return null;
            }

            float d = Mathf.Clamp01(difficulty);
            CycleConfig best = _cycles[_cycles.Length - 1];

            for (int i = 0; i < _cycles.Length; i++)
            {
                CycleConfig c = _cycles[i];
                if (c == null)
                {
                    continue;
                }

                if (d >= c.minDifficulty && d <= c.maxDifficulty)
                {
                    return c;
                }

                if (d >= c.minDifficulty && c.minDifficulty >= best.minDifficulty)
                {
                    best = c;
                }
            }

            return best;
        }

        [ContextMenu("Fill With Default Cycles")]
        private void FillWithDefaultCycles()
        {
            _cycles = new[]
            {
                new CycleConfig
                {
                    id = "C0",
                    displayName = "Warmup",
                    startTimeSeconds = 0f,
                    endTimeSeconds = 30f,
                    minDifficulty = 0f,
                    maxDifficulty = 0.2f,
                    spawnIntervalMin = 1.2f,
                    spawnIntervalMax = 1.6f,
                    fallSpeedMin = 3f,
                    fallSpeedMax = 4.5f,
                    maxActiveShapes = 5,
                    portalLimit = 1,
                    missTolerance = 5,
                    easyWeight = 1f,
                    mediumWeight = 0.5f,
                    hardWeight = 0f
                },
                new CycleConfig
                {
                    id = "C1",
                    displayName = "Ramp",
                    startTimeSeconds = 30f,
                    endTimeSeconds = 60f,
                    minDifficulty = 0.2f,
                    maxDifficulty = 0.45f,
                    spawnIntervalMin = 1.0f,
                    spawnIntervalMax = 1.3f,
                    fallSpeedMin = 4.5f,
                    fallSpeedMax = 6f,
                    maxActiveShapes = 6,
                    portalLimit = 2,
                    missTolerance = 4,
                    easyWeight = 0.6f,
                    mediumWeight = 0.8f,
                    hardWeight = 0.2f
                },
                new CycleConfig
                {
                    id = "C2",
                    displayName = "Press",
                    startTimeSeconds = 60f,
                    endTimeSeconds = 90f,
                    minDifficulty = 0.45f,
                    maxDifficulty = 0.7f,
                    spawnIntervalMin = 0.85f,
                    spawnIntervalMax = 1.1f,
                    fallSpeedMin = 6f,
                    fallSpeedMax = 8f,
                    maxActiveShapes = 7,
                    portalLimit = 3,
                    missTolerance = 3,
                    easyWeight = 0.3f,
                    mediumWeight = 0.9f,
                    hardWeight = 0.5f
                },
                new CycleConfig
                {
                    id = "C3",
                    displayName = "Peak",
                    startTimeSeconds = 90f,
                    endTimeSeconds = 999f,
                    minDifficulty = 0.7f,
                    maxDifficulty = 1f,
                    spawnIntervalMin = 0.7f,
                    spawnIntervalMax = 0.95f,
                    fallSpeedMin = 8f,
                    fallSpeedMax = 11f,
                    maxActiveShapes = 8,
                    portalLimit = 4,
                    missTolerance = 2,
                    easyWeight = 0.1f,
                    mediumWeight = 0.7f,
                    hardWeight = 1f
                }
            };

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
