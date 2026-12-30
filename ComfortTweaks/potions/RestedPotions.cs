using System;
using BepInEx.Configuration;
using HarmonyLib;
using ItemManager;
using JetBrains.Annotations;
using UnityEngine;

#pragma warning disable CS0162

namespace ComfortTweaks.potions
{
    public static class RestedPotionsSetup
    {
        public static void initRestedPotions(AssetBundle assets)
        {
            if (!ComfortTweaks.isEnabled.Value) return;
            Item smallRestedPotion = new(assets, "ct_campfireinabottle");
            smallRestedPotion.Crafting.Add(CraftingTable.Cauldron, 1);
            smallRestedPotion.RequiredItems.Add("QueensJam", 1);
            var smallShared = smallRestedPotion.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            smallShared.m_consumeStatusEffect.m_nameHash = smallShared.m_name.GetStableHashCode();
            SetupPotion(smallRestedPotion, "ct_campfireinabottle", ComfortTweaks.smallRestedPotionCooldown, ComfortTweaks.smallRestedPotionRestedTime);

            Item mediumRestedPotion = new(assets, "ct_bonfireinabottle");
            mediumRestedPotion["mediumUpgrade"].Crafting.Add(CraftingTable.Cauldron, 2);
            mediumRestedPotion["mediumUpgrade"].RequiredItems.Add("ct_campfireinabottle", 1);
            mediumRestedPotion["mediumUpgrade"].RequiredItems.Add("OnionSoup", 1);
            mediumRestedPotion["mediumScratch"].Crafting.Add(CraftingTable.Cauldron, 2);
            mediumRestedPotion["mediumScratch"].RequiredItems.Add("QueensJam", 1);
            mediumRestedPotion["mediumScratch"].RequiredItems.Add("OnionSoup", 1);
            SetupPotion(mediumRestedPotion, "ct_bonfireinabottle", ComfortTweaks.mediumRestedPotionCooldown, ComfortTweaks.mediumRestedPotionRestedTime);

            Item largeRestedPotion = new(assets, "ct_livingroominabottle");
            largeRestedPotion["largeUpgrade"].Crafting.Add(CraftingTable.Cauldron, 3);
            largeRestedPotion["largeUpgrade"].RequiredItems.Add("ct_bonfireinabottle", 1);
            largeRestedPotion["largeUpgrade"].RequiredItems.Add("BarleyWineBase", 1);
            largeRestedPotion["largeScratch"].Crafting.Add(CraftingTable.Cauldron, 3);
            largeRestedPotion["largeScratch"].RequiredItems.Add("QueensJam", 1);
            largeRestedPotion["largeScratch"].RequiredItems.Add("OnionSoup", 1);
            largeRestedPotion["largeScratch"].RequiredItems.Add("BarleyWineBase", 1);
            largeRestedPotion.Prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_consumeStatusEffect.m_cooldownIcon = true;
            SetupPotion(largeRestedPotion, "ct_livingroominabottle", ComfortTweaks.largeRestedPotionCooldown, ComfortTweaks.largeRestedPotionRestedTime);
        }

        private static void SetupPotion(Item potion, string key, ConfigEntry<int> cooldown, ConfigEntry<int> restedTime)
        {
            var itemData = potion.Prefab.GetComponent<ItemDrop>().m_itemData;
            itemData.m_shared.m_weight = 1;
            itemData.m_shared.m_ammoType = "mead";
            itemData.m_shared.m_consumeStatusEffect.m_category = "restedPotion";
            itemData.m_shared.m_consumeStatusEffect.m_icon = itemData.GetIcon();
            itemData.m_shared.m_consumeStatusEffect.m_name = itemData.m_shared.m_name;

            Utils.ConvertConsumeSEStats<RestedPotion>(potion.Prefab);
            Utils.SEValue(potion, (effect, value) => effect.m_ttl = value, cooldown);
            Utils.SEValue(potion, (effect, value) => effect.m_cooldown = value, cooldown);
            Utils.SEValue(potion, (effect, value) =>
            {
                ((RestedPotion)effect).restedTime = value;
                // Keep the tooltip in sync with the configured rested time.
                effect.m_tooltip = RestedPotion.BuildTooltip(key, value);
            }, restedTime);
        }
    }

    public class RestedPotion : SE_Stats
    {
        public int restedTime;

        public static string BuildTooltip(string potionKey, int seconds) =>
            Localization.instance.Localize($"<color=#00FFEE>${potionKey}_tooltip</color>{Environment.NewLine}$ct_rested: <color=#00FFEE>{seconds / 60}:{seconds % 60:D2}</color>");

        // Comfort level shown/applied for a potion. Guards against "Rested per Comfort" being 0 (was a division by zero).
        private int PotionComfortLevel()
        {
            var perComfort = ComfortTweaks.restedPerComfort.Value;
            if (perComfort <= 0)
                return 1;
            return Math.Max(1, (restedTime - ComfortTweaks.baseRestedTime.Value) / perComfort + 1);
        }

        public override void Setup(Character character)
        {
            if (!ComfortTweaks.isEnabled.Value) return;
            base.Setup(character);
            if (character is not Player player) return;
            Debug.Log("statusEffect: " + character.m_seman.GetStatusEffect(ComfortTweaks.restedHash));
            var comfortLevel = PotionComfortLevel();
            if (player.m_seman.GetStatusEffect(ComfortTweaks.restedHash) is null)
            {
                player.m_comfortLevel = comfortLevel;
                player.m_seman.AddStatusEffect(ComfortTweaks.restedHash, true).m_ttl = restedTime;
            }
            else
            {
                player.m_comfortLevel = comfortLevel;
                player.m_seman.GetStatusEffect(ComfortTweaks.restedHash).m_ttl = restedTime;
                player.m_seman.GetStatusEffect(ComfortTweaks.restedHash).m_time = 0;
                player.Message(MessageHud.MessageType.Center, $"$se_rested_start ($se_rested_comfort:{comfortLevel})");
            }
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.CanConsumeItem))]
    public static class ConsumePotion
    {
        [UsedImplicitly]
        private static void Postfix(Player __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (!ComfortTweaks.isEnabled.Value) return;
            if (ComfortTweaks.IsDebug) ComfortTweaks.logger.LogDebug(item.m_shared.m_name);
            if (item.m_shared.m_consumeStatusEffect is RestedPotion effect)
            {
                if (ComfortTweaks.IsDebug)
                    ComfortTweaks.logger.LogDebug("potion: " + effect.restedTime + "  Buff: " +
                                                  (__instance.m_seman.GetStatusEffect(ComfortTweaks.restedHash)?.m_ttl - __instance.m_seman.GetStatusEffect(ComfortTweaks.restedHash)?.m_time));
                if (__instance.m_seman.GetStatusEffect(ComfortTweaks.restedHash) != null && effect.restedTime <=
                    __instance.m_seman.GetStatusEffect(ComfortTweaks.restedHash).m_ttl - __instance.m_seman.GetStatusEffect(ComfortTweaks.restedHash).m_time)
                {
                    __instance.Message(MessageHud.MessageType.Center, "Theres no need to drink this potion!");
                    __result = false;
                }

                if (__instance.m_seman.GetStatusEffect(ComfortTweaks.restingHash) != null)
                {
                    __instance.Message(MessageHud.MessageType.Center, "You are already resting.");
                    __result = false;
                }
            }
        }
    }
}
