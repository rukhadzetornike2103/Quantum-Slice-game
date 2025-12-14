using System;
using UnityEngine;
using QuantumSlice.Core;
using QuantumSlice.Gameplay.Scoring;

namespace QuantumSlice.Gameplay
{
    [RequireComponent(typeof(QS_Shape))]
    public class QS_ShapeMotion : MonoBehaviour
    {
        [Header("Runtime State")]
        [SerializeField] private float verticalSpeed = 0f;
        [SerializeField] private QS_PlayfieldConfig playfieldConfig;
        [SerializeField] private QS_Shape shapeData;
        [SerializeField] private QS_ShapePool shapePool;
        [SerializeField] private QS_ScoreSystem _scoreSystem;
        [SerializeField] private QS_GameManager _gameManager;
        private bool _hasLeakedThisLife;

        private QS_ShapeSpawner ownerSpawner;
        private bool hasCrossedDangerLine;
        private bool isActive;

        public event Action<QS_ShapeMotion> DangerLineCrossed;

        public void ResetState()
        {
            _hasLeakedThisLife = false;
            hasCrossedDangerLine = false;
            isActive = false;
            verticalSpeed = 0f;
            ownerSpawner = null;
            playfieldConfig = null;
            shapePool = null;
        }

        public void Activate(QS_ShapePool pool, QS_PlayfieldConfig config, QS_Shape data, float verticalSpeedValue, QS_ShapeSpawner spawner = null)
        {
            shapePool = pool;
            playfieldConfig = config;
            shapeData = data;
            verticalSpeed = verticalSpeedValue;
            ownerSpawner = spawner;
            isActive = true;
            hasCrossedDangerLine = false;
            _hasLeakedThisLife = false;
        }

        public void SetScoreSystem(QS_ScoreSystem scoreSystem)
        {
            _scoreSystem = scoreSystem;
        }

        private void Awake()
        {
            if (shapeData == null)
            {
                shapeData = GetComponent<QS_Shape>();
            }

            EnsureScoreSystemReference();
            EnsureGameManagerReference();
        }

        private void Update()
        {
            if (!isActive)
            {
                return;
            }

            if (_gameManager != null && _gameManager.CurrentState != QS_GameState.Playing)
            {
                DespawnShape();
                return;
            }

            MoveDownward(Time.deltaTime);
        }

        private void MoveDownward(float deltaTime)
        {
            Vector3 pos = transform.position;
            pos.y -= verticalSpeed * deltaTime;
            transform.position = pos;

            if (playfieldConfig == null)
            {
                return;
            }

            float dangerY = playfieldConfig.DangerLineY;
            if (!hasCrossedDangerLine && pos.y <= dangerY)
            {
                hasCrossedDangerLine = true;
                Debug.Log($"[QS_ShapeMotion] Danger line crossed by {gameObject.name}");
                DangerLineCrossed?.Invoke(this);

                if (!_hasLeakedThisLife)
                {
                    _hasLeakedThisLife = true;
                    if (_scoreSystem != null)
                    {
                        Debug.Log($"[PIPE][ShapeMotion] Leak detected for {gameObject.name}");
                        _scoreSystem.RegisterShapeLeak(shapeData);
                    }
                    else
                    {
                        Debug.LogWarning("[QS_ShapeMotion] Leak detected but QS_ScoreSystem reference is null.");
                    }
                }
            }

            float killY = playfieldConfig.KillLineY;
            if (pos.y <= killY)
            {
                HandleKillLine();
            }
        }

        private void HandleKillLine()
        {
            DespawnShape();
        }

        public void KillFromHit(QS_ScoreSystem scoreSystem, bool viaChain, int chainLength, float chainScoreMultiplier)
        {
            if (!isActive)
            {
                return;
            }

            if (scoreSystem != null)
            {
                scoreSystem.RegisterShapeDestroyed(viaChain, chainLength, chainScoreMultiplier);
            }

            DespawnShape();
        }

        private void DespawnShape()
        {
            if (!isActive)
            {
                return;
            }

            isActive = false;

            if (ownerSpawner != null)
            {
                ownerSpawner.OnShapeDespawned(this);
            }

            if (shapePool != null)
            {
                shapePool.ReturnShape(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void EnsureScoreSystemReference()
        {
            if (_scoreSystem != null)
            {
                return;
            }

            QS_ScoreSystem instance = QS_ScoreSystem.Instance != null ? QS_ScoreSystem.Instance : FindFirstObjectByType<QS_ScoreSystem>();
            if (instance == null)
            {
                Debug.LogError("[QS_ShapeMotion] No QS_ScoreSystem found in the active scene for auto-binding.");
                return;
            }
            _scoreSystem = instance;
            Debug.Log("[PIPE][ShapeMotion] Auto-bound QS_ScoreSystem = " + _scoreSystem.name);
        }

        private void EnsureGameManagerReference()
        {
            if (_gameManager != null)
            {
                return;
            }

            QS_GameManager instance = QS_GameManager.Instance != null ? QS_GameManager.Instance : FindFirstObjectByType<QS_GameManager>();
            if (instance == null)
            {
                Debug.LogError("[QS_ShapeMotion] No QS_GameManager found in the active scene for auto-binding.");
                return;
            }

            _gameManager = instance;
        }
    }
}
