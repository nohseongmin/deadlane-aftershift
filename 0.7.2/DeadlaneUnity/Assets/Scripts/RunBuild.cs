using System;
using System.Collections.Generic;

public sealed class RunBuild
{
    public enum Upgrade { Weapon, Armor, Engine }

    public sealed class Relic
    {
        public string Name { get; }
        public string Effect { get; }
        public string Icon { get; }

        internal Relic(string name, string effect, string icon)
        {
            Name = name;
            Effect = effect;
            Icon = icon;
        }
    }

    public const int RelicPrice = 6;
    public const int MaxEngineRank = 5;
    private const int FirstLevelKills = 4;
    private const int ExtraKillsPerLevel = 2;
    private const int LandingRepair = 5;
    private const float BoostSavings = 0.25f;
    private const float RepairBonus = 0.5f;
    private const float WeaponRatePerRank = 0.22f;
    private const float ArmorPerRank = 0.18f;

    private static readonly Relic SalvageComb = new Relic("Salvage Comb", "Gain 1 extra scrap per kill.", "salvageComb");
    private static readonly Relic LandingBellows = new Relic("Landing Bellows", $"Restore {LandingRepair} hull on landing.", "landingBellows");
    private static readonly Relic VaporSpool = new Relic("Vapor Spool", $"Boost uses {BoostSavings * 100:0}% less nitro.", "vaporSpool");
    private static readonly Relic CopperSuture = new Relic("Copper Suture", $"All repairs restore {RepairBonus * 100:0}% more hull.", "copperSuture");

    private readonly Random drawRandom;
    private static readonly Relic[] Pool = new Relic[] { SalvageComb, LandingBellows, VaporSpool, CopperSuture };
    private readonly Dictionary<Relic,int> counts = new Dictionary<Relic,int>();
    private readonly List<Relic> owned = new List<Relic>();

    public RunBuild(int seed)
    {
        drawRandom = new Random(seed);
        OwnedRelics = owned.AsReadOnly();
    }

    public IReadOnlyList<Relic> OwnedRelics { get; }
    public int RelicCount { get; private set; }
    public int Count(Relic relic) => counts.TryGetValue(relic,out int count) ? count : 0;
    public int Scrap { get; private set; }
    public bool CanDrawRelic => Scrap >= RelicPrice;
    public int Level { get; private set; } = 1;
    public int XP { get; private set; }
    public int XPNeeded => FirstLevelKills + ExtraKillsPerLevel * (Level - 1);
    public int UpgradePoints { get; private set; }
    public int WeaponRank { get; private set; }
    public int ArmorRank { get; private set; }
    public int EngineRank { get; private set; }
    public float WeaponCooldownMultiplier => 1f / (1f + WeaponRatePerRank * WeaponRank);
    public float IncomingDamageMultiplier => 1f / (1f + ArmorPerRank * ArmorRank);
    public float BoostDrainMultiplier => (float)Math.Pow(1f - BoostSavings, Count(VaporSpool));

    public void OnKill()
    {
        Scrap += 1 + Count(SalvageComb);
        XP++;
        if (XP < XPNeeded) return;
        XP = 0;
        Level++;
        UpgradePoints++;
    }

    public bool TryDrawRelic(out Relic relic)
    {
        relic = null;
        if (!CanDrawRelic) return false;

        relic = Pool[drawRandom.Next(Pool.Length)];
        int previous = Count(relic);
        if (previous == 0) owned.Add(relic);
        counts[relic] = previous + 1;
        RelicCount++;
        Scrap -= RelicPrice;
        return true;
    }

    public float OnLanding() => RepairAmount(LandingRepair * Count(LandingBellows));

    public float RepairAmount(float baseRepair)
    {
        if (baseRepair < 0f || float.IsNaN(baseRepair) || float.IsInfinity(baseRepair))
            throw new ArgumentOutOfRangeException(nameof(baseRepair));
        return baseRepair * (1f + RepairBonus * Count(CopperSuture));
    }

    public bool TryUpgrade(Upgrade choice)
    {
        if (UpgradePoints == 0) return false;
        switch (choice)
        {
            case Upgrade.Weapon: WeaponRank++; break;
            case Upgrade.Armor: ArmorRank++; break;
            case Upgrade.Engine:
                if (EngineRank >= MaxEngineRank) return false;
                EngineRank++; break;
            default: return false;
        }
        UpgradePoints--;
        return true;
    }
}
