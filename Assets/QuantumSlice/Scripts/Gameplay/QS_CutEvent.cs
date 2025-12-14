using UnityEngine;

namespace QuantumSlice.Gameplay
{
    public enum CutQuality
    {
        Weak,
        Normal,
        Strong,
        Perfect
    }

    /// <summary>
    /// Canonical payload for a resolved cut: one slice decisively cutting one shape.
    /// </summary>
    public struct CutEvent
    {
        public QS_Shape Shape { get; }
        public QS_ShapeMotion ShapeMotion { get; }
        public SliceData Slice { get; }
        public Vector2 ImpactPoint { get; }
        public Vector2 SliceDirection { get; }

        public float Length { get; }
        public float Duration { get; }
        public float AvgSpeed { get; }
        public float CenterOffset { get; }
        public float Energy { get; }
        public CutQuality Quality { get; }

        public CutEvent(
            QS_Shape shape,
            QS_ShapeMotion shapeMotion,
            SliceData slice,
            Vector2 impactPoint,
            Vector2 sliceDirection,
            float length,
            float duration,
            float avgSpeed,
            float centerOffset,
            float energy,
            CutQuality quality)
        {
            Shape = shape;
            ShapeMotion = shapeMotion;
            Slice = slice;
            ImpactPoint = impactPoint;
            float mag = sliceDirection.magnitude;
            SliceDirection = mag > Mathf.Epsilon ? sliceDirection / mag : Vector2.zero;
            Length = length;
            Duration = duration;
            AvgSpeed = avgSpeed;
            CenterOffset = centerOffset;
            Energy = Mathf.Clamp01(energy);
            Quality = quality;
        }
    }
}
