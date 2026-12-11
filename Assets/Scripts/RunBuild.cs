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
    public const int RepairPrice = 2;
    public const int MaxEngineRank = 5;
    private const int FirstLevelCrystals = 4;
    private const int ExtraCrystalsPerLevel = 2;
    private const int LandingRepair = 5;
    private const float BoostSavings = 0.25f;
    private const float RepairBonus = 0.5f;
    private const float WeaponRatePerRank = 0.22f;
    private const float ArmorPerRank = 0.18f;

    private static readonly Relic SalvageComb = new Relic("Salvage Comb", "+1 Scrap per pickup.", "salvageComb");
    private static readonly Relic LandingBellows = new Relic("Landing Bellows", $"+{LandingRepair} Hull on landing.", "landingBellows");
    private static readonly Relic VaporSpool = new Relic("Vapor Spool", $"Nitro costs {BoostSavings * 100:0}% less.", "vaporSpool");
    private static readonly Relic CopperSuture = new Relic("Copper Suture", $"Repairs heal {RepairBonus * 100:0}% more.", "copperSuture");

    private readonly Random drawRandom;
    private static readonly Relic[] Pool = new Relic[] { SalvageComb, LandingBellows, VaporSpool, CopperSuture };
    private readonly Dictionary<Relic,int> counts = new Dictionary<Relic,int>();
    private readonly List<Relic> owned = new List<Relic>();
    private readonly List<Relic> offers = new List<Relic>(3);

    public RunBuild(int seed)
    {
        drawRandom = new Random(seed);
        OwnedRelics = owned.AsReadOnly();
        RelicChoices = offers.AsReadOnly();
    }

    public IReadOnlyList<Relic> OwnedRelics { get; }
    public IReadOnlyList<Relic> RelicChoices { get; }
    public int RelicCount { get; private set; }
    public int Count(Relic relic) => counts.TryGetValue(relic,out int count) ? count : 0;
    public int Scrap { get; private set; }
    public bool CanDrawRelic => Scrap >= RelicPrice;
    public int Level { get; private set; } = 1;
    public int XP { get; private set; }
    public int XPNeeded => FirstLevelCrystals + ExtraCrystalsPerLevel * (Level - 1);
    public int UpgradePoints { get; private set; }
    public int WeaponRank { get; private set; }
    public int ArmorRank { get; private set; }
    public int EngineRank { get; private set; }
    public float WeaponCooldownMultiplier => 1f / (1f + WeaponRatePerRank * WeaponRank);
    public float IncomingDamageMultiplier => 1f / (1f + ArmorPerRank * ArmorRank);
    public float BoostDrainMultiplier => (float)Math.Pow(1f - BoostSavings, Count(VaporSpool));

    public void CollectScrap() => Scrap += 1 + Count(SalvageComb);

    internal bool TryBuyRepair(){
        if(Scrap<RepairPrice)return false;
        Scrap-=RepairPrice;
        return true;
    }

    public void CollectCrystal()
    {
        XP++;
        if (XP < XPNeeded) return;
        XP = 0;
        Level++;
        UpgradePoints++;
    }

    internal bool OfferRelics()
    {
        if (!CanDrawRelic || offers.Count != 0) return false;
        var deck = (Relic[])Pool.Clone();
        const int offerCount = 3;
        for (int i = 0; i < offerCount; i++) {
            int next = drawRandom.Next(i, deck.Length);
            offers.Add(deck[next]);
            deck[next] = deck[i];
        }
        return true;
    }

    internal bool TryTakeRelic(int choice)
    {
        if (choice < 0 || choice >= offers.Count || !CanDrawRelic) return false;
        var relic = offers[choice];
        int previous = Count(relic);
        if (previous == 0) owned.Add(relic);
        counts[relic] = previous + 1;
        RelicCount++;
        Scrap -= RelicPrice;
        offers.Clear();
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
