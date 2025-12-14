using UnityEngine;

namespace QuantumSlice.Gameplay
{
    public enum QSShapeType
    {
        Circle,
        Square,
        Triangle
    }

    [DisallowMultipleComponent]
    public class QS_Shape : MonoBehaviour
    {
        [Header("Shape Config")]
        [SerializeField] private QSShapeType shapeType = QSShapeType.Circle;
        [SerializeField] private int baseScore = 10;
        [SerializeField] private bool isThreat = true;
        [SerializeField] private Color baseColor = Color.cyan;
        private static QS_IntersectionSystem _cachedIntersectionSystem;
        [SerializeField] private bool _autoRegisterWithIntersection = true;

        private SpriteRenderer _spriteRenderer;
        private Collider2D _collider;
        private float? _cachedRadius;
        public int currentTeleportCount = 0;   // total teleports this run
        public int currentChainId = -1;        // id of current chain, -1 = none
        public int currentChainLength = 0;     // teleports in current chain
        public bool isInChain = false;         // true while chain is active
        public float lastTeleportTime = 0f;    // when the last teleport happened

        public QSShapeType ShapeType => shapeType;
        public int BaseScore => baseScore;
        public bool IsThreat => isThreat;
        public Color BaseColor => baseColor;
        public float ApproxRadius => _cachedRadius ?? (_cachedRadius = ComputeRadius()).Value;
        public int CurrentChainId => currentChainId;
        public int CurrentChainLength => currentChainLength;
        public int TotalTeleportsThisRun => currentTeleportCount;
        public bool IsInChain => isInChain;

        private void Awake()
        {
            CacheComponents();
            ApplyColor();
            ResetChainState();
        }

        private void OnValidate()
        {
            CacheComponents();
            ApplyColor();
            _cachedRadius = null;
        }

        public void OnSpawnFromPool()
        {
            // Hook for future pooling logic.
            ResetChainState();
        }

        public void OnDespawnToPool()
        {
            // Hook for future pooling logic.
            ResetChainState();
        }

        private void CacheComponents()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_collider == null)
            {
                _collider = GetComponent<Collider2D>();
            }
        }

        private void ApplyColor()
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = baseColor;
            }
        }

        private float ComputeRadius()
        {
            if (_collider == null)
            {
                return 0.6f;
            }

            Bounds b = _collider.bounds;
            float maxExtent = Mathf.Max(b.extents.x, b.extents.y);
            return maxExtent;
        }

        private static QS_IntersectionSystem GetIntersectionSystem()
        {
            if (_cachedIntersectionSystem == null)
            {
                _cachedIntersectionSystem = FindFirstObjectByType<QS_IntersectionSystem>();
            }
            return _cachedIntersectionSystem;
        }

        private void OnEnable()
        {
            if (!_autoRegisterWithIntersection)
                return;
            var system = GetIntersectionSystem();
            if (system != null)
            {
                system.RegisterShape(this);
            }
        }

        private void OnDisable()
        {
            if (!_autoRegisterWithIntersection)
                return;
            if (_cachedIntersectionSystem != null)
            {
                _cachedIntersectionSystem.UnregisterShape(this);
            }
        }

        public void ResetChainState()
        {
            currentTeleportCount = 0;
            currentChainId = -1;
            currentChainLength = 0;
            isInChain = false;
            lastTeleportTime = 0f;
        }

        public void BeginNewChain(int chainId, float timeNow)
        {
            currentChainId = chainId;
            currentChainLength = 0;
            isInChain = true;
            lastTeleportTime = timeNow;
        }

        public void RegisterChainTeleport(float timeNow)
        {
            currentTeleportCount++;
            currentChainLength++;
            lastTeleportTime = timeNow;
        }

        public void OnTeleportedInChain(float timeNow)
        {
            RegisterChainTeleport(timeNow);
        }

        public void EndChain()
        {
            isInChain = false;
        }
    }
}
