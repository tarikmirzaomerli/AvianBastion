using UnityEngine;

namespace AvianBastion.Data
{
    [CreateAssetMenu(fileName = "BirdData", menuName = "AvianBastion/Data/Bird Data")]
    public class BirdDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string birdId;
        [SerializeField] private string birdName;
        [TextArea(2, 4)]
        [SerializeField] private string description;

        [Header("Classification")]
        [SerializeField] private BirdElement element = BirdElement.Fire;
        [SerializeField] private BirdAttackTag attackTags = BirdAttackTag.SingleTarget;

        [Header("Combat Stats")]
        [Min(0.1f)]
        [SerializeField] private float baseDamage = 10f;
        [Min(0.1f)]
        [SerializeField] private float attackSpeed = 1f;

        [Header("Visuals")]
        [SerializeField] private Color projectileColor = Color.white;
        [SerializeField] private Color accentColor = Color.white;
        [SerializeField] private Sprite sprite;

        public string BirdId => string.IsNullOrWhiteSpace(birdId) ? name : birdId;
        public string BirdName => string.IsNullOrWhiteSpace(birdName) ? name : birdName;
        public string Description => description;
        public BirdElement Element => element;
        public BirdAttackTag AttackTags => attackTags;
        public float BaseDamage => baseDamage;
        public float AttackSpeed => attackSpeed;
        public Color ProjectileColor => projectileColor;
        public Color AccentColor => accentColor;
        public Sprite Sprite => sprite;

        public bool IsHybrid => element == BirdElement.Hybrid;
        public bool IsBaseBird => element != BirdElement.Hybrid;

        public float GetDamageForLevel(int level)
        {
            int clampedLevel = Mathf.Max(1, level);
            switch (clampedLevel)
            {
                case 1: return baseDamage;
                case 2: return baseDamage * 2.10f;
                case 3: return baseDamage * 4.20f;
                case 4: return baseDamage * 7.80f;
                default: return baseDamage * (7.80f + (clampedLevel - 4) * 4.20f);
            }
        }

        public void Configure(
            string id,
            string displayName,
            string desc,
            BirdElement birdElement,
            BirdAttackTag tags,
            float damage,
            float speed,
            Color projColor,
            Color primaryAccentColor,
            Sprite birdSprite)
        {
            birdId = id;
            birdName = displayName;
            description = desc;
            element = birdElement;
            attackTags = tags;
            baseDamage = Mathf.Max(0.1f, damage);
            attackSpeed = Mathf.Max(0.1f, speed);
            projectileColor = projColor;
            accentColor = primaryAccentColor;
            sprite = birdSprite;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(birdId) && !string.IsNullOrWhiteSpace(name))
            {
                birdId = name.ToLowerInvariant().Replace(" ", "_");
            }
        }
    }
}
