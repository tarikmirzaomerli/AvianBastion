using AvianBastion.Core;
using TMPro;
using UnityEngine;

namespace AvianBastion.Combat
{
    /// <summary>
    /// Minimalist, unobtrusive TextMeshProUGUI floating popup reserved strictly for
    /// Critical Hits (CRIT!) and New Hybrid Discoveries (small, semi-transparent, fast fade).
    /// </summary>
    public class FloatingCombatText : MonoBehaviour
    {
        private static FloatingCombatText _registeredPrefab;

        [Header("Visual References")]
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private Canvas worldCanvas;

        [Header("Animation")]
        [SerializeField] private float lifetime = 0.52f;
        [SerializeField] private float riseSpeed = 0.95f;

        private float _elapsed;
        private float _activeLifetime = 0.52f;
        private float _baseScale = 0.01f;
        private float _scaleMultiplier = 0.70f;
        private float _maxAlpha = 0.78f;
        private Vector3 _driftVelocity;
        private Color _startColor = Color.white;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _registeredPrefab = null;
        }

        public static void RegisterPrefab(FloatingCombatText prefab)
        {
            _registeredPrefab = prefab;
        }

        public static void SpawnCritical(Vector3 worldPosition, string text = "CRIT!")
        {
            SpawnInternal(worldPosition, text, new Color(1.00f, 0.86f, 0.24f, 0.76f), scaleMultiplier: 0.68f, duration: 0.48f, maxAlpha: 0.76f);
        }

        public static void SpawnDiscovery(Vector3 worldPosition, string text)
        {
            SpawnInternal(worldPosition, text, new Color(1.00f, 0.92f, 0.32f, 0.88f), scaleMultiplier: 0.86f, duration: 0.78f, maxAlpha: 0.88f);
        }

        public static void SpawnStatus(Vector3 worldPosition, string text)
        {
            SpawnInternal(worldPosition, text, new Color(1.00f, 0.48f, 0.16f, 0.96f), scaleMultiplier: 0.80f, duration: 0.65f, maxAlpha: 0.96f);
        }

        /// <summary>
        /// Filters out noisy combat spam (BOOM!, ZAP!, CRACK!, TOK!, VIZZ!, FLASH!, regular damage numbers)
        /// and only displays compact, fast-fading Critical Hit, Status Warning, or New Hybrid Discovery notices.
        /// </summary>
        public static void Spawn(Vector3 worldPosition, string text, Color color, float scaleMultiplier = 1f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string upper = TurkishText.ToUpper(text);
            if (upper.Contains("CRIT"))
            {
                SpawnCritical(worldPosition, "CRIT!");
            }
            else if (upper.Contains("SERSEM") || upper.Contains("DİKEN") || upper.Contains("STUN"))
            {
                SpawnStatus(worldPosition, text);
            }
            else if (upper.Contains("YENİ") || upper.Contains("HİBRİT"))
            {
                SpawnDiscovery(worldPosition, text);
            }
        }

        private static void SpawnInternal(Vector3 worldPosition, string text, Color color, float scaleMultiplier, float duration, float maxAlpha)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            Vector3 spawnPos = new Vector3(
                worldPosition.x + Random.Range(-0.12f, 0.12f),
                worldPosition.y + Random.Range(0.04f, 0.14f),
                0f);

            FloatingCombatText instance;
            if (_registeredPrefab != null)
            {
                instance = Instantiate(_registeredPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                instance = CreateFallbackInstance(spawnPos);
            }

            instance.Initialize(text, color, scaleMultiplier, duration, maxAlpha);
        }

        public void ConfigureVisualReferences(Canvas canvas, TextMeshProUGUI text)
        {
            worldCanvas = canvas;
            labelText = text;
        }

        private void Initialize(string text, Color color, float scaleMultiplier, float duration, float maxAlpha)
        {
            _elapsed = 0f;
            _activeLifetime = Mathf.Max(0.25f, duration > 0f ? duration : lifetime);
            _maxAlpha = Mathf.Clamp01(maxAlpha);
            _startColor = new Color(color.r, color.g, color.b, _maxAlpha);
            _scaleMultiplier = Mathf.Clamp(scaleMultiplier, 0.45f, 1.05f);
            _baseScale = transform.localScale.x > 0.0001f ? transform.localScale.x : 0.01f;
            _driftVelocity = new Vector3(Random.Range(-0.18f, 0.18f), riseSpeed, 0f);

            if (labelText != null)
            {
                labelText.text = text;
                labelText.color = _startColor;
            }

            if (worldCanvas != null)
            {
                worldCanvas.sortingOrder = 80;
            }

            transform.localScale = Vector3.one * (_baseScale * _scaleMultiplier * 0.55f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;

            if (_elapsed >= _activeLifetime)
            {
                Destroy(gameObject);
                return;
            }

            float t = Mathf.Clamp01(_elapsed / _activeLifetime);

            transform.position += _driftVelocity * (dt * (1f - 0.50f * t));

            float scaleFactor = t < 0.22f
                ? Mathf.Lerp(0.55f, 1.05f, t / 0.22f)
                : Mathf.Lerp(1.05f, 0.84f, (t - 0.22f) / 0.78f);

            transform.localScale = Vector3.one * (_baseScale * _scaleMultiplier * scaleFactor);

            if (labelText != null)
            {
                float fade = t > 0.38f ? Mathf.Lerp(_maxAlpha, 0f, (t - 0.38f) / 0.62f) : _maxAlpha;
                Color c = _startColor;
                c.a = fade;
                labelText.color = c;
            }
        }

        private static FloatingCombatText CreateFallbackInstance(Vector3 position)
        {
            GameObject root = new GameObject("FloatingCombatText");
            root.transform.position = position;
            root.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 80;

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300f, 90f);

            GameObject textObj = new GameObject("Label");
            textObj.transform.SetParent(root.transform, false);

            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.fontSize = 40f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;

            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            FloatingCombatText fct = root.AddComponent<FloatingCombatText>();
            fct.ConfigureVisualReferences(canvas, text);
            return fct;
        }
    }
}
