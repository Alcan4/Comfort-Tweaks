using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ComfortTweaks.gems.Jewelry;
using Groups;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace ComfortTweaks.buffs
{
    public static class AllBuffs
    {
        public static void Initialize()
        {
        }
    }

    [HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.Awake))]
    public static class addBuffsToDB
    {
        [UsedImplicitly]
        private static bool Prepare() => OtherMods.Jewelcrafting || OtherMods.Groups;

        // ReSharper disable once FieldCanBeMadeReadOnly.Local
        private static List<StatusEffect> statusEffects = new();

        [UsedImplicitly]
        private static void Postfix(ObjectDB __instance)
        {
            if (!ComfortTweaks.isEnabled.Value) return;
            if (API.IsLoaded())
                RestTogetherEffects.restTogetherEffect(ref statusEffects);
            if (Jewelcrafting.API.IsLoaded())
                AllJewelry.comfortableSatiation.blueishNecklaceEffect(ref statusEffects);
            if (statusEffects.Count > 0)
                foreach (var s in statusEffects)
                    __instance.m_StatusEffects.Add(s);
        }
    }

    public static class Utils
    {
        public static List<Player> GetNearbyGroupMembers(Player player, float range, bool includeSelf = false)
        {
            if (!API.IsLoaded()) return null!;
            List<PlayerReference> groupPlayers = API.GroupPlayers();
            List<Player> nearbyPlayers = new();
            Player.GetPlayersInRange(player.transform.position, range, nearbyPlayers);
            nearbyPlayers.RemoveAll(p =>
                !groupPlayers.Contains(PlayerReference.fromPlayer(p)) || (!includeSelf && p == player));
            return nearbyPlayers;
        }

        public static Sprite loadSprite(string name, int width, int height) =>
            Sprite.Create(loadTexture(name), new Rect(0, 0, width, height), Vector2.zero);

        private static Texture2D loadTexture(string name)
        {
            Texture2D texture = new(0, 0);
            texture.LoadImage(ReadEmbeddedFileBytes("icons." + name), false);
            return texture;
        }

        private static byte[] ReadEmbeddedFileBytes(string name)
        {
            using MemoryStream stream = new();
            Assembly.GetExecutingAssembly().GetManifestResourceStream("ComfortTweaks." + name)?.CopyTo(stream);
            return stream.ToArray();
        }
    }
}
