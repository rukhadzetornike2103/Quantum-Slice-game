using System;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    public class QS_PortalChainRuntime : MonoBehaviour
    {
        [Header("Portal Chain Config")]
        [SerializeField] private QS_PortalChainRules _rules = new QS_PortalChainRules();
        [SerializeField] private float _globalCooldownSeconds = 1.0f;

        [Header("Debug")]
        [SerializeField] private bool _debugShowChainInfo = false;
        [SerializeField] private bool _useHighShapeCap = false;

        private int _nextChainId = 0;
        private int _totalTeleportsThisRun = 0;
        private int _bestChainLengthThisRun = 0;
        private int _resolvedChainCount = 0;
        private float _sumResolvedChainLengths = 0f;
        private readonly System.Collections.Generic.Dictionary<int, int> _teleportsPerSlice = new System.Collections.Generic.Dictionary<int, int>();
        private float _globalCooldownEndTime = 0f;
        private QS_Shape _lastTeleportedShape;

        public static QS_PortalChainRuntime Instance { get; private set; }

        public event Action<QS_Shape, int> OnChainTeleport; // shape, chainLength
        public event Action<QS_Shape, int, float> OnChainResolved; // shape, chainLength, multiplier

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool IsTeleportAllowed(QS_Shape shape, int sliceId)
        {
            if (shape == null || _rules == null)
            {
                return true;
            }

            float now = Time.time;
            if (now < _globalCooldownEndTime)
            {
                return false;
            }

            // Run cap
            if (_rules.maxTeleportsPerRun > 0 && (_totalTeleportsThisRun + 1) > _rules.maxTeleportsPerRun)
            {
                _globalCooldownEndTime = now + _globalCooldownSeconds;
                return false;
            }

            // Per-shape cap (low/high band stub)
            int shapeCap = _useHighShapeCap ? _rules.maxTeleportsPerShapeHigh : _rules.maxTeleportsPerShapeBase;
            if (shapeCap > 0 && shape.currentTeleportCount >= shapeCap)
            {
                return false;
            }

            // Per-slice cap
            int sliceCount = 0;
            _teleportsPerSlice.TryGetValue(sliceId, out sliceCount);
            if (_rules.maxTeleportsPerSlice > 0 && (sliceCount + 1) > _rules.maxTeleportsPerSlice)
            {
                return false;
            }

            return true;
        }

        public void NotifyTeleport(QS_Shape shape)
        {
            NotifyTeleport(shape, 0);
        }

        public void NotifyTeleport(QS_Shape shape, int sliceId)
        {
            if (shape == null || _rules == null)
            {
                return;
            }

            float now = Time.time;

            if (!shape.isInChain)
            {
                shape.BeginNewChain(_nextChainId++, now);
            }

            shape.OnTeleportedInChain(now);
            _totalTeleportsThisRun++;

            _teleportsPerSlice[sliceId] = _teleportsPerSlice.TryGetValue(sliceId, out int count) ? count + 1 : 1;

            _lastTeleportedShape = shape;

            if (shape.currentChainLength > _bestChainLengthThisRun)
            {
                _bestChainLengthThisRun = shape.currentChainLength;
            }

            OnChainTeleport?.Invoke(shape, shape.currentChainLength);
        }

        public void NotifyShapeResolved(QS_Shape shape)
        {
            if (shape == null)
            {
                return;
            }

            if (!shape.isInChain || shape.currentChainLength <= 0)
            {
                shape.ResetChainState();
                return;
            }

            int length = shape.currentChainLength;
            float multiplier = GetChainMultiplier(length);

            _resolvedChainCount++;
            _sumResolvedChainLengths += length;

            if (length > _bestChainLengthThisRun)
            {
                _bestChainLengthThisRun = length;
            }

            OnChainResolved?.Invoke(shape, length, multiplier);

            shape.EndChain();
        }

        public float GetChainMultiplier(int length)
        {
            if (_rules == null || _rules.chainBonusCurve == null || _rules.chainBonusCurve.Length == 0)
            {
                return 1f;
            }

            if (length < 0)
            {
                length = 0;
            }

            if (length < _rules.chainBonusCurve.Length)
            {
                return _rules.chainBonusCurve[length];
            }

            return _rules.chainBonusCurve[_rules.chainBonusCurve.Length - 1];
        }

        public int TotalTeleportsThisRun => _totalTeleportsThisRun;
        public int BestChainLengthThisRun => _bestChainLengthThisRun;
        public float AverageResolvedChainLength => _resolvedChainCount > 0 ? _sumResolvedChainLengths / _resolvedChainCount : 0f;

        private void OnGUI()
        {
            if (!_debugShowChainInfo)
            {
                return;
            }

            const float width = 420f;
            float y = 10f;

            GUI.Label(new Rect(10f, y, width, 20f),
                $"Teleports this run: {_totalTeleportsThisRun} | Best chain: {_bestChainLengthThisRun}");
            y += 20f;

            if (_lastTeleportedShape != null)
            {
                GUI.Label(new Rect(10f, y, width, 20f),
                    $"Last chain: shape={_lastTeleportedShape.name}, length={_lastTeleportedShape.currentChainLength}");
                y += 20f;
            }
        }
    }
}
