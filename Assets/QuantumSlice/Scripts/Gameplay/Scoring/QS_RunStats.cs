using System;
using UnityEngine;

namespace QuantumSlice.Gameplay.Scoring
{
    [Serializable]
    public class QS_RunStats
    {
        public long totalScore;
        public float comboMultiplier;
        public int comboTier;
        public int shapesDestroyed;
        public int shapesLeaked;
        public int portalTeleports;
        public int portalChainsResolved;
        public int bestChainLength;
        public float runTimeSecondsAtBestCombo;

        public float hitRate;
        public float failRate;
        public float avgChainLength;
    }
}
