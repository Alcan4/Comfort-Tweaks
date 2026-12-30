using HarmonyLib;
using JetBrains.Annotations;
using Jewelcrafting;
using UnityEngine;

namespace ComfortTweaks.gems
{
    public static class Secret_Pocket
    {
        [PublicAPI]
        public struct Config
        {
            [InverseMultiplicativePercentagePower] public float Power;
            [AdditivePower] public float Uncomfort;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetMaxCarryWeight))]
        public static class IncreaseCarryWeight
        {
            [UsedImplicitly]
            private static bool Prepare() => OtherMods.Jewelcrafting;

            [HarmonyPriority(Priority.HigherThanNormal)]
            private static void Postfix(Player __instance, ref float __result)
            {
                if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value || !__instance.m_seman.HaveStatusEffect(ComfortTweaks.restedHash)) return;
                __result += __instance.GetEffectPower<Config>("Secret Pocket").Power;
            }
        }

        [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.CalculateComfortLevel), typeof(Player))]
        public static class ReduceComfortLevel
        {
            [UsedImplicitly]
            private static bool Prepare() => OtherMods.Jewelcrafting;

            [UsedImplicitly]
            private static void Postfix(Player player, ref int __result)
            {
                if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                if (player.m_maxCarryWeight - player.GetEffectPower<Config>("Secret Pocket").Power < player.m_inventory.m_totalWeight)
                    __result -= Mathf.RoundToInt(player.GetEffectPower<Config>("Secret Pocket").Uncomfort);
            }
        }
    }
}
