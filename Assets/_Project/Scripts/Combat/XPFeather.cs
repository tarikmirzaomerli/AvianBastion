using AvianBastion.Core;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Golden XP Feather dropped by defeated enemies. Scatters briefly for 0.3s,
    /// then accelerates smoothly like a magnet toward the Sacred Tree to grant XP.
    /// </summary>
    public class XPFeather : MonoBehaviour
    {
        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Motion Settings")]
        [SerializeField] private float scatterDuration = 0.30f;
        [SerializeField] private float scatterRadius = 0.48f;
        [SerializeField] private float initialMagnetSpeed = 3.2f;
        [SerializeField] private float magnetAcceleration = 22f;
        [SerializeField] private float maxMagnetSpeed = 18f;
        [SerializeField] private float collectDistance = 0.26f;

        private ExperienceManager _experienceManager;
        private Vector3 _scatterStartPos;
        private Vector3 _scatterTargetPos;
        private Vector3 _collectTargetPos;
        private int _xpAmount;
        private float _elapsed;
        private float _currentSpeed;
        private float _speedMultiplier = 1f;
        private bool _isMagnetizing;
        private bool _collected;

        public void ConfigureVisualReferences(SpriteRenderer sr)
        {
            spriteRenderer = sr;
        }

        public void Initialize(
            int xpAmount,
            Vector3 collectTargetWorldPos,
            ExperienceManager experienceManager,
            float scaleMultiplier = 1f,
            float magnetSpeedMultiplier = 1f)
        {
            _xpAmount = Mathf.Max(1, xpAmount);
            _collectTargetPos = new Vector3(collectTargetWorldPos.x, collectTargetWorldPos.y, 0f);
            _experienceManager = experienceManager;
            _speedMultiplier = Mathf.Max(0.5f, magnetSpeedMultiplier);

            _scatterStartPos = transform.position;
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            if (randomDir.sqrMagnitude < 0.01f)
            {
                randomDir = Vector2.up;
            }

            float dist = Random.Range(scatterRadius * 0.55f, scatterRadius);
            _scatterTargetPos = _scatterStartPos + new Vector3(randomDir.x * dist, randomDir.y * dist * 0.75f, 0f);

            _elapsed = 0f;
            _currentSpeed = initialMagnetSpeed * _speedMultiplier;
            _isMagnetizing = false;
            _collected = false;

            transform.localScale = Vector3.one * (0.48f * Mathf.Clamp(scaleMultiplier, 0.7f, 1.7f));
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f));

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 32;
            }
        }

        private void Update()
        {
            if (_collected)
            {
                return;
            }

            if (!_isMagnetizing)
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, scatterDuration));
                float eased = 1f - (1f - t) * (1f - t);
                Vector3 pos = Vector3.Lerp(_scatterStartPos, _scatterTargetPos, eased);
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.16f;
                transform.position = pos;

                if (_elapsed >= scatterDuration)
                {
                    _isMagnetizing = true;
                }

                return;
            }

            // Magnet acceleration phase toward Sacred Tree center
            _currentSpeed = Mathf.Min(maxMagnetSpeed * _speedMultiplier, _currentSpeed + magnetAcceleration * _speedMultiplier * Time.deltaTime);
            Vector3 toTarget = _collectTargetPos - transform.position;
            float distance = toTarget.magnitude;

            if (distance <= collectDistance || distance <= _currentSpeed * Time.deltaTime)
            {
                Collect();
                return;
            }

            Vector3 dir = toTarget / distance;
            transform.position += dir * (_currentSpeed * Time.deltaTime);

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Collect()
        {
            _collected = true;
            if (_experienceManager != null)
            {
                _experienceManager.AddExperience(_xpAmount);
            }

            Destroy(gameObject);
        }
    }
}
