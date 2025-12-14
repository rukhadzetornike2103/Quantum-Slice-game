#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using QuantumSlice.Core;
using QuantumSlice.UI;
using QuantumSlice.Gameplay;
using QuantumSlice.Input;

namespace QuantumSlice.Editor
{
    public static class QS_SceneWiringAuditor
    {
        private const string BootstrapScenePath = "Assets/_Project/Scenes/QS_Bootstrap.unity";
        private const string MenuScenePath = "Assets/_Project/Scenes/QS_Menu.unity";
        private const string MainScenePath = "Assets/_Project/Scenes/QS_Main.unity";
        private const string ReportFolder = "Assets/Guideline_Context/Reports";

        [MenuItem("Tools/QS/Validate Scenes", priority = 1)]
        public static void ValidateScenes()
        {
            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
            var report = new StringBuilder();

            try
            {
                AppendLine(report, "# Quantum Slice Scene Wiring Audit");
                AppendLine(report, $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                AppendLine(report, string.Empty);

                AuditScene(BootstrapScenePath, report, AuditBootstrapScene);
                AuditScene(MenuScenePath, report, AuditMenuScene);
                AuditScene(MainScenePath, report, AuditMainScene);

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                if (!Directory.Exists(ReportFolder))
                {
                    Directory.CreateDirectory(ReportFolder);
                }

                string reportPath = Path.Combine(ReportFolder, $"wiring_report_{timestamp}.md");
                File.WriteAllText(reportPath, report.ToString());
                Debug.Log($"[QS_SceneWiringAuditor] Wiring report saved to: {reportPath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[QS_SceneWiringAuditor] Error while validating scenes: {ex}");
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            }
        }

        private static void AuditScene(string scenePath, StringBuilder report, Action<Scene, StringBuilder> auditAction)
        {
            if (!File.Exists(scenePath))
            {
                AppendLine(report, $"## {scenePath}");
                AppendLine(report, "❌ Scene file not found.");
                AppendLine(report, string.Empty);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            auditAction(scene, report);
            AppendLine(report, string.Empty);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static void AuditBootstrapScene(Scene scene, StringBuilder report)
        {
            AppendLine(report, $"## {scene.name}");
            ReportSceneOverview(scene, report);

            var root = FindRoot(scene, "BootstrapRoot");
            AppendCheck(report, root != null,
                "QS_Bootstrap: BootstrapRoot found",
                "QS_Bootstrap: BootstrapRoot missing");

            var bootstrap = root != null ? root.GetComponent<QS_Bootstrap>() : null;
            if (bootstrap == null)
            {
                AppendLine(report, "❌ QS_Bootstrap component missing on BootstrapRoot");
            }
            else
            {
                string menuName = GetSerializedString(bootstrap, "menuSceneName");
                bool menuOk = menuName == "QS_Menu";
                AppendCheck(report, menuOk,
                    $"QS_Bootstrap menuSceneName=\"{menuName}\"",
                    $"QS_Bootstrap menuSceneName is \"{menuName}\" (expected \"QS_Menu\")");
            }

            ReportMissingScripts(scene, report);
        }

        private static void AuditMenuScene(Scene scene, StringBuilder report)
        {
            AppendLine(report, $"## {scene.name}");
            ReportSceneOverview(scene, report);

            var root = FindRoot(scene, "QuantumSliceRoot_Menu");
            AppendCheck(report, root != null,
                "QS_Menu: QuantumSliceRoot_Menu found",
                "QS_Menu: QuantumSliceRoot_Menu missing");

            var uiRoot = root != null ? FindChild(root.transform, "UIRoot") : null;
            bool uiRootOk = uiRoot != null && uiRoot.GetComponentInChildren<Canvas>() != null;
            AppendCheck(report, uiRootOk,
                "QS_Menu: UIRoot with Canvas found",
                "QS_Menu: UIRoot/Canvas missing");

            bool menuControllerOk = FindComponentInScene<QS_MenuController>(scene) != null;
            AppendCheck(report, menuControllerOk,
                "QS_Menu: QS_MenuController present",
                "QS_Menu: QS_MenuController missing");

            bool eventSystemOk = FindComponentInScene<EventSystem>(scene) != null;
            AppendCheck(report, eventSystemOk,
                "QS_Menu: EventSystem present",
                "QS_Menu: EventSystem missing (UI input will fail)");

            ReportButtonsWithoutOnClick(scene, report, "QS_Menu");
            ReportMissingScripts(scene, report);
        }

        private static void AuditMainScene(Scene scene, StringBuilder report)
        {
            AppendLine(report, $"## {scene.name}");
            ReportSceneOverview(scene, report);

            var qsRoot = FindRoot(scene, "QuantumSliceRoot");
            AppendCheck(report, qsRoot != null,
                "QS_Main: QuantumSliceRoot found",
                "QS_Main: QuantumSliceRoot missing");

            var worldRoot = qsRoot != null ? FindChild(qsRoot.transform, "WorldRoot") : null;
            AppendCheck(report, worldRoot != null,
                "QS_Main: WorldRoot found",
                "QS_Main: WorldRoot missing");

            var uiRoot = qsRoot != null ? FindChild(qsRoot.transform, "UIRoot") : null;
            AppendCheck(report, uiRoot != null,
                "QS_Main: UIRoot found",
                "QS_Main: UIRoot missing");

            var mainCanvas = uiRoot != null ? FindChild(uiRoot.transform, "QS_MainCanvas") : null;
            bool canvasOk = mainCanvas != null && mainCanvas.GetComponent<CanvasScaler>() != null;
            AppendCheck(report, canvasOk,
                "QS_Main: QS_MainCanvas with CanvasScaler found",
                "QS_Main: QS_MainCanvas/CanvasScaler missing");

            var playAreaRoot = worldRoot != null ? FindChild(worldRoot.transform, "PlayAreaRoot") : null;
            bool playfieldOk = playAreaRoot != null && playAreaRoot.GetComponent<QS_PlayfieldConfig>() != null;
            AppendCheck(report, playfieldOk,
                "QS_Main: PlayAreaRoot with QS_PlayfieldConfig found",
                "QS_Main: PlayAreaRoot/QS_PlayfieldConfig missing");

            var slicingRoot = worldRoot != null ? FindChild(worldRoot.transform, "SlicingRoot") : null;
            bool sliceManagerOk = slicingRoot != null && slicingRoot.GetComponent<QS_SliceManager>() != null;
            AppendCheck(report, sliceManagerOk,
                "QS_Main: SlicingRoot with QS_SliceManager found",
                "QS_Main: SlicingRoot/QS_SliceManager missing");

            var interactionRoot = worldRoot != null ? FindChild(worldRoot.transform, "InteractionRoot") : null;
            bool intersectionOk = HasComponentByName(interactionRoot != null ? interactionRoot.gameObject : null, "QS_IntersectionSystem");
            if (interactionRoot == null)
            {
                AppendLine(report, "❌ QS_Main: InteractionRoot missing");
            }
            else
            {
                AppendCheck(report, intersectionOk,
                    "QS_Main: InteractionRoot with QS_IntersectionSystem found",
                    "QS_Main: InteractionRoot present but QS_IntersectionSystem missing");
            }

            bool spawnerOk = HasComponentInSceneByName(scene, "QS_ShapeSpawner");
            AppendCheck(report, spawnerOk,
                "QS_Main: QS_ShapeSpawner present",
                "QS_Main: QS_ShapeSpawner missing");

            bool inputRouterOk = HasComponentInSceneByName(scene, nameof(QS_InputRouter));
            AppendCheck(report, inputRouterOk,
                "QS_Main: QS_InputRouter present",
                "QS_Main: QS_InputRouter missing (touch/mouse input will not route)");

            bool portalSpawnerOk = HasComponentInSceneByName(scene, "QS_PortalSpawner");
            AppendCheck(report, portalSpawnerOk,
                "QS_Main: QS_PortalSpawner present",
                "QS_Main: QS_PortalSpawner missing");

            bool eventSystemOk = FindComponentInScene<EventSystem>(scene) != null;
            AppendCheck(report, eventSystemOk,
                "QS_Main: EventSystem present",
                "QS_Main: EventSystem missing (UI input will fail)");

            ReportButtonsWithoutOnClick(scene, report, "QS_Main");
            ReportMissingScripts(scene, report);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            return scene.GetRootGameObjects().FirstOrDefault(go => go.name == name);
        }

        private static Transform FindChild(Transform parent, string name)
        {
            if (parent == null) return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name)
                {
                    return child;
                }

                var found = FindChild(child, name);
                if (found != null) return found;
            }

            return null;
        }

        private static T FindComponentInScene<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<T>(true))
                .FirstOrDefault();
        }

        private static bool HasComponentByName(GameObject go, string typeName)
        {
            if (go == null) return false;
            var components = go.GetComponents<Component>();
            return components.Any(c => c != null && c.GetType().Name == typeName);
        }

        private static bool HasComponentInSceneByName(Scene scene, string typeName)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (HasComponentRecursiveByName(root.transform, typeName))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasComponentRecursiveByName(Transform t, string typeName)
        {
            if (HasComponentByName(t.gameObject, typeName))
            {
                return true;
            }

            for (int i = 0; i < t.childCount; i++)
            {
                if (HasComponentRecursiveByName(t.GetChild(i), typeName))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetSerializedString(UnityEngine.Object obj, string propertyName)
        {
            var so = new SerializedObject(obj);
            var prop = so.FindProperty(propertyName);
            return prop != null ? prop.stringValue : string.Empty;
        }

        private static void ReportSceneOverview(Scene scene, StringBuilder report)
        {
            var roots = scene.GetRootGameObjects();
            int rootCount = roots.Length;
            int gameObjectCount = 0;
            int missingScriptCount = 0;

            foreach (var root in roots)
            {
                Traverse(root.transform, _ => gameObjectCount++);
                missingScriptCount += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            }

            AppendLine(report, $"- Roots: {rootCount} ({string.Join(", ", roots.Select(r => r.name))})");
            AppendLine(report, $"- Total GameObjects: {gameObjectCount}");
            AppendLine(report, $"- Missing Scripts: {missingScriptCount}");
        }

        private static void ReportMissingScripts(Scene scene, StringBuilder report)
        {
            var entries = new List<string>();
            foreach (var root in scene.GetRootGameObjects())
            {
                CollectMissingScripts(root.transform, entries);
            }

            if (entries.Count == 0)
            {
                AppendLine(report, "✓ Missing Scripts: none");
            }
            else
            {
                AppendLine(report, $"❌ Missing Scripts ({entries.Count}):");
                foreach (var entry in entries)
                {
                    AppendLine(report, $"  - {entry}");
                }
            }
        }

        private static void CollectMissingScripts(Transform t, List<string> entries)
        {
            var components = t.GetComponents<Component>();
            foreach (var c in components)
            {
                if (c == null)
                {
                    entries.Add(GetTransformPath(t));
                }
            }

            for (int i = 0; i < t.childCount; i++)
            {
                CollectMissingScripts(t.GetChild(i), entries);
            }
        }

        private static void ReportButtonsWithoutOnClick(Scene scene, StringBuilder report, string contextLabel)
        {
            var buttons = scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Button>(true))
                .ToList();

            if (buttons.Count == 0)
            {
                AppendLine(report, $"{contextLabel}: No Buttons found");
                return;
            }

            var missing = buttons.Where(b => b.onClick.GetPersistentEventCount() == 0).ToList();
            AppendLine(report, $"{contextLabel}: Buttons total={buttons.Count}, without onClick={missing.Count}");
            foreach (var b in missing)
            {
                AppendLine(report, $"  - Button without onClick: {GetTransformPath(b.transform)}");
            }
        }

        private static void Traverse(Transform t, Action<Transform> action)
        {
            action?.Invoke(t);
            for (int i = 0; i < t.childCount; i++)
            {
                Traverse(t.GetChild(i), action);
            }
        }

        private static string GetTransformPath(Transform t)
        {
            var names = new List<string>();
            while (t != null)
            {
                names.Add(t.name);
                t = t.parent;
            }
            names.Reverse();
            return string.Join("/", names);
        }

        private static void AppendCheck(StringBuilder sb, bool ok, string okMessage, string failMessage)
        {
            sb.AppendLine(ok ? $"✓ {okMessage}" : $"❌ {failMessage}");
        }

        private static void AppendLine(StringBuilder sb, string line)
        {
            sb.AppendLine(line);
        }
    }
}
#endif
