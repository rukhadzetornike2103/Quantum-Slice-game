using System;
using System.Collections.Generic;
using QuantumSlice.Core;
using UnityEngine;

namespace QuantumSlice.Gameplay
{
    public class QS_PortalSpawner : MonoBehaviour
    {
        [SerializeField] private QS_CutResolver _cutResolver;
        [SerializeField] private QS_PlayfieldConfig _playfieldConfig;
        [SerializeField] private Transform _portalRoot;
        [SerializeField] private Difficulty.QS_DifficultyDirector _difficultyDirector;

        [SerializeField] private QS_Portal _entrancePrefab;
        [SerializeField] private QS_Portal _exitPrefab;

        [Header("Portal Limits")]
        [SerializeField] private int _maxGlobalPortalPairs = 4;
        [SerializeField] private int _maxPairsPerSlice = 2;
        [SerializeField] private float _portalLifetimeSeconds = 4f;

        [Header("Cut Filters")]
        [SerializeField] private float _minEnergyForPortal = 0.35f;
        [SerializeField] private bool _logSpawns = false;
        [SerializeField] private bool _logLimits = false;

        [Serializable]
        private sealed class PortalPair
        {
            public QS_Portal entrance;
            public QS_Portal exit;
            public float remainingLifetime;
        }

        private readonly List<PortalPair> _activePairs = new List<PortalPair>(16);
        private readonly List<CutEvent> _candidateCuts = new List<CutEvent>(8);

        private const float EntranceForwardOffset = 0.25f;
        private const float ExitSideOffset = 1.0f;
        private bool _loggedLimitThisSlice;

        private void OnEnable()
        {
            if (_cutResolver != null)
            {
                _cutResolver.OnCutsResolved += HandleCutsResolved;
            }
        }

        private void OnDisable()
        {
            if (_cutResolver != null)
            {
                _cutResolver.OnCutsResolved -= HandleCutsResolved;
            }
        }

        private void Update()
        {
            if (_activePairs.Count == 0)
            {
                return;
            }

            for (int i = _activePairs.Count - 1; i >= 0; i--)
            {
                PortalPair pair = _activePairs[i];
                pair.remainingLifetime -= Time.deltaTime;

                bool destroyed = pair.entrance == null || pair.exit == null;
                if (pair.remainingLifetime <= 0f || destroyed)
                {
                    if (pair.entrance != null)
                    {
                        Destroy(pair.entrance.gameObject);
                    }

                    if (pair.exit != null)
                    {
                        Destroy(pair.exit.gameObject);
                    }

                    _activePairs.RemoveAt(i);
                }
            }
        }

        public void SetMaxActivePortalPairs(int value)
        {
            _maxGlobalPortalPairs = Mathf.Max(0, value);
        }

        private void HandleCutsResolved(SliceData slice, IReadOnlyList<CutEvent> cuts)
        {
            _loggedLimitThisSlice = false;

            if (cuts == null || cuts.Count == 0)
            {
                return;
            }

            if (_entrancePrefab == null || _exitPrefab == null)
            {
                return;
            }

            if (_maxGlobalPortalPairs <= 0 || _maxPairsPerSlice <= 0)
            {
                return;
            }

            _candidateCuts.Clear();
            for (int i = 0; i < cuts.Count; i++)
            {
                CutEvent cut = cuts[i];
                if (cut.Energy >= _minEnergyForPortal)
                {
                    _candidateCuts.Add(cut);
                }
            }

            if (_candidateCuts.Count == 0)
            {
                return;
            }

            _candidateCuts.Sort((a, b) => b.Energy.CompareTo(a.Energy));

            int limit = ResolvePortalLimit();
            int globalRemaining = limit - _activePairs.Count;
            if (globalRemaining <= 0)
            {
                if (_logLimits && !_loggedLimitThisSlice)
                {
                    Debug.Log($"[PIPE][Portal] Portal limit reached (active={_activePairs.Count}, limit={limit}), skipping spawns for slice.");
                    _loggedLimitThisSlice = true;
                }
                return;
            }

            int sliceQuota = Mathf.Min(_maxPairsPerSlice, globalRemaining);
            int spawnCount = Mathf.Min(sliceQuota, _candidateCuts.Count);

            _loggedLimitThisSlice = false;
            for (int i = 0; i < spawnCount; i++)
            {
                SpawnPortalPairForCut(_candidateCuts[i]);
            }
        }

        private PortalPair SpawnPortalPairForCut(CutEvent cut)
        {
            if (_activePairs.Count >= ResolvePortalLimit())
            {
                if (_logLimits && !_loggedLimitThisSlice)
                {
                    Debug.Log($"[PIPE][Portal] Portal limit reached (active={_activePairs.Count}, limit={ResolvePortalLimit()}), skipping spawn for cut.");
                    _loggedLimitThisSlice = true;
                }
                return null;
            }

            Vector2 dir = cut.SliceDirection;
            if (dir == Vector2.zero)
            {
                dir = Vector2.right;
            }
            else
            {
                dir = dir.normalized;
            }

            Vector2 perp = new Vector2(-dir.y, dir.x).normalized;

            Vector2 entrancePos = cut.ImpactPoint + dir * EntranceForwardOffset;
            Vector2 exitPos = cut.ImpactPoint + perp * ExitSideOffset;

            entrancePos = ClampToPlayfield(entrancePos);
            exitPos = ClampToPlayfield(exitPos);

            Transform parent = _portalRoot != null ? _portalRoot : transform;
            QS_Portal entrance = Instantiate(_entrancePrefab, entrancePos, Quaternion.identity, parent);
            QS_Portal exit = Instantiate(_exitPrefab, exitPos, Quaternion.identity, parent);

            if (entrance == null || exit == null)
            {
                if (entrance != null)
                {
                    Destroy(entrance.gameObject);
                }

                if (exit != null)
                {
                    Destroy(exit.gameObject);
                }

                return null;
            }

            entrance.SetLinkedPortal(exit);
            exit.SetLinkedPortal(entrance);

            PortalPair pair = new PortalPair
            {
                entrance = entrance,
                exit = exit,
                remainingLifetime = _portalLifetimeSeconds
            };

            _activePairs.Add(pair);

            if (_logSpawns)
            {
                Debug.Log($"[QS_PortalSpawner] Spawned portal pair from cut energy={cut.Energy:F2} at impact={cut.ImpactPoint}");
            }

            return pair;
        }

        private Vector2 ClampToPlayfield(Vector2 position)
        {
            if (_playfieldConfig == null)
            {
                return position;
            }

            float x = Mathf.Clamp(position.x, _playfieldConfig.LeftLimitX, _playfieldConfig.RightLimitX);
            float minY = _playfieldConfig.DangerLineY;
            float maxY = _playfieldConfig.SpawnLineY;

            float y = Mathf.Clamp(position.y, Mathf.Min(minY, maxY), Mathf.Max(minY, maxY));

            return new Vector2(x, y);
        }

        private int ResolvePortalLimit()
        {
            if (_difficultyDirector != null && _difficultyDirector.CurrentPortalLimit > 0)
            {
                return _difficultyDirector.CurrentPortalLimit;
            }

            return _maxGlobalPortalPairs;
        }

        public int ActivePortals => _activePairs.Count;
        public int ActiveCount => _activePairs.Count;

        public void SetDifficultyDirector(Difficulty.QS_DifficultyDirector director)
        {
            _difficultyDirector = director;
        }
    }
}
