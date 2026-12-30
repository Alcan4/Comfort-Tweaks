using BepInEx.Bootstrap;

namespace ComfortTweaks;

/// <summary>
/// Whether the optional mods are installed. The patches for them are only added when they are, so a game without them
/// is left alone. Both are soft dependencies, so they are always loaded before this mod.
/// </summary>
internal static class OtherMods
{
    public static readonly bool Jewelcrafting = Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.jewelcrafting");
    public static readonly bool Groups = Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.groups");
}
