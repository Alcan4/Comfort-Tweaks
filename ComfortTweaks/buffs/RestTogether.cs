using System;
using System.Collections.Generic;
using Groups;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace ComfortTweaks.buffs;

[HarmonyPatch(typeof(SEMan), nameof(SEMan.Internal_AddStatusEffect))]
public static class AddStatusEffectsToPlayer
{
    [UsedImplicitly]
    private static bool Prepare() => OtherMods.Groups;

    internal static readonly int RestTogetherHash = "restTogether".GetStableHashCode();

    private static void Postfix(SEMan __instance, int nameHash)
    {
        // Every character's status effects go through here; only the local player's Resting matters.
        if (nameHash != ComfortTweaks.restingHash || !API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
        var player = Player.m_localPlayer;
        if (player == null || __instance != player.m_seman) return;
        if (!ComfortTweaks.enableGroupBuff.Value || ZNet.instance is null || API.GroupPlayers().Count < 1) return;
        double needed = Math.Max(1, Math.Floor(API.GroupPlayers().Count * (ComfortTweaks.nearbyGroupMembers.Value / 100f)));
        if (Utils.GetNearbyGroupMembers(player, ComfortTweaks.nearbyGroupRadius.Value).Count >= needed
            && player.m_nearFireTimer > 0 && player.IsSafeInHome())
            player.m_seman.AddStatusEffect(RestTogetherHash, false, 0, 0f);
    }
}

[HarmonyPatch(typeof(SEMan), nameof(SEMan.RemoveStatusEffect), typeof(int), typeof(bool))]
public static class RemoveStatusEffectsFromPlayer
{
    [UsedImplicitly]
    private static bool Prepare() => OtherMods.Groups;

    private static void Postfix(SEMan __instance, int nameHash)
    {
        if (nameHash != ComfortTweaks.restingHash || !API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
        // Was a NullReferenceException when Resting ended with no local player (logout, death screen).
        var player = Player.m_localPlayer;
        if (player != null && __instance == player.m_seman)
            player.m_seman.RemoveStatusEffect(AddStatusEffectsToPlayer.RestTogetherHash);
    }
}

[HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.CalculateComfortLevel), typeof(Player))]
public static class RaiseComfortIfRestingTogether
{
    [UsedImplicitly]
    private static bool Prepare() => OtherMods.Groups;

    private static void Postfix(Player player, ref int __result)
    {
        if (!ComfortTweaks.isEnabled.Value || !ComfortTweaks.enableGroupBuff.Value || !API.IsLoaded()) return;
        if (player.m_seman.HaveStatusEffect(AddStatusEffectsToPlayer.RestTogetherHash))
            __result += ComfortTweaks.nearbyGroupComfort.Value;
    }
}

public class RestTogether : StatusEffect
{
}

public static class RestTogetherEffects
{
    public static void restTogetherEffect([NotNull] ref List<StatusEffect> statusEffects)
    {
        if (!API.IsLoaded() || !ComfortTweaks.isEnabled.Value) return;
        StatusEffect restTogether = ScriptableObject.CreateInstance<RestTogether>();
        restTogether.m_name = "Resting Together";
        restTogether.name = "restTogether";
        restTogether.m_nameHash = AddStatusEffectsToPlayer.RestTogetherHash;
        restTogether.m_icon = Utils.loadSprite("restTogether.png", 64, 64);
        restTogether.m_tooltip = $"Resting with group members gives you {ComfortTweaks.nearbyGroupComfort.Value} bonus comfort!";
        statusEffects.Add(restTogether);
    }
}
