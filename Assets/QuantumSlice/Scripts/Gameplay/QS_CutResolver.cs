using System;
using System.Collections.Generic;
using UnityEngine;
using QuantumSlice.Gameplay.Scoring;

namespace QuantumSlice.Gameplay
{
    /// <summary>
    /// Listens to hit resolution and converts them into CutEvents with normalized energy.
    /// </summary>
    public sealed class QS_CutResolver : MonoBehaviour
    {
        [SerializeField] private QS_IntersectionSystem intersectionSystem;
        [SerializeField] private QS_ScoreSystem _scoreSystem;

        [Header("Thresholds")]
        [SerializeField] private float minSliceLength = 0.8f;
        [SerializeField] private float maxSliceLength = 3.5f;
        [SerializeField] private float minSliceSpeed = 2.5f;
        [SerializeField] private float maxSliceSpeed = 6.0f;

        [Header("Energy Weights")]
        [SerializeField] private float lengthWeight = 0.3f;
        [SerializeField] private float speedWeight = 0.3f;
        [SerializeField] private float centerWeight = 0.2f;
        [SerializeField] private float angleWeight = 0.2f;

        [Header("Debug")]
        [SerializeField] private bool logCuts = false;
        [SerializeField] private bool drawGizmos = true;

        public event Action<SliceData, IReadOnlyList<CutEvent>> OnCutsResolved;

        private readonly List<CutEvent> _cutBuffer = new List<CutEvent>(16);
        private readonly List<CutEvent> _lastFrameCuts = new List<CutEvent>(16);

        private void Awake()
        {
            BindScoreSystem();
        }

        private void OnEnable()
        {
            if (intersectionSystem != null)
            {
                intersectionSystem.OnHitsResolved += HandleHitsResolved;
            }
            else
            {
                intersectionSystem = FindFirstObjectByType<QS_IntersectionSystem>();
                if (intersectionSystem != null)
                {
                    intersectionSystem.OnHitsResolved += HandleHitsResolved;
                }
            }
        }

        private void OnDisable()
        {
            if (intersectionSystem != null)
            {
                intersectionSystem.OnHitsResolved -= HandleHitsResolved;
            }
        }

        private void HandleHitsResolved(SliceData slice, IReadOnlyList<HitEvent> hits)
        {
            BindScoreSystem();

            if (logCuts)
            {
                Debug.Log($"[QS_CutResolver] HandleHitsResolved called, hits={hits.Count}");
            }

            _cutBuffer.Clear();

            if (slice == null || !IsSliceValid(slice))
            {
                return;
            }

            float length = GetSliceLength(slice);
            float duration = Mathf.Max(GetSliceDuration(slice), 0.0001f);
            float avgSpeed = length / duration;

            if (length < minSliceLength || avgSpeed < minSliceSpeed || hits == null || hits.Count == 0)
            {
                return;
            }

            for (int i = 0; i < hits.Count; i++)
            {
                HitEvent hit = hits[i];
                if (hit.hitShape == null)
                {
                    continue;
                }

                Vector2 impactPoint = hit.impactPoint;
                QS_Shape shape = hit.hitShape;
                QS_ShapeMotion motion = shape.GetComponent<QS_ShapeMotion>();
                if (motion == null)
                {
                    continue;
                }

                float centerOffset = Vector2.Distance(shape.transform.position, impactPoint);
                float radius = shape.ApproxRadius;
                if (radius <= Mathf.Epsilon)
                {
                    radius = 1f;
                }

                float centerFactor = 1f - Mathf.Clamp01(centerOffset / radius);
                Vector2 sliceDir = GetSliceDirection(slice, hit);

                float angleFactor = ComputeAngleFactor(sliceDir);
                float fL = Normalize(length, minSliceLength, maxSliceLength);
                float fS = Normalize(avgSpeed, minSliceSpeed, maxSliceSpeed);
                float fC = centerFactor;
                float fA = angleFactor;

                float energy = Mathf.Clamp01(
                    lengthWeight * fL +
                    speedWeight * fS +
                    centerWeight * fC +
                    angleWeight * fA);

                if (energy <= 0f)
                {
                    continue;
                }

                CutQuality quality = MapQuality(energy);

                var cut = new CutEvent(
                    shape,
                    motion,
                    slice,
                    impactPoint,
                    sliceDir,
                    length,
                    duration,
                    avgSpeed,
                    centerOffset,
                    energy,
                    quality);

                _cutBuffer.Add(cut);

                if (logCuts)
                {
                    Debug.Log($"[QS_CutResolver] Cut: {shape.name} energy={energy:F2} quality={quality} len={length:F2} speed={avgSpeed:F2}");
                }

                motion.KillFromHit(_scoreSystem, false, 0, 1f);
            }

            _lastFrameCuts.Clear();
            _lastFrameCuts.AddRange(_cutBuffer);

            if (_cutBuffer.Count > 0)
            {
                OnCutsResolved?.Invoke(slice, _cutBuffer);
            }
        }

        private static float Normalize(float value, float min, float max)
        {
            if (Mathf.Approximately(min, max))
            {
                return 0f;
            }
            return Mathf.Clamp01((value - min) / (max - min));
        }

        private static float GetSliceLength(SliceData slice)
        {
            if (slice == null)
            {
                return 0f;
            }

            // Prefer stored totalLength if present; otherwise compute.
            if (slice.totalLength > 0f)
            {
                return slice.totalLength;
            }

            float total = 0f;
            var samples = slice.samples;
            if (samples != null && samples.Count > 1)
            {
                for (int i = 1; i < samples.Count; i++)
                {
                    total += Vector2.Distance(samples[i - 1].worldPos, samples[i].worldPos);
                }
            }
            return total;
        }

        private static float GetSliceDuration(SliceData slice)
        {
            return slice?.Duration ?? 0f;
        }

        private static bool IsSliceValid(SliceData slice)
        {
            if (slice == null)
            {
                return false;
            }

            // Use isValid flag if present; otherwise consider non-null slices valid.
            return slice.isValid || slice.samples != null;
        }

        private static Vector2 GetSliceDirection(SliceData slice, HitEvent hit)
        {
            var samples = slice?.samples;
            if (samples == null || samples.Count < 2)
            {
                return Vector2.zero;
            }

            int segIndex = Mathf.Clamp(hit.segmentIndex, 0, samples.Count - 2);
            Vector2 pPrev = samples[Mathf.Max(0, segIndex)].worldPos;
            Vector2 pNext = samples[Mathf.Min(samples.Count - 1, segIndex + 1)].worldPos;

            Vector2 dir = pNext - pPrev;
            if (dir.sqrMagnitude <= Mathf.Epsilon && samples.Count > 2)
            {
                // Fallback to neighbor segment if degenerate
                int alt = Mathf.Clamp(segIndex + 1, 0, samples.Count - 2);
                dir = samples[alt + 1].worldPos - samples[alt].worldPos;
            }

            return dir.sqrMagnitude > Mathf.Epsilon ? dir.normalized : Vector2.zero;
        }

        private static float ComputeAngleFactor(Vector2 sliceDir)
        {
            if (sliceDir == Vector2.zero)
            {
                return 0f;
            }

            float angleRad = Mathf.Deg2Rad * Vector2.SignedAngle(sliceDir, Vector2.down);
            return Mathf.Abs(Mathf.Sin(angleRad));
        }

        private static CutQuality MapQuality(float energy)
        {
            if (energy >= 0.9f)
            {
                return CutQuality.Perfect;
            }
            if (energy >= 0.7f)
            {
                return CutQuality.Strong;
            }
            if (energy >= 0.35f)
            {
                return CutQuality.Normal;
            }
            return CutQuality.Weak;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos || _lastFrameCuts == null)
            {
                return;
            }

            foreach (var cut in _lastFrameCuts)
            {
                float len = Mathf.Lerp(0.1f, 0.6f, Mathf.Clamp01(cut.Energy));
                Vector3 from = new Vector3(cut.ImpactPoint.x, cut.ImpactPoint.y, 0f);
                Vector3 to = from + new Vector3(cut.SliceDirection.x, cut.SliceDirection.y, 0f) * len;

                Gizmos.color = Color.Lerp(Color.red, Color.green, Mathf.Clamp01(cut.Energy));
                Gizmos.DrawLine(from, to);
                Gizmos.DrawSphere(from, 0.05f);
            }
        }

        private void BindScoreSystem()
        {
            if (_scoreSystem != null)
            {
                return;
            }

            _scoreSystem = QS_ScoreSystem.Instance != null ? QS_ScoreSystem.Instance : FindFirstObjectByType<QS_ScoreSystem>();
        }
    }
}
