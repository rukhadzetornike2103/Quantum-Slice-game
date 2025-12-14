using System.Collections.Generic;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public class QS_Portal : MonoBehaviour
    {
        public enum PortalMode
        {
            Entrance,
            Exit
        }

        [Header("Identity & Linking")]
        [SerializeField] private PortalMode _mode = PortalMode.Entrance;
        [SerializeField] private string _portalId = string.Empty;
        [SerializeField] private QS_Portal _linkedPortal;

        [Header("Exit Behaviour")]
        [SerializeField] private Vector2 _exitOffsetLocal = new Vector2(0f, 0.25f);
        [SerializeField] private bool _orientToExitDirection = true;
        [SerializeField] private bool _preserveSpeedMagnitude = true;
        [SerializeField] private float _exitSpeedMultiplier = 1.05f;

        [Header("Local Safety Caps")]
        [SerializeField] private float _reentryCooldown = 0.05f;
        [SerializeField] private int _maxTeleportsPerShape = 8;

        [Header("Debug & Chain")]
        [SerializeField] private bool _debugLogTeleports = false;
        [SerializeField] private QS_PortalChainRuntime _chainRuntime;

        public PortalMode Mode => _mode;
        public QS_Portal LinkedPortal => _linkedPortal;
        public Vector2 ExitOffsetLocal => _exitOffsetLocal;

        // per-shape cooldown & cap tracking
        private readonly Dictionary<QS_Shape, float> _lastTeleportTime = new Dictionary<QS_Shape, float>();
        private readonly Dictionary<QS_Shape, int> _teleportsPerShape = new Dictionary<QS_Shape, int>();

        public void SetLinkedPortal(QS_Portal portal)
        {
            _linkedPortal = portal;
        }

        private void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnValidate()
        {
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_debugLogTeleports)
            {
                Debug.Log($"[QS_Portal] Trigger enter on '{name}' mode={_mode} with collider '{other.name}'");
            }

            // Only entrances actually teleport
            if (_mode != PortalMode.Entrance)
                return;

            if (_linkedPortal == null)
            {
                if (_debugLogTeleports)
                    Debug.LogWarning($"[QS_Portal] '{name}' has no linked portal set.");
                return;
            }

            var body = other.attachedRigidbody;
            if (body == null)
            {
                if (_debugLogTeleports)
                    Debug.Log($"[QS_Portal] '{name}' trigger with '{other.name}' but no Rigidbody2D.");
                return;
            }

            var shape = other.GetComponentInParent<QS_Shape>();
            if (shape == null)
            {
                if (_debugLogTeleports)
                    Debug.Log($"[QS_Portal] '{name}' trigger with '{other.name}' but no QS_Shape in parents.");
                return;
            }

            if (IsOnCooldown(shape))
            {
                if (_debugLogTeleports)
                    Debug.Log($"[QS_Portal] '{name}' teleport blocked by cooldown for shape '{shape.name}'.");
                return;
            }

            if (IsLocalCapReached(shape))
            {
                if (_debugLogTeleports)
                    Debug.Log($"[QS_Portal] '{name}' teleport blocked by local cap for shape '{shape.name}'.");
                return;
            }

            QS_PortalChainRuntime runtime = _chainRuntime != null ? _chainRuntime : QS_PortalChainRuntime.Instance;
            if (runtime != null)
            {
                const int sliceId = 0; // TODO: replace with real slice ID when hooked up from portal spawn
                if (!runtime.IsTeleportAllowed(shape, sliceId))
                {
                    if (_debugLogTeleports)
                        Debug.Log($"[QS_Portal] '{name}' teleport blocked by runtime caps for shape '{shape.name}'.");
                    return;
                }
            }

            TeleportShape(body, shape);
        }

        private void TeleportShape(Rigidbody2D body, QS_Shape shape)
        {
            Transform exitTransform = _linkedPortal.transform;

            // World-space target
            Vector2 destination = exitTransform.TransformPoint(_exitOffsetLocal);

            // Incoming velocity (may be 0 if motion is handled elsewhere)
            Vector2 velocityIn = body.linearVelocity;
            float incomingSpeed = velocityIn.magnitude;

            float targetSpeed = incomingSpeed;
            if (!_preserveSpeedMagnitude)
            {
                targetSpeed *= _exitSpeedMultiplier;
            }

            // Determine outgoing direction
            Vector2 dir;
            if (_orientToExitDirection)
            {
                dir = exitTransform.up;
            }
            else if (velocityIn.sqrMagnitude > Mathf.Epsilon)
            {
                dir = velocityIn.normalized;
            }
            else
            {
                dir = Vector2.down;
            }

            if (dir.sqrMagnitude <= Mathf.Epsilon)
            {
                dir = Vector2.down;
            }

            Vector2 finalVelocity = dir.normalized * targetSpeed;

            // HARD TELEPORT: update both Rigidbody position AND Transform position
            Teleport(body, destination);
            body.linearVelocity = finalVelocity;

            // Also force the QS_Shape root to this position so visuals match the RB
            if (shape != null)
            {
                shape.transform.position = destination;
            }

            TrackLocalTeleport(shape);

            if (_debugLogTeleports)
            {
                string shapeName = body.gameObject.name;
                string entranceName = name;
                string exitName = _linkedPortal != null ? _linkedPortal.name : "null";
                Debug.Log($"[QS_Portal] Teleported '{shapeName}' from '{entranceName}' to '{exitName}' at {destination} vIn={incomingSpeed:F2} vOut={finalVelocity.magnitude:F2}");
            }

            // Notify chain runtime (observer only)
            QS_PortalChainRuntime runtime = _chainRuntime != null ? _chainRuntime : QS_PortalChainRuntime.Instance;
            if (runtime != null && shape != null)
            {
                runtime.NotifyTeleport(shape);
            }
        }

        private bool IsOnCooldown(QS_Shape shape)
        {
            if (_reentryCooldown <= 0f)
                return false;

            if (_lastTeleportTime.TryGetValue(shape, out float lastTime))
            {
                if (Time.time - lastTime < _reentryCooldown)
                    return true;
            }

            return false;
        }

        private bool IsLocalCapReached(QS_Shape shape)
        {
            if (_maxTeleportsPerShape <= 0)
                return false;

            if (_teleportsPerShape.TryGetValue(shape, out int count))
            {
                return count >= _maxTeleportsPerShape;
            }

            return false;
        }

        private void TrackLocalTeleport(QS_Shape shape)
        {
            _lastTeleportTime[shape] = Time.time;

            if (_teleportsPerShape.TryGetValue(shape, out int count))
            {
                _teleportsPerShape[shape] = count + 1;
            }
            else
            {
                _teleportsPerShape[shape] = 1;
            }
        }

        private static void Teleport(Rigidbody2D body, Vector2 destination)
        {
            // Move the physics body AND its transform so any custom motion scripts see the new position
            body.position = destination;
            body.transform.position = destination;
        }
    }
}
