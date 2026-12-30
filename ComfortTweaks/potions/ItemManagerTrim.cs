using System;
using HarmonyLib;
using ItemManager;

namespace ComfortTweaks.potions;

/// <summary>
/// The bundled ItemManager always changes the crafting window and the smelters, for items that can be upgraded or worn.
/// The potions are neither, so those changes are taken out again. Only this mod's own copy of ItemManager is touched.
/// With Jewelcrafting there is a necklace that can be upgraded, and everything stays.
/// </summary>
internal static class ItemManagerTrim
{
    public static void Apply()
    {
        if (OtherMods.Jewelcrafting) return;
        Harmony harmony = new("org.bepinex.helpers.ItemManager");
        Remove(harmony, typeof(InventoryGui), nameof(InventoryGui.UpdateRecipe), "Transpile_InventoryGui");
        Remove(harmony, typeof(InventoryGui), nameof(InventoryGui.SetupRequirementList), "Transpile_SetupRequirementList");
        Remove(harmony, typeof(Piece.Requirement), nameof(Piece.Requirement.GetAmount), "Patch_RequirementGetAmount");
        Remove(harmony, typeof(Player), nameof(Player.GetAvailableRecipes), "Patch_GetAvailableRecipesPrefix", "Patch_GetAvailableRecipesFinalizer");
        Remove(harmony, typeof(Recipe), nameof(Recipe.GetRequiredStationLevel), "Patch_MaximumRequiredStationLevel");
        Remove(harmony, typeof(Smelter), nameof(Smelter.OnAddFuel), "Patch_OnAddSmelterInput");
        Remove(harmony, typeof(Smelter), nameof(Smelter.OnAddOre), "Patch_OnAddSmelterInput");
    }

    private static void Remove(Harmony harmony, Type type, string method, params string[] patches)
    {
        try
        {
            foreach (string patch in patches)
                harmony.Unpatch(AccessTools.DeclaredMethod(type, method), AccessTools.DeclaredMethod(typeof(Item), patch));
        }
        catch (Exception e)
        {
            // Nothing is lost if this fails: the patch stays and does nothing for the potions.
            ComfortTweaks.logger.LogDebug($"Kept ItemManager's change to {type.Name}.{method}: {e.Message}");
        }
    }
}
