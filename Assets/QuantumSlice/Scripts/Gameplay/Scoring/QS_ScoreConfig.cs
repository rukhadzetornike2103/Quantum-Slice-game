using UnityEngine;

namespace QuantumSlice.Gameplay.Scoring
{
    [CreateAssetMenu(fileName = "QS_ScoreConfig", menuName = "QuantumSlice/ScoreConfig")]
    public class QS_ScoreConfig : ScriptableObject
    {
        [Header("Base Score Per Shape")]
        public float shapeScoreMin = 10f;
        public float shapeScoreMax = 40f;

        [Header("Multi-hit Slice Bonuses (percent of base total)")]
        public float multiHitBonus2HitsPercent = 0.05f;  // +5%
        public float multiHitBonus3PlusPercent = 0.10f;  // +10%

        [Header("Combo Core")]
        public float comboStep = 0.15f;
        public float comboDecayPerSecond = 0.15f;
        public float maxComboMultiplier = 3.0f;
        public int comboHitThreshold = 5;

        [Header("Momentum Gains / Losses")]
        public float momentumGainPerKill = 1f;
        public float momentumBonusPerChain = 1f;
        public float momentumBonusPerMultiHit = 1f;
        public float momentumLossPerLeak = 3f;
        public float momentumLossPerWhiff = 1.5f;
        public float momentumLossPerIdleSecond = 0.5f;

        [Header("Rolling Stats Window (seconds)")]
        public float rollingWindowSeconds = 25f;
    }
}
