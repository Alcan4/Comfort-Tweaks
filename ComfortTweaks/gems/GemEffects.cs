using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

namespace ComfortTweaks.gems;

public static class AllGems
{
    public static void Initialize()
    {
        if (!Jewelcrafting.API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
        foreach (Type t in typeof(AllGems).Assembly.GetTypes().Where(t => (t.Namespace ?? "").StartsWith(typeof(AllGems).Namespace!, StringComparison.Ordinal)))
        {
            RuntimeHelpers.RunClassConstructor(t.TypeHandle);
        }

        StringBuilder sb = new();

        #region Gems

        Jewelcrafting.API.AddGems("Comfortite", "blueish", new Color(0.30f, 0.47f, 0.57f));
        Jewelcrafting.API.AddGems("Comfordium", "redish", new Color(0.90f, 0.22f, 0.42f));

        #endregion

        #region GemEffects

        #region Relaxed

        Jewelcrafting.API.AddGemEffect<Relaxed.Config>("Relaxed",
            "Increases the rested time per comfort",
            "Rested time is increased by $1s per comfort level.");
        sb.AppendLine("Relaxed:");
        sb.AppendLine("  slot: utility");
        sb.AppendLine("  gem: redish");
        sb.AppendLine("  power: [6,12,30]");

        #endregion

        #region Refreshed_Mind

        Jewelcrafting.API.AddGemEffect<Refreshed_Mind.Config>("Refreshed Mind",
            "Increases XP gain while rested",
            "XP increased by $1% while rested.");
        sb.AppendLine("Refreshed Mind:");
        sb.AppendLine("  slot: head");
        sb.AppendLine("  gem: blueish");
        sb.AppendLine("  power: [5,10,25]");

        #endregion

        #region Overexertion

        Jewelcrafting.API.AddGemEffect<Overexertion.Config>("Overexertion",
            "Overexert your attacks, increasing damage by using your vitality.",
            "Damage increased by $1%. While rested, you lose $2% of rested buff per hit, if you're not rested, you will take $2% damage instead.");
        sb.AppendLine("Overexertion:");
        sb.AppendLine("  slot: weapon");
        sb.AppendLine("  gem: blueish");
        sb.AppendLine("  power:");
        sb.AppendLine("    damage increase: [10,20,40]");
        sb.AppendLine("    penalty: [1,2,4]");

        #endregion

        #region Restless_Legs

        Jewelcrafting.API.AddGemEffect<Restless_Legs.Config>("Restless Legs",
            "While rested, run stamina drain is reduced.",
            "Stamina drain is decreased by $1% while rested.");
        sb.AppendLine("Restless Legs:");
        sb.AppendLine("  slot: legs");
        sb.AppendLine("  gem: blueish");
        sb.AppendLine("  power: [10,25,50]");

        #endregion

        #region Invigorated

        Jewelcrafting.API.AddGemEffect<Invigorated.Config>("Invigorated",
            "Increased stamina regeneration while rested",
            "Stamina regeneration is increased by $1% while rested.");
        sb.AppendLine("Invigorated:");
        sb.AppendLine("  slot: chest");
        sb.AppendLine("  gem: redish");
        sb.AppendLine("  power: [10,25,50]");

        #endregion

        #region Acceleration

        Jewelcrafting.API.AddGemEffect<Acceleration.Config>("Acceleration",
            "Increased attack speed while rested",
            "Attack speed is increased by $1% while rested.");
        sb.AppendLine("Acceleration:");
        sb.AppendLine("  slot: weapon");
        sb.AppendLine("  gem: redish");
        sb.AppendLine("  power: [2,4,6]");

        #endregion

        #region Secret_Pocket

        Jewelcrafting.API.AddGemEffect<Secret_Pocket.Config>("Secret Pocket",
            "You relax your \"secret pocket\" and can fit a few items in there but its kind of uncomfortable",
            "Carry Weight is increased by $1 while rested.");
        sb.AppendLine("Secret Pocket:");
        sb.AppendLine("  slot: legs");
        sb.AppendLine("  gem: redish");
        sb.AppendLine("  power:");
        sb.AppendLine("    power: [50,100,150]");
        sb.AppendLine("    uncomfort: [1,3,5]");

        #endregion

        #region Nourishing

        Jewelcrafting.API.AddGemEffect<Nourishing.Config>("Nourishing",
            "Food heals you for a percentage of the health it adds while resting",
            "Food heals you for $1% of the foods health while resting with at least $2% comfort.");
        sb.AppendLine("Nourishing:");
        sb.AppendLine("  slot: cloak");
        sb.AppendLine("  gem: blueish");
        sb.AppendLine("  power:");
        sb.AppendLine("    health: [25,50,100]");
        sb.AppendLine("    comfort requirement: [3,5,10]");

        #endregion

        #endregion

        sb.AppendLine("gems:");
        sb.AppendLine("  Meadows:");
        sb.AppendLine("    blueish: 0.001");
        sb.AppendLine("    redish: 0.02");
        sb.AppendLine("  Black Forest:");
        sb.AppendLine("    blueish: 0.005");
        sb.AppendLine("    redish: 0.015");
        sb.AppendLine("  Swamp:");
        sb.AppendLine("    blueish: 0.008");
        sb.AppendLine("    redish: 0.01");
        sb.AppendLine("  Mountain:");
        sb.AppendLine("    blueish: 0.001");
        sb.AppendLine("    redish: 0.08");
        sb.AppendLine("  Plains:");
        sb.AppendLine("    blueish: 0.015");
        sb.AppendLine("    redish: 0.005");
        sb.AppendLine("  Mistlands:");
        sb.AppendLine("    blueish: 0.02");
        sb.AppendLine("    redish: 0.003");
        sb.AppendLine("  Ash Lands:");
        sb.AppendLine("    blueish: 0.001");
        sb.AppendLine("    redish: 0.001");
        sb.AppendLine("  Deep North:");
        sb.AppendLine("    blueish: 0.001");
        sb.AppendLine("    redish: 0.001");
        Jewelcrafting.API.AddGemConfig(sb.ToString());
    }
}
