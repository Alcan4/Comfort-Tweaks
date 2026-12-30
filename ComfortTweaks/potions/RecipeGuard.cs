using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace ComfortTweaks.potions;

/// <summary>
/// The bottled potions must only be craftable where their "Crafting Station" setting says. A recipe that ItemManager
/// left switched on without a station (a "Custom" station name that doesn't exist, for example) would otherwise show
/// up when crafting by hand and at every station. Players reported exactly that with the station set to Disabled.
/// Runs only when the crafting list is rebuilt, not every frame.
/// </summary>
[HarmonyPatch(typeof(Player), nameof(Player.GetAvailableRecipes))]
internal static class RecipeGuard
{
    // Prefab name to the config section ItemManager uses for it: the item's English name ("Campfire in a bottle").
    private static readonly Dictionary<string, string> Sections = new()
    {
        { "ct_campfireinabottle", "Campfire in a Bottle" },
        { "ct_bonfireinabottle", "Bonfire in a Bottle" },
        { "ct_livingroominabottle", "Livingroom in a Bottle" },
    };

    private static Dictionary<string, List<ConfigEntryBase>>? stations;

    [HarmonyPriority(Priority.Last)]
    private static void Postfix(List<Recipe> available)
    {
        if (available == null || available.Count == 0)
        {
            return;
        }

        for (int i = available.Count - 1; i >= 0; i--)
        {
            Recipe recipe = available[i];
            if (recipe == null || recipe.m_craftingStation != null || !recipe.m_item ||
                !Sections.ContainsKey(recipe.m_item.name) || HandCraftingAllowed(recipe.m_item.name))
            {
                continue;
            }

            available.RemoveAt(i);
        }
    }

    /// <summary>True only if one of the potion's "Crafting Station" settings is Inventory (crafting by hand).</summary>
    private static bool HandCraftingAllowed(string prefab)
    {
        if (stations == null || stations.Count == 0)
        {
            stations = FindStationSettings();
        }

        if (!stations.TryGetValue(prefab, out List<ConfigEntryBase> entries) || entries.Count == 0)
        {
            // Settings not found (renamed section): keep the game's behaviour rather than hide a recipe by mistake.
            return true;
        }

        foreach (ConfigEntryBase entry in entries)
        {
            if (entry.BoxedValue?.ToString() == "Inventory")
            {
                return true;
            }
        }

        return false;
    }

    private static Dictionary<string, List<ConfigEntryBase>> FindStationSettings()
    {
        var found = new Dictionary<string, List<ConfigEntryBase>>();
        if (!Chainloader.PluginInfos.TryGetValue(ComfortTweaks.ModGuid, out var info) || info.Instance == null)
        {
            return found;
        }

        foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in info.Instance.Config)
        {
            string key = pair.Key.Key;
            // "Crafting Station" or "Crafting Station (recipe)", not the level or custom-name settings.
            if (!key.StartsWith("Crafting Station") || key.StartsWith("Crafting Station Level") || !pair.Value.SettingType.IsEnum)
            {
                continue;
            }

            foreach (KeyValuePair<string, string> potion in Sections)
            {
                if (string.Equals(pair.Key.Section, potion.Value, System.StringComparison.OrdinalIgnoreCase))
                {
                    if (!found.TryGetValue(potion.Key, out List<ConfigEntryBase> list))
                    {
                        found[potion.Key] = list = new List<ConfigEntryBase>();
                    }

                    list.Add(pair.Value);
                }
            }
        }

        return found;
    }
}
