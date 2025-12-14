using System.Reflection;
using TMPro;
using UnityEngine;

namespace QuantumSlice.UI
{
    /// <summary>
    /// Dev-only overlay to surface runtime stats without opening inspectors.
    /// </summary>
    public class QS_DebugOverlay : MonoBehaviour
    {
        [Header("Overlay")]
        [SerializeField] private bool debugEnabled = false;
        [SerializeField] private bool toggleWithF1 = true;
        [SerializeField] private GameObject overlayRoot;

        [Header("Systems (optional)")]
        [SerializeField] private Object gameManager;
        [SerializeField] private Object scoreSystem;
        [SerializeField] private Object stabilitySystem;
        [SerializeField] private Object shapeSpawner;
        [SerializeField] private Object portalManager;
        [SerializeField] private Object difficultyDirector;

        [Header("UI Labels")]
        [SerializeField] private TMP_Text gameStateText;
        [SerializeField] private TMP_Text runTimeText;
        [SerializeField] private TMP_Text cycleIndexText;
        [SerializeField] private TMP_Text activeShapesText;
        [SerializeField] private TMP_Text pooledShapesText;
        [SerializeField] private TMP_Text activePortalsText;
        [SerializeField] private TMP_Text pooledPortalsText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text stabilityText;
        [SerializeField] private TMP_Text lastFailReasonText;

        private bool _visible;

        private void Awake()
        {
            if (overlayRoot == null)
            {
                overlayRoot = gameObject;
            }

            SetVisible(debugEnabled);
        }

        private void Update()
        {
#if UNITY_EDITOR
    if (toggleWithF1 && UnityEngine.Input.GetKeyDown(KeyCode.F1))
    {
        debugEnabled = !debugEnabled;
        SetVisible(debugEnabled);
    }
#endif

            if (!debugEnabled)
            {
                return;
            }

            Refresh();
        }

        private void SetVisible(bool visible)
        {
            _visible = visible;
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(visible);
            }
        }

        private void Refresh()
        {
            SetText(gameStateText, GetFirstValue(gameManager, "GameState", "CurrentState", "State"));
            SetText(runTimeText, FormatFloat(GetFirstValue(gameManager, "RunTime", "RunTimeSeconds", "ElapsedTimeSeconds")));
            SetText(cycleIndexText, GetFirstValue(gameManager, "CycleIndex", "CurrentCycleIndex", "cycleIndex", defaultValue: "N/A"));

            SetText(activeShapesText, GetFirstValue(shapeSpawner, "ActiveCount", "ActiveShapes", "activeShapes", defaultValue: "N/A"));
            SetText(pooledShapesText, GetFirstValue(shapeSpawner, "PooledCount", "PooledShapes", "pooledShapes", defaultValue: "N/A"));

            SetText(activePortalsText, GetFirstValue(portalManager, "ActivePortals", "ActiveCount", defaultValue: "N/A"));
            SetText(pooledPortalsText, GetFirstValue(portalManager, "PooledPortals", "PooledCount", defaultValue: "N/A"));

            SetText(scoreText, GetFirstValue(scoreSystem, "Score", "TotalScore", "score", defaultValue: "N/A"));
            SetText(comboText, GetFirstValue(scoreSystem, "Combo", "combo", defaultValue: "N/A"));
            SetText(stabilityText, GetFirstValue(stabilitySystem, "Stability", "CurrentStability", defaultValue: "N/A"));
            SetText(lastFailReasonText, GetFirstValue(stabilitySystem, "LastFailReason", "FailReason", defaultValue: "N/A"));
        }

        private static void SetText(TMP_Text label, string value)
        {
            if (label != null)
            {
                label.text = value ?? "N/A";
            }
        }

        private static string FormatFloat(string value)
        {
            if (float.TryParse(value, out float f))
            {
                return f.ToString("F2");
            }
            return value;
        }

        private static string GetFirstValue(Object target, string nameA, string nameB, string nameC = null, string defaultValue = "N/A")
        {
            string val = GetMemberValue(target, nameA);
            if (string.IsNullOrEmpty(val) && !string.IsNullOrEmpty(nameB))
            {
                val = GetMemberValue(target, nameB);
            }
            if (string.IsNullOrEmpty(val) && !string.IsNullOrEmpty(nameC))
            {
                val = GetMemberValue(target, nameC);
            }

            return string.IsNullOrEmpty(val) ? defaultValue : val;
        }

        private static string GetMemberValue(Object target, string memberName)
        {
            if (target == null || string.IsNullOrEmpty(memberName))
            {
                return null;
            }

            var type = target.GetType();

            var prop = type.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.GetIndexParameters().Length == 0)
            {
                var value = prop.GetValue(target, null);
                return value?.ToString();
            }

            var field = type.GetField(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                var value = field.GetValue(target);
                return value?.ToString();
            }

            return null;
        }
    }
}
