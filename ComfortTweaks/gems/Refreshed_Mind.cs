using HarmonyLib;
using JetBrains.Annotations;
using Jewelcrafting;

namespace ComfortTweaks.gems
{
    public static class Refreshed_Mind
    {
        [PublicAPI]
        public struct Config
        {
            [InverseMultiplicativePercentagePower] public float Power;
        }

        [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.UpdateTTL))]
        public static class IncreaseRestedXP
        {
            [UsedImplicitly]
            private static bool Prepare() => OtherMods.Jewelcrafting;

            [UsedImplicitly]
            private static void Prefix(SE_Rested __instance)
            {
                if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
                __instance.m_raiseSkillModifier = ComfortTweaks.raiseSkillModifier.Value + Player.m_localPlayer.GetEffectPower<Config>("Refreshed Mind").Power / 100f;
            }
        }
    }
}
