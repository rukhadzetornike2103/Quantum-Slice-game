using System;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    [Serializable]
    public class QS_PortalChainRules
    {
        [Header("Speed Multipliers")]
        [Range(1.0f, 1.5f)] public float speedMultiplierChainBase = 1.1f;
        [Range(1.0f, 2.0f)] public float speedCapFactor = 1.6f;

        [Header("Teleport Caps")]
        [Min(0)] public int maxTeleportsPerShapeBase = 2;
        [Min(0)] public int maxTeleportsPerShapeHigh = 4;
        [Min(0)] public int maxTeleportsPerSlice = 8;
        [Min(0)] public int maxTeleportsPerRun = 300;

        [Header("Chain Bonus")]
        public float[] chainBonusCurve = new float[] { 1.0f, 1.0f, 1.1f, 1.25f, 1.4f };
    }
}
