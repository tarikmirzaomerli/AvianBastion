using UnityEngine;

namespace AvianBastion.Data
{
    public enum EnemyArchetype
    {
        FastBug = 0,
        ArmoredBug = 1,
        FlyingCrow = 2,
        ForestGolemBoss = 3,
        SwampLeech = 4,
        QueenHornetBoss = 5,
        PorcupineBug = 6,
        ShadowShaman = 7,
        CrystalTortoise = 8,
        VampireBat = 9,
        SporePuffer = 10,
        FrostWyvernBoss = 11,
        MushroomOverlordBoss = 12
    }

    [CreateAssetMenu(fileName = "EnemyData", menuName = "AvianBastion/Data/Enemy Data")]
    public class EnemyDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string enemyId;
        [SerializeField] private string enemyName;
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.FastBug;
        [SerializeField] private bool isBoss;

        [Header("Combat Stats")]
        [Min(1f)]
        [SerializeField] private float maxHp = 25f;
        [Min(0.1f)]
        [SerializeField] private float moveSpeed = 1.2f;
        [Min(1)]
        [SerializeField] private int baseDamage = 10;
        [Min(0)]
        [SerializeField] private int killEnergyReward = 4;
        [Min(1)]
        [SerializeField] private int xpReward = 10;

        [Header("Special Traits")]
        [SerializeField] private bool isFlying;
        [SerializeField] private bool isArmored;
        [Range(0f, 0.95f)]
        [SerializeField] private float armorDamageReduction = 0.60f;
        [Min(0)]
        [SerializeField] private int armorShatterHitsRequired = 3;
        [Min(0)]
        [SerializeField] private int magicShieldHits;
        [Range(0f, 0.85f)]
        [SerializeField] private float elementalResistance;

        [Header("Visuals")]
        [SerializeField] private Sprite sprite;
        [SerializeField] private Vector3 visualScale = new Vector3(0.85f, 0.85f, 1f);

        public string EnemyId => string.IsNullOrWhiteSpace(enemyId) ? name : enemyId;
        public string EnemyName => string.IsNullOrWhiteSpace(enemyName) ? name : enemyName;
        public EnemyArchetype Archetype => archetype;
        public bool IsBoss => isBoss
            || archetype == EnemyArchetype.ForestGolemBoss
            || archetype == EnemyArchetype.QueenHornetBoss
            || archetype == EnemyArchetype.FrostWyvernBoss
            || archetype == EnemyArchetype.MushroomOverlordBoss;
        public float MaxHp => maxHp;
        public float MoveSpeed => moveSpeed;
        public int BaseDamage => baseDamage;
        public int KillEnergyReward => killEnergyReward;
        public int XpReward => xpReward;
        public bool IsFlying => isFlying;
        public bool IsArmored => isArmored;
        public float ArmorDamageReduction => isArmored ? armorDamageReduction : 0f;
        public int ArmorShatterHitsRequired => isArmored ? Mathf.Max(1, armorShatterHitsRequired) : 0;
        public int MagicShieldHits => Mathf.Max(0, magicShieldHits);
        public float ElementalResistance => Mathf.Clamp(elementalResistance, 0f, 0.85f);
        public Sprite Sprite => sprite;
        public Vector3 VisualScale => visualScale;

        public void Configure(
            string id,
            string displayName,
            EnemyArchetype enemyArchetype,
            float hp,
            float speed,
            int damage,
            int energyReward,
            int xpValue,
            bool boss,
            bool flying,
            bool armored,
            float damageReduction,
            int shatterHits,
            int shieldHits,
            Sprite enemySprite,
            Vector3 scale,
            float elemResistance = 0f)
        {
            enemyId = id;
            enemyName = displayName;
            archetype = enemyArchetype;
            isBoss = boss;
            maxHp = Mathf.Max(1f, hp);
            moveSpeed = Mathf.Max(0.1f, speed);
            baseDamage = Mathf.Max(1, damage);
            killEnergyReward = Mathf.Max(0, energyReward);
            xpReward = Mathf.Max(1, xpValue);
            isFlying = flying;
            isArmored = armored;
            armorDamageReduction = Mathf.Clamp(damageReduction, 0f, 0.95f);
            armorShatterHitsRequired = Mathf.Max(0, shatterHits);
            magicShieldHits = Mathf.Max(0, shieldHits);
            elementalResistance = Mathf.Clamp(elemResistance, 0f, 0.85f);
            sprite = enemySprite;
            visualScale = scale;
        }
    }
}
