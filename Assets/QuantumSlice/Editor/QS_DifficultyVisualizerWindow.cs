#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using QuantumSlice.Core;

namespace QuantumSlice.Editor
{
    public class QS_DifficultyVisualizerWindow : EditorWindow
    {
        private float _maxTime = 300f;
        private float _sampleStep = 1f;
        private float _height = 12f;
        private const float MinImpactWindow = 0.7f;

        private AnimationCurve _curveD;
        private AnimationCurve _curveSpawnRate;
        private AnimationCurve _curveShapeSpeed;
        private AnimationCurve _curveMaxThreats;

        [MenuItem("Window/QS/Difficulty Visualizer", priority = 2000)]
        public static void Open()
        {
            GetWindow<QS_DifficultyVisualizerWindow>("QS Difficulty");
        }

        private void OnEnable()
        {
            RebuildCurves();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Difficulty Curves", EditorStyles.boldLabel);

            _maxTime = EditorGUILayout.FloatField("Max Time (s)", _maxTime);
            _sampleStep = EditorGUILayout.FloatField("Sample Step (s)", _sampleStep);
            _height = EditorGUILayout.FloatField("Spawn Height (H)", _height);

            if (GUILayout.Button("Rebuild Curves"))
            {
                RebuildCurves();
            }

            DrawCurve("D(t)", ref _curveD);
            DrawCurve("Spawn Rate (shapes/s)", ref _curveSpawnRate);
            DrawCurve("Shape Speed (units/s)", ref _curveShapeSpeed);
            DrawCurve("Max Threats", ref _curveMaxThreats);

            EditorGUILayout.Space();
            if (GUILayout.Button("Validate Reaction Windows"))
            {
                ValidateReactionWindows();
            }
        }

        private void DrawCurve(string label, ref AnimationCurve curve)
        {
            if (curve == null)
            {
                curve = new AnimationCurve();
            }

            curve = EditorGUILayout.CurveField(label, curve);
        }

        private void RebuildCurves()
        {
            if (_sampleStep <= 0f)
            {
                _sampleStep = 0.1f;
            }

            _curveD = BuildCurve(SampleDifficulty);
            _curveSpawnRate = BuildCurve(SampleSpawnRate);
            _curveShapeSpeed = BuildCurve(SampleShapeSpeed);
            _curveMaxThreats = BuildCurve(SampleMaxThreats);
        }

        private AnimationCurve BuildCurve(System.Func<float, float> sampleFunc)
        {
            var keys = new List<Keyframe>();
            for (float t = 0f; t <= _maxTime; t += _sampleStep)
            {
                keys.Add(new Keyframe(t, sampleFunc(t)));
            }

            return new AnimationCurve(keys.ToArray());
        }

        private float SampleDifficulty(float t)
        {
            return QS_DifficultyModel.BaseDifficulty(t);
        }

        private float SampleSpawnRate(float t)
        {
            float d = SampleDifficulty(t);
            return QS_DifficultyModel.SpawnRate(d);
        }

        private float SampleShapeSpeed(float t)
        {
            float d = SampleDifficulty(t);
            return QS_DifficultyModel.ShapeSpeed(d);
        }

        private float SampleMaxThreats(float t)
        {
            float d = SampleDifficulty(t);
            return QS_DifficultyModel.MaxThreats(d);
        }

        private void ValidateReactionWindows()
        {
            var warnings = new List<string>();
            for (float t = 0f; t <= _maxTime; t += _sampleStep)
            {
                float d = SampleDifficulty(t);
                float speed = QS_DifficultyModel.ShapeSpeed(d);
                if (speed <= 0.0001f)
                {
                    continue;
                }

                float tImpact = _height / speed;
                if (tImpact < MinImpactWindow)
                {
                    warnings.Add($"t={t:F1}s | D={d:F2} | speed={speed:F2} -> T_impact={tImpact:F2}s (< {MinImpactWindow})");
                }
            }

            if (warnings.Count == 0)
            {
                Debug.Log("[QS_DifficultyVisualizer] Reaction windows OK for sampled range.");
            }
            else
            {
                foreach (string w in warnings)
                {
                    Debug.LogWarning($"[QS_DifficultyVisualizer] {w}");
                }
            }
        }
    }
}
﻿#endif
