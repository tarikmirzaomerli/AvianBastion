using AvianBastion.Combat;
using UnityEngine;

namespace AvianBastion.Core
{
    /// <summary>
    /// Short, tactile camera shake triggered when the Sacred Tree takes damage,
    /// when a Boss dies, or on heavy comic impact events.
    /// </summary>
    public class CameraShaker : MonoBehaviour
    {
        private static CameraShaker _instance;

        private Vector3 _originPosition;
        private float _remainingDuration;
        private float _initialDuration;
        private float _magnitude;
        private bool _hasOrigin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
        }

        public static void TriggerShake(float duration, float magnitude)
        {
            if (_instance != null)
            {
                _instance.Shake(duration, magnitude);
            }
        }

        private void Awake()
        {
            _instance = this;
            _originPosition = transform.localPosition;
            _hasOrigin = true;
        }

        private void OnEnable()
        {
            _instance = this;
            GameEvents.OnBaseDamaged += HandleBaseDamaged;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnBaseDamaged -= HandleBaseDamaged;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;

            if (_hasOrigin)
            {
                transform.localPosition = _originPosition;
            }

            if (_instance == this)
            {
                _instance = null;
            }
        }

        public void Shake(float duration, float magnitude)
        {
            if (!_hasOrigin)
            {
                _originPosition = transform.localPosition;
                _hasOrigin = true;
            }

            _remainingDuration = Mathf.Max(_remainingDuration, duration);
            _initialDuration = Mathf.Max(_initialDuration, duration, 0.01f);
            _magnitude = Mathf.Max(_magnitude, magnitude);
        }

        private void LateUpdate()
        {
            if (_remainingDuration <= 0f)
            {
                return;
            }

            _remainingDuration -= Time.unscaledDeltaTime;
            if (_remainingDuration <= 0f)
            {
                _remainingDuration = 0f;
                _initialDuration = 0f;
                _magnitude = 0f;
                transform.localPosition = _originPosition;
                return;
            }

            float damper = Mathf.Clamp01(_remainingDuration / _initialDuration);
            Vector2 offset = Random.insideUnitCircle * (_magnitude * damper);
            transform.localPosition = _originPosition + new Vector3(offset.x, offset.y, 0f);
        }

        private void HandleBaseDamaged(int damageAmount, int remainingHp)
        {
            if (damageAmount <= 0)
            {
                return;
            }

            bool isHeavyHit = damageAmount >= 30;
            Shake(isHeavyHit ? 0.34f : 0.18f, isHeavyHit ? 0.24f : 0.11f);
        }

        private void HandleEnemyKilled(GameObject enemyObj, int rewardValue)
        {
            if (enemyObj == null)
            {
                return;
            }

            EnemyBase enemy = enemyObj.GetComponent<EnemyBase>();
            if (enemy != null && enemy.IsBoss)
            {
                Shake(0.40f, 0.28f);
            }
        }
    }
}
