using HarmonyLib;
using JetBrains.Annotations;
using Jewelcrafting;

namespace ComfortTweaks.gems
{
    public static class Restless_Legs
    {
        [PublicAPI]
        public struct Config
        {
            [InverseMultiplicativePercentagePower] public float Power;
        }

        [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.UpdateTTL))]
        public static class DecreaseRestedRunStaminaDrain
        {
            [UsedImplicitly]
            private static bool Prepare() => OtherMods.Jewelcrafting;

            [UsedImplicitly]
            private static void Postfix(SE_Rested __instance)
            {
                if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                __instance.m_runStaminaDrainModifier = 0f - (ComfortTweaks.runStaminaDrainModifierPercent.Value / 100f + Player.m_localPlayer.GetEffectPower<Config>("Restless Legs").Power / 100f);
            }
        }
    }
}
