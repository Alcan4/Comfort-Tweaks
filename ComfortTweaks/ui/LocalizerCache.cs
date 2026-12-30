using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LocalizationManager;

namespace ComfortTweaks.ui;

/// <summary>
/// The bundled LocalizationManager re-reads every translation on each Localization.LoadCSV: a Directory.GetFiles over
/// the whole plugins tree and a fresh YAML parse, ~40 times during startup. After the first full load of a language
/// this prefix re-adds the words it already has instead. Falls back to the normal load if anything doesn't match.
/// </summary>
[HarmonyPatch]
internal static class LocalizerCache
{
    private static Dictionary<string, Dictionary<string, string>>? loadedTexts;
    private static ConditionalWeakTable<Localization, string>? languages;
    private static List<WeakReference<Localization>>? objects;
    private static Action<Localization, string>? updateText;

    private static MethodBase? TargetMethod() => AccessTools.DeclaredMethod(typeof(Localizer), "LoadLocalization");

    private static bool Prepare()
    {
        try
        {
            loadedTexts = AccessTools.DeclaredField(typeof(Localizer), "loadedTexts")?.GetValue(null) as Dictionary<string, Dictionary<string, string>>;
            languages = AccessTools.DeclaredField(typeof(Localizer), "localizationLanguage")?.GetValue(null) as ConditionalWeakTable<Localization, string>;
            objects = AccessTools.DeclaredField(typeof(Localizer), "localizationObjects")?.GetValue(null) as List<WeakReference<Localization>>;
            MethodInfo? update = AccessTools.DeclaredMethod(typeof(Localizer), "UpdatePlaceholderText");
            if (update != null)
            {
                updateText = (Action<Localization, string>)Delegate.CreateDelegate(typeof(Action<Localization, string>), update);
            }
        }
        catch (Exception)
        {
            return false;
        }

        // Only patch if this copy of LocalizationManager looks like the one this was written against.
        return TargetMethod() != null && loadedTexts != null && languages != null && objects != null && updateText != null;
    }

    // LoadLocalization is static and its first parameter happens to be named __instance, which Harmony always passes
    // as null to patches of static methods. Take the arguments by position instead.
    private static bool Prefix([HarmonyArgument(0)] Localization localization, [HarmonyArgument(1)] string language)
    {
        if (localization == null || language == null)
        {
            return true;
        }

        if (loadedTexts == null || !loadedTexts.TryGetValue(language, out Dictionary<string, string> texts))
        {
            return true;
        }

        // Same bookkeeping as LoadLocalization, then the words from the first load.
        if (!languages!.Remove(localization))
        {
            objects!.Add(new WeakReference<Localization>(localization));
        }

        languages.Add(localization, language);
        foreach (string key in texts.Keys)
        {
            updateText!(localization, key);
        }

        return false;
    }
}
