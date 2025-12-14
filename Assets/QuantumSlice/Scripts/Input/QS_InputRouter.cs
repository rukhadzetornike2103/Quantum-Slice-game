using UnityEngine;
using UnityEngine.EventSystems;
using QuantumSlice.Core;

namespace QuantumSlice.Input
{
    public enum PointerEndReason
    {
        Completed,
        Cancelled,
        Lost
    }

    public struct PointerStartEvent
    {
        public Vector2 worldPosition;
        public Vector2 screenPosition;
        public int pointerId;
        public bool isOverUI;
        public float timestamp;
    }

    public struct PointerMoveEvent
    {
        public Vector2 worldPosition;
        public Vector2 screenPosition;
        public int pointerId;
        public float timestamp;
    }

    public struct PointerEndEvent
    {
        public Vector2 worldPosition;
        public Vector2 screenPosition;
        public int pointerId;
        public PointerEndReason endReason;
        public float timestamp;
    }

    public class QS_InputRouter : MonoBehaviour
    {
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private QS_PlayfieldConfig _playfieldConfig;
        [SerializeField] private float _moveEpsilon = 0.01f;

        public event System.Action<PointerStartEvent> OnPointerStart;
        public event System.Action<PointerMoveEvent> OnPointerMove;
        public event System.Action<PointerEndEvent> OnPointerEnd;

        private const float SpawnBuffer = 0.5f;

        private bool _hasActivePointer;
        private bool _activeIsTouch;
        private int _activePointerId;
        private Vector2 _activeWorldPos;
        private Vector2 _activeScreenPos;

        public bool HasActivePointer => _hasActivePointer;
        public Vector2 ActiveWorldPosition => _activeWorldPos;

        void Awake()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }
        }

        void OnValidate()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }
        }

        void Update()
        {
            bool handledTouch = HandleTouchInput();
            if (!handledTouch)
            {
                HandleMouseInput();
            }
        }

        private bool HandleTouchInput()
        {
            if (!_activeIsTouch && (!UnityEngine.Input.touchSupported || UnityEngine.Input.touchCount == 0))
            {
                return false;
            }

            bool hadTouches = UnityEngine.Input.touchCount > 0;

            if (!_hasActivePointer)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    Touch touch = UnityEngine.Input.GetTouch(i);
                    if (touch.phase != TouchPhase.Began)
                    {
                        continue;
                    }

                    if (IsTouchOverUI(touch.fingerId))
                    {
                        continue;
                    }

                    Vector2 worldPos = ScreenToWorldClamped(touch.position);
                    if (!IsWithinVerticalBand(worldPos))
                    {
                        continue;
                    }

                    StartPointer(touch.fingerId, touch.position, worldPos, true);
                    break;
                }

                return hadTouches || _hasActivePointer;
            }

            if (_activeIsTouch)
            {
                bool foundActive = false;
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    Touch touch = UnityEngine.Input.GetTouch(i);
                    if (touch.fingerId != _activePointerId)
                    {
                        continue;
                    }

                    foundActive = true;
                    switch (touch.phase)
                    {
                        case TouchPhase.Moved:
                        case TouchPhase.Stationary:
                            HandlePointerMove(touch.position);
                            break;
                        case TouchPhase.Ended:
                            HandlePointerEnd(touch.position, PointerEndReason.Completed);
                            break;
                        case TouchPhase.Canceled:
                            HandlePointerEnd(touch.position, PointerEndReason.Cancelled);
                            break;
                    }

                    break;
                }

                if (!foundActive)
                {
                    EmitPointerEnd(_activeWorldPos, _activeScreenPos, PointerEndReason.Lost);
                    ClearActivePointer();
                }

                return true;
            }

            return hadTouches;
        }

        private void HandleMouseInput()
        {
            if (_activeIsTouch)
            {
                return;
            }

            if (!_hasActivePointer)
            {
                if (!UnityEngine.Input.GetMouseButtonDown(0))
                {
                    return;
                }

                if (IsMouseOverUI())
                {
                    return;
                }

                Vector2 screenPos = UnityEngine.Input.mousePosition;
                Vector2 worldPos = ScreenToWorldClamped(screenPos);
                if (!IsWithinVerticalBand(worldPos))
                {
                    return;
                }

                StartPointer(0, screenPos, worldPos, false);
                return;
            }

            if (!UnityEngine.Input.GetMouseButton(0))
            {
                HandlePointerEnd(UnityEngine.Input.mousePosition, PointerEndReason.Completed);
                return;
            }

            HandlePointerMove(UnityEngine.Input.mousePosition);
        }

        private void StartPointer(int pointerId, Vector2 screenPos, Vector2 worldPos, bool isTouch)
        {
            _hasActivePointer = true;
            _activePointerId = pointerId;
            _activeIsTouch = isTouch;
            _activeWorldPos = worldPos;
            _activeScreenPos = screenPos;

            PointerStartEvent startEvent = new PointerStartEvent
            {
                worldPosition = worldPos,
                screenPosition = screenPos,
                pointerId = pointerId,
                isOverUI = false,
                timestamp = Time.time
            };

            OnPointerStart?.Invoke(startEvent);
        }

        private void HandlePointerMove(Vector2 screenPos)
        {
            if (!_hasActivePointer)
            {
                return;
            }

            Vector2 worldPos = ScreenToWorldClamped(screenPos);
            float sqrMag = (worldPos - _activeWorldPos).sqrMagnitude;
            if (sqrMag < _moveEpsilon * _moveEpsilon)
            {
                return;
            }

            _activeWorldPos = worldPos;
            _activeScreenPos = screenPos;

            PointerMoveEvent moveEvent = new PointerMoveEvent
            {
                worldPosition = worldPos,
                screenPosition = screenPos,
                pointerId = _activePointerId,
                timestamp = Time.time
            };

            OnPointerMove?.Invoke(moveEvent);
        }

        private void HandlePointerEnd(Vector2 screenPos, PointerEndReason reason)
        {
            if (!_hasActivePointer)
            {
                return;
            }

            Vector2 worldPos = ScreenToWorldClamped(screenPos);
            EmitPointerEnd(worldPos, screenPos, reason);
            ClearActivePointer();
        }

        private void EmitPointerEnd(Vector2 worldPos, Vector2 screenPos, PointerEndReason reason)
        {
            PointerEndEvent endEvent = new PointerEndEvent
            {
                worldPosition = worldPos,
                screenPosition = screenPos,
                pointerId = _activePointerId,
                endReason = reason,
                timestamp = Time.time
            };

            OnPointerEnd?.Invoke(endEvent);
        }

        private void ClearActivePointer()
        {
            _hasActivePointer = false;
            _activeIsTouch = false;
            _activePointerId = 0;
            _activeWorldPos = Vector2.zero;
            _activeScreenPos = Vector2.zero;
        }

        private Vector2 ScreenToWorldClamped(Vector2 screenPos)
        {
            if (_mainCamera == null)
            {
                return Vector2.zero;
            }

            Vector3 world = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
            float minX = _playfieldConfig != null ? _playfieldConfig.LeftLimitX : world.x;
            float maxX = _playfieldConfig != null ? _playfieldConfig.RightLimitX : world.x;
            float clampedX = Mathf.Clamp(world.x, minX, maxX);

            float minY = _playfieldConfig != null ? _playfieldConfig.DangerLineY : world.y;
            float maxY = _playfieldConfig != null ? _playfieldConfig.SpawnLineY : world.y;
            float clampedY = Mathf.Clamp(world.y, minY, maxY);

            return new Vector2(clampedX, clampedY);
        }

        private bool IsWithinVerticalBand(Vector2 worldPos)
        {
            if (_playfieldConfig == null)
            {
                return true;
            }

            float minY = _playfieldConfig.DangerLineY;
            float maxY = _playfieldConfig.SpawnLineY + SpawnBuffer;
            return worldPos.y >= minY && worldPos.y <= maxY;
        }

        private static bool IsMouseOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private static bool IsTouchOverUI(int fingerId)
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
        }
    }
}
