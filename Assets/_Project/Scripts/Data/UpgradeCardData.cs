using System;
using UnityEngine;

namespace AvianBastion.Data
{
    public enum UpgradeCardType
    {
        SlotExpansion = 0,
        ElementDamageBoost = 1,
        ElementAttackSpeedBoost = 2,
        NestFortification = 3,
        ChaosSynergy = 4,
        Multishot = 5,
        GlobalSlow = 6,
        CritStrike = 7,
        ChainBounce = 8,
        CheaperHatch = 9,
        KnockbackStrike = 10,
        XpMagnetBoost = 11,
        RowShockwave = 12
    }

    /// <summary>
    /// Data definition for a Roguelite Level-Up Upgrade Card, including its display icon.
    /// </summary>
    [Serializable]
    public class UpgradeCardData
    {
        public string CardId;
        public string Title;
        public string CategoryBadge;
        public string Description;
        public UpgradeCardType CardType;
        public BirdElement TargetElement;
        public float PrimaryValue;
        public float SecondaryValue;
        public Color HeaderColor;
        public Sprite Icon;

        public UpgradeCardData(
            string cardId,
            string title,
            string categoryBadge,
            string description,
            UpgradeCardType cardType,
            BirdElement targetElement,
            float primaryValue,
            float secondaryValue,
            Color headerColor,
            Sprite icon = null)
        {
            CardId = cardId;
            Title = title;
            CategoryBadge = categoryBadge;
            Description = description;
            CardType = cardType;
            TargetElement = targetElement;
            PrimaryValue = primaryValue;
            SecondaryValue = secondaryValue;
            HeaderColor = headerColor;
            Icon = icon;
        }
    }
}
