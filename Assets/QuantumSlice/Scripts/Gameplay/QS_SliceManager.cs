using System;
using System.Collections.Generic;
using UnityEngine;
using QuantumSlice.Input;

namespace QuantumSlice.Gameplay
{
    public class QS_SliceManager : MonoBehaviour
    {
        public event Action<SliceData> OnSliceCommitted;

        [Header("References")]
        [SerializeField] private QS_InputRouter inputRouter;
        [SerializeField] private QS_SliceLineController sliceLinePrefab;
        [SerializeField] private Transform sliceParent;

        [Header("Slice Buffer")]
        [SerializeField] private int maxStoredSlices = 4;
        [SerializeField] private bool logDebugSlices = false;

        private QS_SliceLineController _activeSlice;
        private readonly List<SliceData> _recentSlices = new List<SliceData>();

        public IReadOnlyList<SliceData> RecentSlices => _recentSlices;

        public SliceData GetLastSlice()
        {
            if (_recentSlices.Count == 0)
            {
                return null;
            }

            return _recentSlices[_recentSlices.Count - 1];
        }

        private void OnEnable()
        {
            if (inputRouter != null)
            {
                inputRouter.OnPointerStart += HandlePointerStart;
                inputRouter.OnPointerMove += HandlePointerMove;
                inputRouter.OnPointerEnd += HandlePointerEnd;
            }
        }

        private void OnDisable()
        {
            if (inputRouter != null)
            {
                inputRouter.OnPointerStart -= HandlePointerStart;
                inputRouter.OnPointerMove -= HandlePointerMove;
                inputRouter.OnPointerEnd -= HandlePointerEnd;
            }
        }

        private void HandlePointerStart(PointerStartEvent evt)
        {
            if (evt.isOverUI)
            {
                return;
            }

            if (_activeSlice != null)
            {
                Destroy(_activeSlice.gameObject);
                _activeSlice = null;
            }

            Transform parent = sliceParent != null ? sliceParent : transform;
            _activeSlice = Instantiate(sliceLinePrefab, parent);
            _activeSlice.BeginSlice(evt.worldPosition, evt.timestamp);
        }

        private void HandlePointerMove(PointerMoveEvent evt)
        {
            if (_activeSlice == null)
            {
                return;
            }

            _activeSlice.AddSample(evt.worldPosition, evt.timestamp);
        }

        private void HandlePointerEnd(PointerEndEvent evt)
        {
            if (_activeSlice == null)
            {
                return;
            }

            SliceData sliceData = _activeSlice.EndSlice(evt.worldPosition, evt.timestamp);

            if (sliceData != null && sliceData.isValid)
            {
                sliceData.pointerId = evt.pointerId;
                _recentSlices.Add(sliceData);

                if (_recentSlices.Count > maxStoredSlices)
                {
                    _recentSlices.RemoveAt(0);
                }

                OnSliceCommitted?.Invoke(sliceData);

                if (logDebugSlices)
                {
                    Debug.Log($"[QS_SliceManager] Recorded slice: samples={sliceData.samples.Count}, length={sliceData.totalLength:F2}, duration={sliceData.Duration:F2}");
                }
            }

            Destroy(_activeSlice.gameObject);
            _activeSlice = null;
        }
    }
}
