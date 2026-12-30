using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ComfortTweaks.buffs;

/// <summary>
/// A fire that hasn't burned since the world loaded keeps its warmth area switched off, so it isn't in
/// EffectArea.GetAllAreas() when a range setting changes and would light later with the old range. Setting the
/// radius when the area wakes up covers those. It runs once per area, never per frame.
/// </summary>
[HarmonyPatch(typeof(EffectArea), nameof(EffectArea.Awake))]
internal static class FireRangeOnAwake
{
    private static readonly AccessTools.FieldRef<Dictionary<string, ConfigEntry<float>>> FirePieces =
        AccessTools.StaticFieldRefAccess<Dictionary<string, ConfigEntry<float>>>(AccessTools.Field(typeof(ComfortTweaks), "firePieces"));

    private static void Postfix(EffectArea __instance)
    {
        if (!ComfortTweaks.isEnabled.Value || __instance.m_collider is not SphereCollider { name: "FireWarmth" } collider)
        {
            return;
        }

        if (__instance.GetComponentInParent<Piece>() is { } piece && FirePieces().TryGetValue(piece.m_name, out ConfigEntry<float> range))
        {
            collider.radius = range.Value;
        }
    }
}
