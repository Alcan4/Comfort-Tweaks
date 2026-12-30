using System.Collections.Generic;
using HarmonyLib;
using ItemManager;
using JetBrains.Annotations;
using Jewelcrafting;
using UnityEngine;

namespace ComfortTweaks.gems.Jewelry
{
    public static class AllJewelry
    {
        private static readonly int comfortableSatiationHash = "comfortableSatiation".GetStableHashCode();

        public static void Initialize()
        {
            comfortableSatiation.Init();
        }

        public static class comfortableSatiation
        {
            static comfortableSatiation()
            {
                API.OnEffectRecalc += () =>
                {
                    if (!API.IsJewelryEquipped(Player.m_localPlayer, "$jc_necklace_blueish"))
                    {
                        Player.m_localPlayer.m_seman.RemoveStatusEffect(comfortableSatiationHash);
                    }
                };
            }

            private static Sprite blueishNecklaceIcon = null!;

            public static void Init()
            {
                if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                Item blueishNecklace = new(API.CreateNecklaceFromTemplate("blueish", new Color(0.30f, 0.47f, 0.57f)));
                blueishNecklace.Crafting.Add(API.GetGemcuttersTable().name, 3);
                blueishNecklace.MaximumRequiredStationLevel = 3;
                blueishNecklace.RequiredItems.Add("Chain", 1);
                blueishNecklace.RequiredItems.Add("Perfect_blueish_Socket", 1);
                blueishNecklace.RequiredUpgradeItems.Add("Coins", 500);
                blueishNecklaceIcon = blueishNecklace.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_icons[0];
            }

            [HarmonyPatch(typeof(Player), nameof(Player.UpdateFood))]
            public static class BypassFoodUpdate
            {
                [UsedImplicitly]
                private static bool Prepare() => OtherMods.Jewelcrafting;

                [UsedImplicitly]
                private static void Prefix(Player __instance)
                {
                    if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                    if (__instance.m_seman.HaveStatusEffect(comfortableSatiationHash)
                        && __instance.m_foods.Count > 0)
                        __instance.m_foodUpdateTimer = 0;
                }
            }

            [HarmonyPatch(typeof(SEMan), nameof(SEMan.Internal_AddStatusEffect))]
            public static class AddStatusEffectToPlayer
            {
                [UsedImplicitly]
                private static bool Prepare() => OtherMods.Jewelcrafting;

                [UsedImplicitly]
                private static void Postfix(int nameHash)
                {
                    if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                    var player = Player.m_localPlayer;
                    if (player is null || player.m_seman is null || ZNet.instance is null) return;

                    if (API.IsJewelryEquipped(player, "$jc_necklace_blueish"))
                        if (nameHash == ComfortTweaks.restingHash)
                            player.m_seman.AddStatusEffect(comfortableSatiationHash);
                }
            }

            [HarmonyPatch(typeof(SEMan), nameof(SEMan.RemoveStatusEffect), typeof(int), typeof(bool))]
            public static class RemoveStatusEffectsFromPlayer
            {
                [UsedImplicitly]
                private static bool Prepare() => OtherMods.Jewelcrafting;

                [UsedImplicitly]
                private static void Postfix(int nameHash)
                {
                    if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                    if (nameHash == ComfortTweaks.restingHash)
                        Player.m_localPlayer.m_seman.RemoveStatusEffect(comfortableSatiationHash);
                }
            }

            public class NotHungry : StatusEffect
            {
            }

            public static void blueishNecklaceEffect(ref List<StatusEffect> statusEffects)
            {
                StatusEffect notHungry = ScriptableObject.CreateInstance<NotHungry>();
                notHungry.name = "comfortableSatiation";
                notHungry.m_name = "Comfortable Satiation";
                notHungry.m_nameHash = comfortableSatiationHash;
                notHungry.m_icon = blueishNecklaceIcon;
                notHungry.m_tooltip = "You're comfortably satiated. Your food timer wont decrease while resting.";
                statusEffects.Add(notHungry);
            }
        }
    }
}
