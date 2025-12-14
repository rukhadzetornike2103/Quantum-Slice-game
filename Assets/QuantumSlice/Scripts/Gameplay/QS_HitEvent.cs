using UnityEngine;

namespace QuantumSlice.Gameplay
{
    public struct HitEvent
    {
        public QS_Shape hitShape { get; set; }
        public SliceData sourceSlice { get; set; }
        public Vector2 impactPoint { get; set; }
        public float hitTime { get; set; }
        public int segmentIndex { get; set; }

        public HitEvent(QS_Shape hitShape, SliceData sourceSlice, Vector2 impactPoint, float hitTime, int segmentIndex)
        {
            this.hitShape = hitShape;
            this.sourceSlice = sourceSlice;
            this.impactPoint = impactPoint;
            this.hitTime = hitTime;
            this.segmentIndex = segmentIndex;
        }
    }
}
