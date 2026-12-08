using System;

namespace AvianBastion.Data
{
    public enum BirdElement
    {
        Fire = 0,
        Ice = 1,
        Lightning = 2,
        Earth = 3,
        Hybrid = 4,
        Venom = 5,
        Solar = 6
    }

    [Flags]
    public enum BirdAttackTag
    {
        None = 0,
        SingleTarget = 1 << 0,
        PiercingSlow = 1 << 1,
        AntiAirChain = 1 << 2,
        ArmorShatter = 1 << 3,
        AoE = 1 << 4,
        VenomDoT = 1 << 5,
        SolarBeamCrit = 1 << 6
    }

    public enum MergeType
    {
        None = 0,
        Move = 1,
        Swap = 2,
        LevelUp = 3,
        HybridMix = 4
    }
}
