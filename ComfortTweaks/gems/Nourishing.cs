using HarmonyLib;
using JetBrains.Annotations;
using Jewelcrafting;

namespace ComfortTweaks.gems
{
    public static class Nourishing
    {
        [PublicAPI]
        public struct Config
        {
            [MaxPower] public float Health;
            [MaxPower] public float ComfortRequirement;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.EatFood))]
        public static class GetFoodHealth
        {
            [UsedImplicitly]
            private static bool Prepare() => OtherMods.Jewelcrafting;

            [UsedImplicitly]
            private static void Postfix(Player __instance, ItemDrop.ItemData item, bool __result)
            {
                if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                if (__result &&
                    __instance.m_seman.HaveStatusEffect(ComfortTweaks.restingHash) &&
                    __instance.m_comfortLevel>=Player.m_localPlayer.GetEffectPower<Config>("Nourishing").ComfortRequirement)
                {
                    __instance.Heal(item.m_shared.m_food*Player.m_localPlayer.GetEffectPower<Config>("Nourishing").Health/100f);
                }
            }
        }
    }
}
