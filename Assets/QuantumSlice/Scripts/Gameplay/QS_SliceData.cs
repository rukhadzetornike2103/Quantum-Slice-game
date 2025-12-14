using System.Collections.Generic;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    /// <summary>
    /// A single sampled point along a slice path.
    /// </summary>
    public struct SliceSample
    {
        public Vector2 worldPos;
        public float time;
        public Vector2 velocity;
    }

    /// <summary>
    /// Immutable data describing one completed slice.
    /// </summary>
    public class SliceData
    {
        public List<SliceSample> samples = new List<SliceSample>();
        public float startTime;
        public float endTime;
        public float totalLength;
        public Vector2 boundsMin;
        public Vector2 boundsMax;
        public int pointerId;
        public bool isValid;

        public int SampleCount => samples?.Count ?? 0;
        public float Duration => endTime - startTime;
    }
}
