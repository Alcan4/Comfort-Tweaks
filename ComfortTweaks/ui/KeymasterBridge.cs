using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace ComfortTweaks.ui;

/// <summary>Reflection bridge to Keymaster's hotkey API (from Keymaster's docs/API.md). No hard reference: does nothing without Keymaster.</summary>
internal static class KeymasterBridge
{
    // Typed delegates instead of MethodInfo.Invoke: no object[] or boxing per call, so polling every frame is free.
    private static bool _resolved;
    private static Func<string, string, KeyboardShortcut, string, string, bool>? _register;
    private static Func<string, string, bool>? _isPressed;
    private static Func<string, string, KeyboardShortcut>? _getKey;

    public static bool Available
    {
        get
        {
            Resolve();
            return _register != null;
        }
    }

    public static bool Register(string modGuid, string actionId, KeyboardShortcut defaultKey,
                                string context = "any", string description = "")
    {
        Resolve();
        try
        {
            return _register != null && _register(modGuid, actionId, defaultKey, context, description);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool IsPressed(string modGuid, string actionId) => _isPressed != null && _isPressed(modGuid, actionId);

    public static KeyboardShortcut GetKey(string modGuid, string actionId)
    {
        Resolve();
        return _getKey != null ? _getKey(modGuid, actionId) : KeyboardShortcut.Empty;
    }

    private static void Resolve()
    {
        if (_resolved)
        {
            return;
        }

        _resolved = true;
        if (!Chainloader.PluginInfos.TryGetValue("xyz.alcan.keymaster", out var info) || info.Instance == null)
        {
            return;
        }

        Type? api = info.Instance.GetType().Assembly.GetType("Keymaster.KeymasterApi");
        if (api == null)
        {
            return;
        }

        try
        {
            _register = Bind<Func<string, string, KeyboardShortcut, string, string, bool>>(api, "Register",
                typeof(string), typeof(string), typeof(KeyboardShortcut), typeof(string), typeof(string));
            _isPressed = Bind<Func<string, string, bool>>(api, "IsPressed", typeof(string), typeof(string));
            _getKey = Bind<Func<string, string, KeyboardShortcut>>(api, "GetKey", typeof(string), typeof(string));
        }
        catch (Exception)
        {
            _register = null;
        }
    }

    private static T? Bind<T>(Type api, string name, params Type[] parameters) where T : Delegate
    {
        MethodInfo? method = api.GetMethod(name, parameters);
        return method == null ? null : (T)Delegate.CreateDelegate(typeof(T), method);
    }
}

/// <summary>
/// A Comfort Tweaks hotkey. With Keymaster installed it's registered there (players rebind it in Keymaster) and no
/// config entry is bound, so it isn't listed twice. Without Keymaster it's a normal config entry, as before.
/// A key the player already changed in the config is carried over as the Keymaster default.
/// </summary>
internal sealed class ModHotkey
{
    private readonly string action;
    private readonly ConfigEntry<KeyboardShortcut>? entry;

    private ModHotkey(string action, ConfigEntry<KeyboardShortcut>? entry)
    {
        this.action = action;
        this.entry = entry;
    }

    public bool ViaKeymaster => entry == null;

    public KeyboardShortcut Value => entry != null ? entry.Value : KeymasterBridge.GetKey(ComfortTweaks.ModGuid, action);

    // A hotkey can only go down on a frame where some key or button went down, so most frames stop at one cheap check
    // (Keymaster's IsPressed allocated a little on every call).
    public bool IsDown() => UnityEngine.Input.anyKeyDown &&
                            (entry != null ? entry.Value.IsDown() : KeymasterBridge.IsPressed(ComfortTweaks.ModGuid, action));

    public static ModHotkey Create(ConfigFile config, string section, string key, string action, KeyboardShortcut defaultKey,
        string description, Func<ConfigEntry<KeyboardShortcut>> bindConfig)
    {
        if (KeymasterBridge.Available)
        {
            KeyboardShortcut start = SavedValue(config, section, key) ?? defaultKey;
            if (KeymasterBridge.Register(ComfortTweaks.ModGuid, action, start, "any", description))
            {
                return new ModHotkey(action, null);
            }
        }

        return new ModHotkey(action, bindConfig());
    }

    /// <summary>The value already in the .cfg file for an entry that isn't bound (BepInEx keeps it as orphaned).</summary>
    private static KeyboardShortcut? SavedValue(ConfigFile config, string section, string key)
    {
        try
        {
            PropertyInfo? property = typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (property?.GetValue(config) is Dictionary<ConfigDefinition, string> orphaned &&
                orphaned.TryGetValue(new ConfigDefinition(section, key), out string? raw) && !string.IsNullOrWhiteSpace(raw))
            {
                return KeyboardShortcut.Deserialize(raw);
            }
        }
        catch (Exception)
        {
            // Older BepInEx without OrphanedEntries: fall back to the default key.
        }

        return null;
    }
}
