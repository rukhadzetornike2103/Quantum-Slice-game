using UnityEngine;

namespace QuantumSlice.Core
{
    /// <summary>
    /// Static difficulty model for Quantum Slice, matching the design document formulas.
    /// </summary>
    public static class QS_DifficultyModel
    {
        private const float BaseCap = 1f;
        private const float BaseC = 0.985f;

        public static float BaseDifficulty(float tSeconds)
        {
            float t = tSeconds / 3f;
            return BaseCap * (1f - Mathf.Pow(BaseC, t));
        }

        public static float SpawnRate(float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            return Mathf.Lerp(1.5f, 6f, Mathf.Pow(d, 1.1f));
        }

        public static float ShapeSpeed(float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            return Mathf.Lerp(3f, 11f, Mathf.Pow(d, 1f));
        }

        public static int MaxThreats(float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            return Mathf.RoundToInt(Mathf.Lerp(3f, 14f, Mathf.Pow(d, 1.2f)));
        }

        public static int MissTolerance(float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            return Mathf.RoundToInt(Mathf.Lerp(5f, 1f, d));
        }

        public static int PortalLimit(float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            return Mathf.RoundToInt(Mathf.Lerp(2f, 6f, Mathf.Pow(d, 0.7f)));
        }

        public static float ComplexityWeight(float difficulty)
        {
            return Mathf.Clamp01(difficulty);
        }

        public static float EffectiveDifficulty(float tSeconds, float performance)
        {
            float baseD = BaseDifficulty(tSeconds);
            float adjust = 0.15f * Mathf.Clamp(performance, -1f, 1f);
            return Mathf.Clamp01(baseD + adjust);
        }
    }
}
