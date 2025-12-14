using UnityEngine;

namespace QuantumSlice.Gameplay
{
    public class QS_ShapeHitFlash : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _flashColor = Color.white;
        [SerializeField] private float _flashDuration = 0.08f;

        private Color _baseColor;
        private float _flashTimer;

        private void Awake()
        {
            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_renderer != null)
            {
                _baseColor = _renderer.color;
            }
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _renderer != null)
                {
                    _renderer.color = _baseColor;
                }
            }
        }

        public void Flash(Vector2 impactPoint)
        {
            _flashTimer = _flashDuration;
            if (_renderer != null)
            {
                _renderer.color = _flashColor;
            }
        }
    }
}
