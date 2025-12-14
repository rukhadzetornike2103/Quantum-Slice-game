using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    /// <summary>
    /// Detects slice–shape intersections by sampling slice segments against active shapes.
    /// </summary>
    public class QS_IntersectionSystem : MonoBehaviour
    {
        [SerializeField] private QS_SliceManager _sliceManager;
        [SerializeField] private float _segmentSampleStep = 0.1f;

        private readonly List<QS_Shape> _activeShapes = new List<QS_Shape>(128);
        private readonly HashSet<QS_Shape> _alreadyHit = new HashSet<QS_Shape>();

        public event Action<HitEvent> OnHit;
        public event Action<SliceData, IReadOnlyList<HitEvent>> OnHitsResolved;

        private void OnEnable()
        {
            if (_sliceManager != null)
            {
                _sliceManager.OnSliceCommitted += HandleSliceCommitted;
            }
        }

        private void OnDisable()
        {
            if (_sliceManager != null)
            {
                _sliceManager.OnSliceCommitted -= HandleSliceCommitted;
            }
        }

        public void RegisterShape(QS_Shape shape)
        {
            if (shape == null || _activeShapes.Contains(shape))
            {
                return;
            }

            _activeShapes.Add(shape);
        }

        public void UnregisterShape(QS_Shape shape)
        {
            if (shape == null)
            {
                return;
            }

            _activeShapes.Remove(shape);
            _alreadyHit.Remove(shape);
        }

        public void ProcessSlice(SliceData slice, float sliceTime)
        {
            if (slice == null || slice.samples == null || slice.samples.Count < 2)
            {
                return;
            }

            if (_activeShapes.Count == 0)
            {
                return;
            }

            var hits = new List<HitEvent>();
            _alreadyHit.Clear();
            float step = Mathf.Max(0.0001f, _segmentSampleStep);

            for (int i = 1; i < slice.samples.Count; i++)
            {
                Vector2 p0 = slice.samples[i - 1].worldPos;
                Vector2 p1 = slice.samples[i].worldPos;
                float segLen = Vector2.Distance(p0, p1);
                if (segLen <= Mathf.Epsilon)
                {
                    SamplePoint(p0, i - 1, slice, sliceTime, hits);
                    continue;
                }

                for (float d = 0f; d <= segLen; d += step)
                {
                    float t = d / segLen;
                    Vector2 sample = Vector2.Lerp(p0, p1, t);
                    SamplePoint(sample, i - 1, slice, sliceTime, hits);
                }
            }

            if (OnHitsResolved != null && hits.Count > 0)
            {
                OnHitsResolved(slice, hits);
            }
        }

        private void SamplePoint(Vector2 samplePos, int segmentIndex, SliceData slice, float sliceTime, List<HitEvent> hits)
        {
            for (int s = 0; s < _activeShapes.Count; s++)
            {
                QS_Shape shape = _activeShapes[s];
                if (shape == null || _alreadyHit.Contains(shape))
                {
                    continue;
                }

                Collider2D col = shape.GetComponent<Collider2D>();
                if (col == null)
                {
                    continue;
                }

                if (col.OverlapPoint(samplePos))
                {
                    var hit = new HitEvent(shape, slice, samplePos, sliceTime, segmentIndex);
                    _alreadyHit.Add(shape);
                    var flash = shape.GetComponent<QS_ShapeHitFlash>();
                    if (flash != null)
                    {
                        flash.Flash(samplePos);
                    }
                    OnHit?.Invoke(hit);
                    hits.Add(hit);
                }
            }
        }

        private void HandleSliceCommitted(SliceData slice)
        {
            ProcessSlice(slice, Time.time);
        }
    }
}
