using UnityEngine;

namespace QuantumSlice.Core
{
    /// <summary>
    /// Single source of truth for Quantum Slice world geometry.
    /// All spawn/danger logic, lanes, and bounds MUST read values from here.
    /// Attach this to PlayAreaRoot in QS_Main.
    /// </summary>
    [ExecuteAlways]
    public class QS_PlayfieldConfig : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] Camera targetCamera;
        [SerializeField] float cameraOrthoSize = 5f;

        [Header("Horizontal Bounds")]
        [SerializeField] float leftLimitX = -3f;
        [SerializeField] float rightLimitX = 3f;

        [Header("Lanes (world X positions)")]
        [SerializeField] float[] laneX = { -2f, 0f, 2f };

        [Header("Vertical Lines")]
        [SerializeField] float topVisibleY = 5f;
        [SerializeField] float bottomVisibleY = -5f;
        [SerializeField] float spawnLineY = 7f;
        [SerializeField] float dangerLineY = -5f;
        [SerializeField] float killLineY = -6f;

        public float LeftLimitX => leftLimitX;
        public float RightLimitX => rightLimitX;
        public float[] LaneX => laneX;
        public float SpawnLineY => spawnLineY;
        public float DangerLineY => dangerLineY;
        public float KillLineY => killLineY;

        void OnValidate()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null &&
                !Mathf.Approximately(targetCamera.orthographicSize, cameraOrthoSize))
            {
                targetCamera.orthographicSize = cameraOrthoSize;
            }
        }

        void OnDrawGizmos()
        {
            // Vertical bounds
            Gizmos.color = new Color(0.2f, 0.2f, 1f, 0.5f);
            Gizmos.DrawLine(new Vector3(leftLimitX, topVisibleY, 0f),
                            new Vector3(leftLimitX, bottomVisibleY, 0f));
            Gizmos.DrawLine(new Vector3(rightLimitX, topVisibleY, 0f),
                            new Vector3(rightLimitX, bottomVisibleY, 0f));

            // Spawn line
            Gizmos.color = new Color(0f, 1f, 0f, 0.6f);
            Gizmos.DrawLine(new Vector3(leftLimitX, spawnLineY, 0f),
                            new Vector3(rightLimitX, spawnLineY, 0f));

            // Danger line
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.9f);
            Gizmos.DrawLine(new Vector3(leftLimitX, dangerLineY, 0f),
                            new Vector3(rightLimitX, dangerLineY, 0f));

            // Kill line
            Gizmos.color = new Color(1f, 0f, 0f, 0.6f);
            Gizmos.DrawLine(new Vector3(leftLimitX, killLineY, 0f),
                            new Vector3(rightLimitX, killLineY, 0f));

            // Lane markers
            Gizmos.color = new Color(0f, 1f, 1f, 0.7f);
            if (laneX != null)
            {
                foreach (float x in laneX)
                {
                    Gizmos.DrawLine(new Vector3(x, bottomVisibleY, 0f),
                                    new Vector3(x, topVisibleY, 0f));
                }
            }
        }
    }
}
