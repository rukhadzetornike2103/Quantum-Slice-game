using System.Collections.Generic;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    [RequireComponent(typeof(LineRenderer))]
    public class QS_SliceLineController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LineRenderer lineRenderer;

        [Header("Debug")]
        [SerializeField] private bool drawOnAwake = false;
        [SerializeField] private Vector3 debugStart = new Vector3(0f, -3f, 0f);
        [SerializeField] private Vector3 debugEnd = new Vector3(0f, 3f, 0f);

        [Header("Slice Sampling")]
        [SerializeField] private float minSampleDistance = 0.12f;
        [SerializeField] private int maxSamples = 128;
        [SerializeField] private float minSliceLength = 0.5f;

        public bool HasLine { get; private set; }
        public bool IsActive => _isActive;
        public int SampleCount => _samples.Count;

        private const int MinPositions = 2;

        private readonly List<SliceSample> _samples = new List<SliceSample>();
        private float _totalLength;
        private Vector2 _boundsMin;
        private Vector2 _boundsMax;
        private float _startTime;
        private float _endTime;
        private bool _isActive;

        private void Awake()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }

            if (lineRenderer != null && lineRenderer.positionCount < MinPositions)
            {
                lineRenderer.positionCount = MinPositions;
            }

            if (!drawOnAwake)
            {
                Clear();
            }
        }

        private void Start()
        {
            if (drawOnAwake)
            {
                SetEndpoints(debugStart, debugEnd);
            }
        }

        /// <summary>
        /// Draw a straight line between two world-space points.
        /// </summary>
        public void SetEndpoints(Vector3 start, Vector3 end)
        {
            if (lineRenderer == null) return;

            lineRenderer.positionCount = MinPositions;
            lineRenderer.SetPosition(0, start);
            lineRenderer.SetPosition(1, end);
            lineRenderer.enabled = true;

            HasLine = true;
        }

        /// <summary>
        /// Hide the line (used when no slice is active).
        /// </summary>
        public void Clear()
        {
            if (lineRenderer == null) return;

            lineRenderer.enabled = false;
            HasLine = false;

            _samples.Clear();
            _isActive = false;
            _totalLength = 0f;
            _boundsMin = Vector2.zero;
            _boundsMax = Vector2.zero;
            _startTime = 0f;
            _endTime = 0f;
        }

        public void BeginSlice(Vector2 startPos, float time)
        {
            _samples.Clear();
            _totalLength = 0f;
            _startTime = time;
            _endTime = time;
            _boundsMin = startPos;
            _boundsMax = startPos;
            _isActive = true;

            AppendSample(startPos, time);
            UpdateLineRenderer();
            EnableLineRenderer();
        }

        public void AddSample(Vector2 newPos, float time)
        {
            if (!_isActive)
            {
                return;
            }

            if (_samples.Count >= maxSamples)
            {
                return;
            }

            if (_samples.Count > 0)
            {
                float dist = Vector2.Distance(_samples[_samples.Count - 1].worldPos, newPos);
                if (dist < minSampleDistance)
                {
                    return;
                }

                _totalLength += dist;
            }

            AppendSample(newPos, time);
            UpdateLineRenderer();
        }

        public SliceData EndSlice(Vector2 endPos, float time)
        {
            if (!_isActive)
            {
                return null;
            }

            if (_samples.Count > 0 && _samples.Count < maxSamples)
            {
                float dist = Vector2.Distance(_samples[_samples.Count - 1].worldPos, endPos);
                if (dist >= minSampleDistance)
                {
                    _totalLength += dist;
                    AppendSample(endPos, time);
                }
            }

            _endTime = time;

            SliceData data = new SliceData
            {
                samples = new List<SliceSample>(_samples),
                startTime = _startTime,
                endTime = _endTime,
                totalLength = _totalLength,
                boundsMin = _boundsMin,
                boundsMax = _boundsMax,
                pointerId = 0
            };

            data.isValid = data.samples.Count >= 2 && data.totalLength >= minSliceLength;

            _isActive = false;

            return data;
        }

        private void AppendSample(Vector2 pos, float time)
        {
            SliceSample sample = new SliceSample
            {
                worldPos = pos,
                time = time,
                velocity = Vector2.zero
            };

            _samples.Add(sample);
            _boundsMin = Vector2.Min(_boundsMin, pos);
            _boundsMax = Vector2.Max(_boundsMax, pos);
            _endTime = time;
        }

        private void UpdateLineRenderer()
        {
            if (lineRenderer == null)
            {
                return;
            }

            int count = _samples.Count;
            if (count == 0)
            {
                lineRenderer.enabled = false;
                HasLine = false;
                return;
            }

            lineRenderer.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = _samples[i].worldPos;
                lineRenderer.SetPosition(i, new Vector3(pos.x, pos.y, 0f));
            }

            lineRenderer.enabled = true;
            HasLine = true;
        }

        private void EnableLineRenderer()
        {
            if (lineRenderer == null)
            {
                return;
            }

            lineRenderer.enabled = true;
            HasLine = true;
        }
    }
}
