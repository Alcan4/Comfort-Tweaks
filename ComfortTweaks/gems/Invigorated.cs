using HarmonyLib;
using JetBrains.Annotations;
using Jewelcrafting;

namespace ComfortTweaks.gems;

public static class Invigorated
{
    [PublicAPI]
    public struct Config
    {
        [InverseMultiplicativePercentagePower] public float Power;
    }

    [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.UpdateTTL))]
    public static class IncreaseRestedStaminaRegeneration
    {
        [UsedImplicitly]
        private static bool Prepare() => OtherMods.Jewelcrafting;

        [UsedImplicitly]
        private static void Postfix(SE_Rested __instance)
        {
            if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
            __instance.m_staminaRegenMultiplier = ComfortTweaks.staminaRegenMultiplierPercent.Value/100f + Player.m_localPlayer.GetEffectPower<Config>("Invigorated").Power / 100f;
            if (ComfortTweaks.IsDebug)
                ComfortTweaks.logger.LogDebug("Invigorated: " + Player.m_localPlayer.GetEffectPower<Config>("Invigorated").Power);
        }
    }
}
