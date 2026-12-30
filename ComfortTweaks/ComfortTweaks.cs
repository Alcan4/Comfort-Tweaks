using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ComfortTweaks.buffs;
using ComfortTweaks.gems;
using ComfortTweaks.gems.Jewelry;
using ComfortTweaks.potions;
using ComfortTweaks.ui;
using HarmonyLib;
using ServerSync;
using UnityEngine;
using LocalizationManager;

#region disableWarnings

// ReSharper disable FormatStringProblem
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
// ReSharper disable ConvertToConstant.Local
#pragma warning disable CS0162
#pragma warning disable IDE0051 //Remove unused private members

#endregion

namespace ComfortTweaks;

[BepInPlugin(guid, modname, version)]
[BepInIncompatibility("org.bepinex.plugins.valheim_plus")]
[BepInDependency("org.bepinex.plugins.jewelcrafting", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("org.bepinex.plugins.groups", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("xyz.alcan.keymaster", BepInDependency.DependencyFlags.SoftDependency)]
public class ComfortTweaks : BaseUnityPlugin
{
    private const string guid = "xyz.alcan.comfortcalc";
    internal const string ModGuid = guid;
    private const string modname = "Comfort Tweaks";
    public const string version = "3.4.1";

    private readonly ConfigSync configSync = new(guid)
        { CurrentVersion = version, MinimumRequiredVersion = version, DisplayName = modname };

    private readonly Dictionary<string, int> _configOrderCount = new();
    private static ComfortTweaks mod = null!;
    public static ManualLogSource logger = null!;

    #region ConfigEntrys

    public static ConfigEntry<bool> isEnabled = null!;
    private static ConfigEntry<bool> isLocked = null!;
    internal static ConfigEntry<int> comfortRadius = null!;
    internal static ConfigEntry<bool> highlightComfortPieces = null!;
    internal static ConfigEntry<Color> highlightColor = null!;
    internal static ConfigEntry<bool> showRangeRing = null!;
    internal static ConfigEntry<Color> ringColor = null!;
    internal static ConfigEntry<bool> ringThroughGround = null!;
    internal static ConfigEntry<bool> showRestBlockers = null!;
    internal static ModHotkey heatmapHotkey = null!;
    internal static ConfigEntry<int> heatmapRadius = null!;
    internal static ConfigEntry<float> heatmapCellSize = null!;
    internal static ConfigEntry<bool> heatmapShelterCheck = null!;
    internal static ConfigEntry<Color> heatmapLowColor = null!;
    internal static ConfigEntry<Color> heatmapHighColor = null!;
    internal static ConfigEntry<Color> heatmapBestColor = null!;
    internal static ConfigEntry<bool> heatmapHighlightBest = null!;
    internal static ConfigEntry<bool> showBuildPreview = null!;
    internal static ConfigEntry<int> targetComfort = null!;
    internal static ConfigEntry<bool> quietFrames = null!;
    internal static ConfigEntry<bool> heatmapShowNumbers = null!;
    internal static ConfigEntry<bool> heatmapShowNoFire = null!;
    internal static ConfigEntry<Color> heatmapNoFireBorder = null!;
    internal static ConfigEntry<Color> heatmapNoRoofBorder = null!;
    private static ConfigEntry<bool> showComfortBreakdown = null!;
    private static ConfigEntry<bool> showPieces = null!;
    internal static ConfigEntry<int> showPiecesLocationX = null!;
    internal static ConfigEntry<int> showPiecesLocationY = null!;
    internal static ConfigEntry<bool> ignoreShelter = null!;
    internal static ConfigEntry<Color> showPiecesFontColor = null!;
    internal static ConfigEntry<int> showPiecesFontSize = null!;
    internal static ModHotkey showPiecesHotkey = null!;
    private static ConfigEntry<int> updateInterval = null!;
    internal static ConfigEntry<bool> showOnlyInShelter = null!;
    internal static ConfigEntry<bool> showGainedComfortPieces = null!;
    internal static ConfigEntry<bool> showMissingComfortPieces = null!;
    internal static ConfigEntry<bool> showKnownComfortPieces = null!;
    internal static ConfigEntry<Color> missingPiecesFontColor = null!;

    //SE_Cozy
    private static ConfigEntry<int> restedDelay = null!;
    private static ConfigEntry<int> cozyStaminaRegenMultiplierPercent = null!;
    private static ConfigEntry<int> cozyHealthRegenMultiplierPercent = null!;
    private static ConfigEntry<int> cozyEitrRegenMultiplierPercent = null!;

    //SE_Rested
    public static ConfigEntry<int> baseRestedTime = null!;
    public static ConfigEntry<int> restedPerComfort = null!;
    public static ConfigEntry<float> raiseSkillModifier = null!;
    public static ConfigEntry<int> staminaRegenMultiplierPercent = null!;
    public static ConfigEntry<int> runStaminaDrainModifierPercent = null!; //NEGATIVE
    private static ConfigEntry<int> jumpStaminaDrainModifierPercent = null!; //NEGATIVE
    private static ConfigEntry<int> healthRegenMultipierPercent = null!;
    private static ConfigEntry<int> eitrRegenMultipierPercent = null!;
    private static ConfigEntry<float> damageModifier = null!;
    private static ConfigEntry<int> addMaxCarryWeight = null!;
    private static ConfigEntry<float> speedModifier = null!;

    private static ConfigEntry<bool> stayRested = null!;
    private static ConfigEntry<int> restedWarningSeconds = null!;

    //Rested Teleport Changes
    private static ConfigEntry<bool> removeRestedOnTeleport = null!;
    private static ConfigEntry<int> teleportCost = null!;
    private static ConfigEntry<int> teleportCostDistance = null!;
    private static ConfigEntry<bool> blockTeleport = null!;

    //enable Recipes
    private static ConfigEntry<bool> enableMaypole = null!;
    private static ConfigEntry<bool> enableYuletree = null!;
    private static ConfigEntry<bool> enableJackoturnip = null!;

    //Potions
    public static ConfigEntry<int> smallRestedPotionRestedTime = null!;
    public static ConfigEntry<int> smallRestedPotionCooldown = null!;
    public static ConfigEntry<int> mediumRestedPotionRestedTime = null!;
    public static ConfigEntry<int> mediumRestedPotionCooldown = null!;
    public static ConfigEntry<int> largeRestedPotionRestedTime = null!;
    public static ConfigEntry<int> largeRestedPotionCooldown = null!;

    //Buffs
    public static ConfigEntry<bool> enableGroupBuff = null!;
    public static ConfigEntry<int> nearbyGroupMembers = null!;
    public static ConfigEntry<int> nearbyGroupRadius = null!;
    public static ConfigEntry<int> nearbyGroupComfort = null!;

    //Fire
    private static readonly Dictionary<string, ConfigEntry<float>> firePieces = new();
    private static readonly Dictionary<string, HashSet<GameObject>> firePrefabs = new();

    //Comfort piece configs, created once per prefab name so world reloads don't stack SettingChanged handlers
    private static readonly Dictionary<string, ConfigEntry<int>> comfortConfigs = new();
    private static readonly Dictionary<string, ConfigEntry<Piece.ComfortGroup>> comfortGroupConfigs = new();

    //hidden configs
    private static ConfigEntry<bool> isVisible = null!;
    private static bool panelVisible;

    #endregion

    #region Internal

#if DEBUG
    public const bool IsDebug = true;
#endif
#if !DEBUG
    public const bool IsDebug = false;
#endif

    internal static readonly List<Piece> gainedComfortPieces = [];
    internal static readonly List<Piece> missingComfortPieces = [];

    private static readonly Dictionary<string, Piece> allComfortPieces = new();
    private static readonly HashSet<Piece> comfortPieceSet = [];

    private static readonly Regex regex = new(@"[=\n\t\\""\'\[\]]*");
    private static Localization? _english;

    /// <summary>English names for config keys. Reuses the game's own Localization when it's already English instead of building a second one (~350 ms).</summary>
    private static Localization english => _english ??= Localization.instance != null && Localization.instance.GetSelectedLanguage() == "English"
        ? Localization.instance
        : ItemManager.LocalizationCache.ForLanguage("English");
    private static float nextRestedWarningCheck;
    private static bool restedWarningShown;
    private static float teleportDistance;

    public static readonly int restedHash = "Rested".GetStableHashCode();
    public static readonly int restingHash = "Resting".GetStableHashCode();
    private static int order = 1;

    #endregion

    private void Awake()
    {
        mod = this;
        logger = Logger;
        if (IsDebug) logger.LogDebug("loaded");
        Config.SaveOnConfigSet = false;

        Localizer.Load();
        Localization.Initialize();

        #region Configs

        #region Modoptions

        isEnabled = config("1. Mod Options", "Mod Enabled", true,
            new ConfigDescription("If the mod is enabled", null, new ConfigurationManagerAttributes { Category = "01 - Mod options", Order = order++ }));
        isLocked = config("1. Mod Options", "Config Locked", true,
            new ConfigDescription("The configuration is locked and may not be changed by clients. Only active for servers.", null,
                new ConfigurationManagerAttributes { Category = "01 - Mod options", Order = order++ }));
        configSync.AddLockingConfigEntry(isLocked);

        #endregion

        #region ComfortLogic -- Transpiler

        comfortRadius = config("2. Resting", "Comfort Range", 10,
            new ConfigDescription("Range of comfort detection", new AcceptableValueRange<int>(10, 100), new ConfigurationManagerAttributes { Category = "02 - Comfort Logic", Order = order++ }));
        ignoreShelter = config("2. Resting", "Ignore Shelter", false,
            new ConfigDescription("Dont require shelter for comfort bonus pieces (You still need to sit)", null,
                new ConfigurationManagerAttributes { Category = "02 - Comfort Logic", Order = order++ }));

        #endregion

        #region RestedLogic

        //SE_COZY
        restedDelay = config("2. Resting", "Rested Delay", 20,
            new ConfigDescription("Seconds resting before rested", new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        restedDelay.SettingChanged += SeCozySettingChanged;
        cozyStaminaRegenMultiplierPercent = config("2. Resting", "Stamina Regen Multiplier Percent", 400,
            new ConfigDescription("Stamina Regen Multiplier while Resting", new AcceptableValueRange<int>(0, 1000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        cozyStaminaRegenMultiplierPercent.SettingChanged += SeCozySettingChanged;
        cozyHealthRegenMultiplierPercent = config("2. Resting", "Health Regen Multiplier Percent", 300,
            new ConfigDescription("Health Regen Multiplier while Resting", new AcceptableValueRange<int>(0, 1000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        cozyHealthRegenMultiplierPercent.SettingChanged += SeCozySettingChanged;
        cozyEitrRegenMultiplierPercent = config("2. Resting", "Eitr Regen Multiplier Percent", 300,
            new ConfigDescription("Eitr Regen Multiplier while Resting", new AcceptableValueRange<int>(0, 1000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        cozyEitrRegenMultiplierPercent.SettingChanged += SeCozySettingChanged;

        //SE_RESTED
        baseRestedTime = config("3. Rested Buff", "Base Rested Time", 480,
            new ConfigDescription("Rested time at minimum comfort in seconds", new AcceptableValueRange<int>(0, 3000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        baseRestedTime.SettingChanged += SeRestedSettingChanged;
        restedPerComfort = config("3. Rested Buff", "Rested per Comfort", 60,
            new ConfigDescription("Seconds Rested time per Comfort Level", new AcceptableValueRange<int>(0, 3000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        restedPerComfort.SettingChanged += SeRestedSettingChanged;
        raiseSkillModifier = config("3. Rested Buff", "XP Multiplier", 0.5f,
            new ConfigDescription("How much extra experience you gain while rested. 0.5 is 1.5x", new AcceptableValueRange<float>(0f, 100f),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        raiseSkillModifier.SettingChanged += SeRestedSettingChanged;
        staminaRegenMultiplierPercent = config("3. Rested Buff", "Stamina Regen %", 200,
            new ConfigDescription("How fast your Stamina bar fills when regeneration starts. 100 is 1x, 200 is 2x etc", new AcceptableValueRange<int>(100, 1000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        staminaRegenMultiplierPercent.SettingChanged += SeRestedSettingChanged;
        runStaminaDrainModifierPercent = config("3. Rested Buff", "Run Stamina Drain Modifier %", 0,
            new ConfigDescription("Decreased Stamina Use for running", new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        runStaminaDrainModifierPercent.SettingChanged += SeRestedSettingChanged;
        jumpStaminaDrainModifierPercent = config("3. Rested Buff", "Jump Stamina Drain Modifier %", 0,
            new ConfigDescription("Decreased Stamina Use for jumping", new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        jumpStaminaDrainModifierPercent.SettingChanged += SeRestedSettingChanged;
        healthRegenMultipierPercent = config("3. Rested Buff", "Health Regen %", 150,
            new ConfigDescription("How much HP you regenerate. 100 is normal regeneration, 200 is 2x etc", new AcceptableValueRange<int>(100, 3000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        healthRegenMultipierPercent.SettingChanged += SeRestedSettingChanged;
        eitrRegenMultipierPercent = config("3. Rested Buff", "Eitr Regen %", 200,
            new ConfigDescription("How much Eitr you regenerate. 100 is normal regeneration, 200 is 2x etc", new AcceptableValueRange<int>(100, 3000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        eitrRegenMultipierPercent.SettingChanged += SeRestedSettingChanged;
        damageModifier = config("3. Rested Buff", "Damage Modifier", 1f,
            new ConfigDescription("How much Damage you do while rested. 1 is 1x, 2 is 2x etc", new AcceptableValueRange<float>(1f, 100f),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        damageModifier.SettingChanged += SeRestedSettingChanged;
        addMaxCarryWeight = config("3. Rested Buff", "Added Max Carry Weight", 0,
            new ConfigDescription("Maximum Carry Weight added while rested", new AcceptableValueRange<int>(0, 1000),
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        addMaxCarryWeight.SettingChanged += SeRestedSettingChanged;
        speedModifier = config("3. Rested Buff", "Run Speed Modifier", 0f, new ConfigDescription("How fast you run while rested. 1 is 100% faster, 2 is 2x etc",
            new AcceptableValueRange<float>(0f, 2f),
            new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        speedModifier.SettingChanged += SeRestedSettingChanged;
        stayRested = config("3. Rested Buff", "Stay Rested between Sessions", false,
            new ConfigDescription("Save Rested buff on Logout", null, new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }));
        restedWarningSeconds = config("3. Rested Buff", "Rested Warning Seconds", 60,
            new ConfigDescription("Show an alert when this many seconds of Rested are left. 0 turns the warning off.",
                new AcceptableValueRange<int>(0, 600), new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }), false);
        showComfortBreakdown = config("3. Rested Buff", "Show Comfort Breakdown", true,
            new ConfigDescription("Show where your comfort comes from in the Rested entry under Active effects", null,
                new ConfigurationManagerAttributes { Category = "03 - Rested Logic", Order = order++ }), false);

        //Teleport Costs
        removeRestedOnTeleport = config("4. Teleport", "Lose Rested buff when teleporting", false,
            new ConfigDescription("Lose Rested buff time when teleporting", null, new ConfigurationManagerAttributes { Category = "04 - Teleport", Order = order++ }));
        teleportCost = config("4. Teleport", "Teleport Cost", 6,
            new ConfigDescription("Rested time in seconds that gets used to teleport set distance - 0 is all", new AcceptableValueRange<int>(0, 6000),
                new ConfigurationManagerAttributes { Category = "04 - Teleport", Order = order++ }));
        teleportCostDistance = config("4. Teleport", "Teleport Distance for Cost", 10,
            new ConfigDescription("Distance in Meter that is used for Teleport Cost", new AcceptableValueRange<int>(1, 1000),
                new ConfigurationManagerAttributes { Category = "04 - Teleport", Order = order++ }));
        blockTeleport = config("4. Teleport", "Block teleport if not rested enough", false,
            new ConfigDescription("Block the player from teleporting if rested time is not enough to pay tax " +
                                  "(otherwise youll be able to teleport regardless if youre rested or not but you will arrive unrested if youre not rested for long enough", null,
                new ConfigurationManagerAttributes { Category = "04 - Teleport", Order = order++ }));

        #endregion

        #region ComfortList

        showPieces = config("5. Comfort Pieces List", "Show Comfort Pieces List", false,
            new ConfigDescription("Show the comfort pieces List", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }));
        showOnlyInShelter = config("5. Comfort Pieces List", "Show Comfort Pieces List only in Shelter", false,
            new ConfigDescription("Only Shows and the List while in shelter (should reduce lag)", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }));
        showGainedComfortPieces = config("5. Comfort Pieces List", "Show Gained Comfort Pieces", true,
            new ConfigDescription("Show the comfort pieces that are currently providing comfort", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }));
        showPiecesLocationX = config("5. Comfort Pieces List", "X Value", 2,
            new ConfigDescription("X value in % of the Screen from Top Left", new AcceptableValueRange<int>(0, 100),
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }),
            false, true);
        showPiecesLocationY = config("5. Comfort Pieces List", "Y Value", 35,
            new ConfigDescription("Y value in % of the Screen from Top Left", new AcceptableValueRange<int>(0, 100),
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }),
            false, true);
        showPiecesFontColor = config("5. Comfort Pieces List", "Font Color", Color.white,
            new ConfigDescription("Font color of the Comfort Pieces List", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        showPiecesFontSize = config("5. Comfort Pieces List", "Font Size", 24,
            new ConfigDescription("Font size", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        showPiecesHotkey = ModHotkey.Create(Config, "5. Comfort Pieces List", "Toggle Visibility", "Comfort panel",
            new KeyboardShortcut(KeyCode.F6), "Show/Hide the list of comfort pieces",
            () => config("5. Comfort Pieces List", "Toggle Visibility", new KeyboardShortcut(KeyCode.F6),
            new ConfigDescription("Show/Hide the list of comfort pieces", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false));
        highlightComfortPieces = config("5. Comfort Pieces List", "Highlight Comfort Pieces", true,
            new ConfigDescription("While the list is open, make the pieces that give you comfort glow", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        highlightColor = config("5. Comfort Pieces List", "Highlight Colour", new Color(1f, 0.72f, 0.3f, 1f),
            new ConfigDescription("Glow colour for pieces that give comfort", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        showRangeRing = config("5. Comfort Pieces List", "Show Comfort Range Ring", true,
            new ConfigDescription("While the list is open, show the comfort range as a ring on the ground", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        ringColor = config("5. Comfort Pieces List", "Ring Colour", new Color(1f, 0.72f, 0.3f, 0.55f),
            new ConfigDescription("Colour of the comfort range ring (alpha sets how see-through it is)", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        ringThroughGround = config("5. Comfort Pieces List", "Show Ring Through Ground", true,
            new ConfigDescription("Also draw a fainter copy of the ring through terrain and walls, so it doesn't vanish on slopes", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        showRestBlockers = config("5. Comfort Pieces List", "Show What Blocks Resting", true,
            new ConfigDescription("Show a line under the comfort number saying why pieces don't count or why you can't rest (no fire, enemies, not in shelter...)", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        targetComfort = config("5. Comfort Pieces List", "Target Comfort", 0,
            new ConfigDescription("Comfort level you're aiming for. The panel then suggests which missing pieces get you there. 0 turns it off", new AcceptableValueRange<int>(0, 40),
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        showBuildPreview = config("5. Comfort Pieces List", "Show Build Preview", true,
            new ConfigDescription("While placing a comfort piece, show under the crosshair how much comfort it would add where you stand", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);
        updateInterval = config("5. Comfort Pieces List", "List update interval", 3,
            new ConfigDescription("Seconds between safety rescans of the open list (at least 10). Built or removed pieces, moving, fires and shelter changes update it right away", new AcceptableValueRange<int>(1, 100), new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }));

        heatmapHotkey = ModHotkey.Create(Config, "8. Comfort Heatmap", "Toggle Heatmap", "Comfort heatmap",
            new KeyboardShortcut(KeyCode.F7), "Show/Hide floor tiles coloured by the comfort you'd get standing there",
            () => config("8. Comfort Heatmap", "Toggle Heatmap", new KeyboardShortcut(KeyCode.F7),
            new ConfigDescription("Show/Hide floor tiles coloured by the comfort you'd get standing there", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false));
        heatmapRadius = config("8. Comfort Heatmap", "Heatmap Radius", 20,
            new ConfigDescription("How far around you the heatmap reaches, in metres", new AcceptableValueRange<int>(5, 40),
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapCellSize = config("8. Comfort Heatmap", "Heatmap Tile Size", 1f,
            new ConfigDescription("Size of each tile in metres. Smaller is more detailed but takes longer to fill in", new AcceptableValueRange<float>(0.5f, 4f),
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapShelterCheck = config("8. Comfort Heatmap", "Heatmap Checks Shelter", true,
            new ConfigDescription("Tiles that aren't sheltered show base comfort only, like in game. Off is faster but treats every tile as sheltered", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapLowColor = config("8. Comfort Heatmap", "Heatmap Low Colour", new Color(0.85f, 0.2f, 0.15f, 0.35f),
            new ConfigDescription("Colour for the lowest comfort (alpha sets how see-through it is)", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapHighColor = config("8. Comfort Heatmap", "Heatmap High Colour", new Color(0.3f, 0.85f, 0.3f, 0.35f),
            new ConfigDescription("Colour for high comfort", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapShowNumbers = config("8. Comfort Heatmap", "Show Comfort Numbers", false,
            new ConfigDescription("Write the comfort level on each tile", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapShowNoFire = config("8. Comfort Heatmap", "Mark Tiles Without Fire", true,
            new ConfigDescription("Give tiles with no fire close enough to rest a border", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapNoFireBorder = config("8. Comfort Heatmap", "No Fire Border Colour", new Color(0f, 0f, 0f, 0.85f),
            new ConfigDescription("Border colour for tiles with no fire nearby", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapNoRoofBorder = config("8. Comfort Heatmap", "No Roof Border Colour", new Color(1f, 1f, 1f, 0.85f),
            new ConfigDescription("Border colour for tiles that aren't sheltered. Needs 'Heatmap Checks Shelter'", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapHighlightBest = config("8. Comfort Heatmap", "Highlight Best Spot", false,
            new ConfigDescription("Colour the tiles with the highest comfort in range with the best spot colour instead of the gradient", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);
        heatmapBestColor = config("8. Comfort Heatmap", "Heatmap Best Spot Colour", new Color(1f, 0.72f, 0.3f, 0.5f),
            new ConfigDescription("Colour for the best spot when 'Highlight Best Spot' is on", null,
                new ConfigurationManagerAttributes { Category = "08 - Comfort Heatmap", Order = order++ }), false);

        showMissingComfortPieces = config("6. Missing Comfort Pieces", "Show Missing Comfort Pieces", true,
            new ConfigDescription("Lists comfort pieces you dont have the comfort from", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }));
        showKnownComfortPieces = config("6. Missing Comfort Pieces", "Show Only Known Missing Comfort Pieces", true,
            new ConfigDescription("Lists only unlocked comfort pieces you're able to build but dont have the comfort from", null,
                new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }));
        missingPiecesFontColor = config("6. Missing Comfort Pieces", "Missing Pieces Font Color", Color.red,
            new ConfigDescription("Font color of the Missing Pieces List", null, new ConfigurationManagerAttributes { Category = "05 - Comfort List", Order = order++ }), false);

        #endregion

        #region RECIPES

        enableMaypole = config("7. Enable Pieces", "Force enable Maypole", false,
            new ConfigDescription("Make Maypole buildable", null, new ConfigurationManagerAttributes { Category = "06 - Enable Pieces", Order = order++ }));
        enableMaypole.SettingChanged += (_, _) => SetSeasonalPieceEnabled("piece_maypole", enableMaypole.Value);
        enableYuletree = config("7. Enable Pieces", "Force enable Yule Tree", false,
            new ConfigDescription("Make Yule Tree buildable", null, new ConfigurationManagerAttributes { Category = "06 - Enable Pieces", Order = order++ }));
        enableYuletree.SettingChanged += (_, _) => SetSeasonalPieceEnabled("piece_xmastree", enableYuletree.Value);
        enableJackoturnip = config("7. Enable Pieces", "Force enable Jack o Turnip", false,
            new ConfigDescription("Make Jack o' Turnip buildable", null, new ConfigurationManagerAttributes { Category = "06 - Enable Pieces", Order = order++ }));
        enableJackoturnip.SettingChanged += (_, _) => SetSeasonalPieceEnabled("piece_jackoturnip", enableJackoturnip.Value);

        #endregion

        #region Potions

        smallRestedPotionRestedTime = config("Campfire in a Bottle", "Rested time", baseRestedTime.Value,
            new ConfigDescription("Potion use rested Time in seconds", new AcceptableValueRange<int>(1, 6000), new ConfigurationManagerAttributes { Category = "07 - Potions", Order = order++ }));
        smallRestedPotionCooldown = config("Campfire in a Bottle", "Potion cooldown", 1,
            new ConfigDescription("Potion use cooldown time in seconds", new AcceptableValueRange<int>(1, 6000), new ConfigurationManagerAttributes { Category = "07 - Potions", Order = order++ }));

        mediumRestedPotionRestedTime = config("Bonfire in a Bottle", "Rested time", baseRestedTime.Value + restedPerComfort.Value * 5,
            new ConfigDescription("Potion use rested Time in seconds", new AcceptableValueRange<int>(1, 6000), new ConfigurationManagerAttributes { Category = "07 - Potions", Order = order++ }));
        mediumRestedPotionCooldown = config("Bonfire in a Bottle", "Potion cooldown", 1,
            new ConfigDescription("Potion use cooldown time in seconds", new AcceptableValueRange<int>(1, 6000), new ConfigurationManagerAttributes { Category = "07 - Potions", Order = order++ }));

        largeRestedPotionRestedTime = config("Livingroom in a Bottle", "Rested time", baseRestedTime.Value + restedPerComfort.Value * 10,
            new ConfigDescription("Potion use rested Time in seconds", new AcceptableValueRange<int>(1, 6000), new ConfigurationManagerAttributes { Category = "07 - Potions", Order = order++ }));
        largeRestedPotionCooldown = config("Livingroom in a Bottle", "Potion cooldown", 1,
            new ConfigDescription("Potion use cooldown time in seconds", new AcceptableValueRange<int>(1, 6000), new ConfigurationManagerAttributes { Category = "07 - Potions", Order = order++ }));

        #endregion

        #region Buffs

        enableGroupBuff = config("9. Buffs", "Enable Group Buff", false,
            new ConfigDescription("Gain Bonus Comfort when resting Together?", null, new ConfigurationManagerAttributes { Category = "08 - Buffs", Order = order++ }));
        nearbyGroupRadius = config("9. Buffs", "Rest Together Radius", 4,
            new ConfigDescription("Range at which group members count as resting together", new AcceptableValueRange<int>(1, 100),
                new ConfigurationManagerAttributes { Category = "08 - Buffs", Order = order++ }));
        nearbyGroupMembers = config("9. Buffs", "Rest Together Group Percent", 50,
            new ConfigDescription("Percentage of Party (rounded down, minimum 2 people) that has to be resting together",
                new AcceptableValueRange<int>(0, 100), new ConfigurationManagerAttributes { Category = "08 - Buffs", Order = order++ }), true, true);
        nearbyGroupComfort = config("9. Buffs", "Rest Together Group Comfort", 2,
            new ConfigDescription("Comfort provided by resting together", new AcceptableValueRange<int>(0, 10), new ConfigurationManagerAttributes { Category = "08 - Buffs", Order = order++ }));

        #endregion

        quietFrames = Config.Bind("x. Advanced Options", "Wait For Quiet Frames", true,
            new ConfigDescription("Timed checks (list rescans, heatmap refreshes) wait for a frame that isn't already slow, and never start two in the same frame. Each waits at most 5 seconds. Hotkeys and settings never wait", null,
                new ConfigurationManagerAttributes { Category = "x. Advanced Options", Order = order++ }));
        isVisible = Config.Bind("x. Advanced Options", "Value of Hotkey toggle (showing/not showing)", false,
            new ConfigDescription("Saves the Value of Hotkey Toggle", null, new ConfigurationManagerAttributes { Browsable = false, Category = "Hidden", Order = 9999 }));
        panelVisible = isVisible.Value;

        #endregion

        if (Jewelcrafting.API.IsLoaded())
        {
            AllGems.Initialize();
            AllJewelry.Initialize();
        }

        AllPotions.Initialize();
        if (Groups.API.IsLoaded())
            AllBuffs.Initialize();
        foreach (var entry in new ConfigEntryBase[]
                 {
                     heatmapRadius, heatmapCellSize, heatmapShelterCheck, heatmapLowColor, heatmapHighColor, heatmapBestColor, heatmapHighlightBest,
                     heatmapShowNumbers, heatmapShowNoFire, heatmapNoFireBorder, heatmapNoRoofBorder, comfortRadius, ignoreShelter
                 })
        {
            OnChange(entry, (_, _) => ComfortHeatmap.Invalidate());
        }

        foreach (var entry in new ConfigEntryBase[]
                 {
                     comfortRadius, ignoreShelter, showGainedComfortPieces, showMissingComfortPieces, showKnownComfortPieces,
                     showPiecesFontColor, missingPiecesFontColor, showPiecesFontSize, showPiecesLocationX, showPiecesLocationY,
                     highlightComfortPieces, highlightColor, showRangeRing, ringColor, ringThroughGround, showRestBlockers, targetComfort
                 })
        {
            OnChange(entry, ApplyPanelSettings);
        }

        Config.SaveOnConfigSet = true;
        Config.Save();
        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly());
        ItemManagerTrim.Apply();
    }

    /// <summary>SettingChanged only exists on the typed entries, so find the type first.</summary>
    private static void OnChange(ConfigEntryBase entry, EventHandler handler)
    {
        switch (entry)
        {
            case ConfigEntry<int> e: e.SettingChanged += handler; break;
            case ConfigEntry<float> e: e.SettingChanged += handler; break;
            case ConfigEntry<bool> e: e.SettingChanged += handler; break;
            case ConfigEntry<Color> e: e.SettingChanged += handler; break;
        }
    }

    private void OnDestroy()
    {
        if (isVisible != null && isVisible.Value != panelVisible)
        {
            isVisible.Value = panelVisible;
            Config.Save();
        }
    }

    private void Update()
    {
        if (!isEnabled.Value)
        {
            // Turning the mod off also takes down the heatmap and build preview, not only the panel.
            ComfortPanel.SetVisible(false);
            if (ComfortHeatmap.Visible) ComfortHeatmap.Toggle();
            ComfortPreview.Tick(null, true);
            return;
        }

        Player? player = Player.m_localPlayer;
        bool keyDown = Input.anyKeyDown;
        bool panelWanted = showPieces.Value && panelVisible;
        // Only ask the game's menus when something this frame depends on it: a key went down, the panel should show,
        // or the build preview could show. On most frames none of that is true.
        bool menuOpen = (keyDown || panelWanted || (showBuildPreview.Value && player != null && player.InPlaceMode())) && MenuOpen();

        if (keyDown && !menuOpen)
        {
            if (showPieces.Value && showPiecesHotkey.IsDown())
            {
                // Client-only and kept in memory; written to the config once, when the game closes.
                panelVisible = !panelVisible;
                panelWanted = showPieces.Value && panelVisible;
            }

            if (heatmapHotkey.IsDown())
                ComfortHeatmap.Toggle();
        }

        QuietFrame.Tick();
        // Build the comfort panel hidden in a quiet frame, so opening it the first time doesn't cost a long frame.
        if (!ComfortPanel.Created && showPieces.Value && player != null && QuietFrame.Ready(ref panelPrewarmWait))
            ComfortPanel.Prewarm();
        ComfortHeatmap.Tick(this, player);
        ComfortPreview.Tick(player, menuOpen);
        ComfortPanel.SetVisible(panelWanted && !menuOpen && player != null && EnvMan.instance
                                && (!showOnlyInShelter.Value || ignoreShelter.Value || player.InShelter()));

        if (player != null)
        {
            ComfortHighlight.FollowPlayer(player);
            WatchComfort(player);
        }

        CheckRestedWarning(player);
    }

    private static bool MenuOpen() => (Chat.instance && Chat.instance.HasFocus())
                                      || Console.IsVisible() || TextInput.IsVisible() || StoreGui.IsVisible()
                                      || InventoryGui.IsVisible() || Menu.IsVisible()
                                      || (TextViewer.instance && TextViewer.instance.IsVisible())
                                      || Minimap.IsOpen() || GameCamera.InFreeFly();

    /// <summary>Applies list, panel and highlight settings at once instead of waiting for the next scan.</summary>
    private static void ApplyPanelSettings(object sender, EventArgs e)
    {
        // Only the open panel uses the lists; a hidden panel rescans when it opens.
        if (!ComfortPanel.Shown) return;
        if (Player.m_localPlayer is { } player && isEnabled.Value)
            RecalculateComfortLists(player);
        ComfortPanel.Refresh();
    }

    /// <summary>Alerts once when Rested drops to the configured number of seconds; re-arms when Rested is renewed.</summary>
    private static void CheckRestedWarning(Player? player)
    {
        if (restedWarningSeconds.Value <= 0 || player == null || Time.time < nextRestedWarningCheck)
        {
            return;
        }

        nextRestedWarningCheck = Time.time + 1f;
        StatusEffect? rested = player.GetSEMan().GetStatusEffect(restedHash);
        if (rested == null)
        {
            restedWarningShown = false;
            return;
        }

        float remaining = rested.GetRemaningTime();
        if (remaining > restedWarningSeconds.Value + 1f)
        {
            restedWarningShown = false;
            return;
        }

        // Sitting by the fire is about to renew it anyway.
        if (restedWarningShown || player.GetSEMan().HaveStatusEffect(restingHash))
        {
            return;
        }

        restedWarningShown = true;
        player.Message(MessageHud.MessageType.Center, string.Format(ComfortPanel.T("ct_rested_warning", "Rested runs out in {0}s"), Mathf.CeilToInt(remaining)));
    }

    #region SETTING CHANGED

    private static void SeCozySettingChanged(object sender, EventArgs e) => ApplyToActive<SE_Cozy>(ApplyCozyValues);

    private static void SeRestedSettingChanged(object sender, EventArgs e) => ApplyToActive<SE_Rested>(ApplyRestedValues);

    /// <summary>Updates the effects players already have; new ones get the values in Setup.</summary>
    private static void ApplyToActive<T>(Action<T> apply) where T : StatusEffect
    {
        if (isEnabled is { Value: false })
            return;
        foreach (var player in FindObjectsOfType<Player>())
        foreach (var effect in player.GetSEMan().GetStatusEffects())
            if (effect is T match && match)
                apply(match);
    }

    private static void ApplyCozyValues(SE_Cozy cozy)
    {
        cozy.m_delay = restedDelay.Value;
        cozy.m_staminaRegenMultiplier = cozyStaminaRegenMultiplierPercent.Value / 100f;
        cozy.m_healthRegenMultiplier = cozyHealthRegenMultiplierPercent.Value / 100f;
        cozy.m_eitrRegenMultiplier = cozyEitrRegenMultiplierPercent.Value / 100f;
    }

    private static void ApplyRestedValues(SE_Rested rested)
    {
        rested.m_baseTTL = baseRestedTime.Value;
        rested.m_TTLPerComfortLevel = restedPerComfort.Value;
        rested.m_raiseSkillModifier = raiseSkillModifier.Value;
        rested.m_staminaRegenMultiplier = staminaRegenMultiplierPercent.Value / 100f;
        rested.m_runStaminaDrainModifier = 0f - runStaminaDrainModifierPercent.Value / 100f; //NEGATIVE
        rested.m_jumpStaminaUseModifier = 0f - jumpStaminaDrainModifierPercent.Value / 100f; //NEGATIVE
        rested.m_healthRegenMultiplier = healthRegenMultipierPercent.Value / 100f;
        rested.m_eitrRegenMultiplier = eitrRegenMultipierPercent.Value / 100f;
        rested.m_damageModifier = damageModifier.Value;
        if (rested.m_damageModifier > 1)
            rested.m_modifyAttackSkill = Skills.SkillType.All;
        rested.m_addMaxCarryWeight = addMaxCarryWeight.Value;
        rested.m_speedModifier = speedModifier.Value;
    }

    private static void SetSeasonalPieceEnabled(string prefabName, bool enabled)
    {
        // Pieces are only known after ZNetScene.Awake; before that the value is applied in FetchPieces.
        if (allComfortPieces.TryGetValue(prefabName, out var piece) && piece)
            piece.m_enabled = enabled;
    }

    #endregion

    #region Patches

    private static readonly HashSet<string> pendingPieceUpdates = new();
    private static bool pieceUpdateQueued;

    /// <summary>
    /// Comfort settings arrive in bursts (a server sync can change dozens at once). Instead of scanning every
    /// piece in the world once per setting, collect the changed prefabs and scan once on the next frame.
    /// </summary>
    private static void QueuePlacedPieceUpdate(string prefabName)
    {
        pendingPieceUpdates.Add(prefabName);
        if (pieceUpdateQueued || mod == null) return;
        pieceUpdateQueued = true;
        mod.StartCoroutine(ApplyPlacedPieceUpdates());
    }

    private static IEnumerator ApplyPlacedPieceUpdates()
    {
        yield return null;
        pieceUpdateQueued = false;
        if (pendingPieceUpdates.Count == 0) yield break;
        // Valheim's own list of placed pieces: far cheaper than FindObjectsOfType in a big base.
        foreach (var placed in Piece.s_allPieces)
        {
            if (!placed) continue;
            // Prefab names, so modded pieces sharing a display name stay separate.
            var name = Utils.GetPrefabName(placed.gameObject);
            if (!pendingPieceUpdates.Contains(name) || !allComfortPieces.TryGetValue(name, out var prefabPiece)) continue;
            placed.m_comfort = prefabPiece.m_comfort;
            placed.m_comfortGroup = prefabPiece.m_comfortGroup;
        }

        pendingPieceUpdates.Clear();
    }

    [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.GetNearbyComfortPieces))]
    private static class PatchPlayerGetNearbyComfortPieces
    {
        private static float getRangeValue() => Mathf.Max(10f, comfortRadius.Value);

        private static readonly MethodInfo RangeValueGetter = AccessTools.DeclaredMethod(typeof(PatchPlayerGetNearbyComfortPieces), nameof(getRangeValue));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            if (!isEnabled.Value)
                return instructions;
            if (IsDebug) logger.LogDebug("NearbyComfortPieces Transpiler");
            var instructionsList = new List<CodeInstruction>(instructions);
            var resultInstructions = new List<CodeInstruction>();
            var replaced = 0;

            foreach (var instruction in instructionsList)
            {
                if (instruction.opcode == OpCodes.Ldc_R4 && instruction.OperandIs(10f))
                {
                    replaced++;
                    // getRangeValue is static, so it has to be a call (not callvirt). Keep labels and blocks so branches into this instruction stay valid.
                    resultInstructions.Add(new CodeInstruction(OpCodes.Call, RangeValueGetter)
                    {
                        labels = instruction.labels,
                        blocks = instruction.blocks
                    });
                    continue;
                }

                resultInstructions.Add(instruction);
            }

            if (replaced == 0)
                logger.LogWarning("Comfort Range could not be applied: Valheim's comfort radius code changed. Comfort uses the vanilla 10m range until Comfort Tweaks is updated.");

            return resultInstructions;
        }
    }

    [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.CalculateComfortLevel), typeof(bool), typeof(Vector3))]
    private class PatchPlayerCalculateComfortLevel
    {
        private static void Prefix(ref bool inShelter, out bool __state)
        {
            // Remember whether the player was really sheltered before we override it.
            __state = inShelter;
            if (!isEnabled.Value)
                return;

            inShelter |= ignoreShelter.Value;
        }

        private static void Postfix(bool __state, ref int __result)
        {
            if (!isEnabled.Value || !ZNetScene.instance || Player.m_localPlayer is null)
                return;
            // Vanilla adds +1 comfort for being sheltered. Outdoor players get the comfort pieces but not that bonus.
            if (!__state && ignoreShelter.Value)
                __result = Mathf.Max(0, __result - 1);
        }
    }


    private static bool playerUsedPortal;

    [HarmonyPatch(typeof(TeleportWorldTrigger), nameof(TeleportWorldTrigger.OnTriggerEnter))]
    private class PlayerUsesPortal
    {
        private class CantTeleportBecauseNotRestedException : Exception
        {
        }

        private static void Prefix(TeleportWorldTrigger __instance, Collider colliderIn)
        {
            if (!isEnabled.Value || Player.m_localPlayer == null || colliderIn.GetComponent<Player>() != Player.m_localPlayer) return;
            var portalZdo = __instance.m_teleportWorld?.m_nview?.GetZDO();
            if (portalZdo == null) return;
            var zdo = ZDOMan.instance.GetZDO(portalZdo.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal));
            if (zdo is not null)
                teleportDistance = Utils.DistanceXZ(Player.m_localPlayer.transform.position, zdo.GetPosition());
            if (IsDebug) logger.LogDebug(teleportDistance);
            if (blockTeleport.Value
                && (Player.m_localPlayer.m_seman.GetStatusEffect(restedHash) is null
                    || teleportDistance / teleportCostDistance.Value * teleportCost.Value > Player.m_localPlayer.m_seman.GetStatusEffect(restedHash).GetRemaningTime()))
            {
                if (Player.m_debugMode)
                {
                    logger.LogInfo("Skipped Rested check on portal for debug player " + Player.m_localPlayer.GetPlayerName());
                    return;
                }

                Player.m_localPlayer.Message(MessageHud.MessageType.Center, "You're too tired to teleport that far.");
                teleportDistance = 0;
                throw new CantTeleportBecauseNotRestedException();
            }

            playerUsedPortal = true;
        }

        private static void Postfix(Collider colliderIn)
        {
            if (Player.m_localPlayer is null || colliderIn.GetComponent<Player>() != Player.m_localPlayer) return;
            // The portal can refuse the teleport (no target, blocked items, boss/no-portal keys, cooldown).
            // Don't keep the flag and distance around for a later, unrelated teleport.
            if (!Player.m_localPlayer.m_teleporting)
                ResetPortalState();
        }

        private static Exception Finalizer(Exception __exception)
        {
            if (__exception is CantTeleportBecauseNotRestedException)
            {
                ResetPortalState();
                return null!;
            }

            return __exception;
        }
    }

    private static void ResetPortalState()
    {
        playerUsedPortal = false;
        teleportDistance = 0;
    }

    [HarmonyPatch(typeof(Player), nameof(Player.UpdateTeleport))]
    private class Teleporting
    {
        // First, so the teleport is still seen as running when another mod (PortalPreload) finishes it in its own prefix.
        [HarmonyPriority(Priority.First)]
        private static void Prefix(Player __instance, out bool __state)
        {
            __state = __instance.m_teleporting;
        }

        private static void Postfix(Player __instance, bool __state)
        {
            if (__instance != Player.m_localPlayer || !(__state && !__instance.m_teleporting)) return;
            // A teleport just finished. Always clear the portal state, even if the rested cost is disabled.
            var usedPortal = playerUsedPortal;
            var distance = teleportDistance;
            ResetPortalState();
            if (!isEnabled.Value || !removeRestedOnTeleport.Value || !usedPortal) return;
            if (teleportCost.Value == 0 || __instance.m_seman.GetStatusEffect(restedHash)?.GetRemaningTime() - teleportCost.Value * (distance / teleportCostDistance.Value) < 1f)
                __instance.m_seman.RemoveStatusEffect(restedHash);
            else if (__instance.m_seman.HaveStatusEffect(restedHash))
            {
                __instance.m_seman.GetStatusEffect(restedHash).m_ttl -= (distance / teleportCostDistance.Value) * teleportCost.Value;
            }
        }
    }

    /// <summary>Binding a config entry saves the whole file each time; this saves once at the end instead (was most of ~950 ms per world load).</summary>
    private static void SaveConfigOnce(Action bindEntries)
    {
        bool save = mod.Config.SaveOnConfigSet;
        mod.Config.SaveOnConfigSet = false;
        int entries = mod.Config.Count;
        try
        {
            bindEntries();
        }
        finally
        {
            mod.Config.SaveOnConfigSet = save;
            if (save && mod.Config.Count != entries)
                mod.Config.Save();
        }
    }

    [HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
    private class FetchPieces
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(ZNetScene __instance)
        {
            if (!isEnabled.Value)
                return;
            SaveConfigOnce(() => Fetch(__instance));
        }

        private static void Fetch(ZNetScene __instance)
        {
            comfortPieceSet.Clear();
            allComfortPieces.Clear();
            // One pass over the prefabs: pieces with comfort (and the jack-o-turnip), plus every piece for the warmth check.
            var pieces = new List<GameObject>();
            var comfortPieces = new List<Piece>();
            foreach (var prefab in __instance.m_prefabs)
            {
                if (!prefab || !prefab.TryGetComponent(out Piece prefabPiece))
                    continue;
                pieces.Add(prefab);
                if (prefabPiece.m_comfort > 0 || prefabPiece.name.Contains("jackoturnip"))
                    comfortPieces.Add(prefabPiece);
            }

            foreach (var piece in comfortPieces)
            {
                switch (piece.name)
                {
                    case "piece_maypole":
                        piece.m_enabled = enableMaypole.Value;
                        break;
                    case "piece_xmastree":
                        piece.m_enabled = enableYuletree.Value;
                        break;
                    case "piece_jackoturnip":
                        piece.m_enabled = enableJackoturnip.Value;
                        break;
                }

                if (piece.m_name.Contains("armorstand_male"))
                    continue;

                if (!comfortPieceSet.Add(piece))
                    continue;

                var prefabName = piece.name;
                if (!comfortConfigs.TryGetValue(prefabName, out var comfortConfig))
                {
                    comfortConfig = mod.config("09 - Comfort Piece Settings",
                        regex.Replace(english.Localize(piece.m_name), "") + " Comfort", piece.m_comfort,
                        new ConfigDescription("", new AcceptableValueRange<int>(0, 10),
                            new ConfigurationManagerAttributes
                                { Category = "09 - Comfort Groups", DispName = Localization.instance.Localize(piece.m_name), Order = order++ }));
                    comfortConfigs[prefabName] = comfortConfig;
                    var entry = comfortConfig;
                    comfortConfig.SettingChanged += (_, _) =>
                    {
                        if (!isEnabled.Value || !allComfortPieces.TryGetValue(prefabName, out var prefabPiece))
                            return;
                        prefabPiece.m_comfort = entry.Value;
                        QueuePlacedPieceUpdate(prefabName);
                    };
                }

                if (!comfortGroupConfigs.TryGetValue(prefabName, out var comfortGroupConfig))
                {
                    comfortGroupConfig = mod.config("09 - Comfort Piece Settings",
                        regex.Replace(english.Localize(piece.m_name), "") + " Comfort Group", piece.m_comfortGroup,
                        new ConfigDescription("", null,
                            new ConfigurationManagerAttributes
                                { Category = "09 - Comfort Groups", DispName = Localization.instance.Localize(piece.m_name), Order = order++ }));
                    comfortGroupConfigs[prefabName] = comfortGroupConfig;
                    var entry = comfortGroupConfig;
                    comfortGroupConfig.SettingChanged += (_, _) =>
                    {
                        if (!isEnabled.Value || !allComfortPieces.TryGetValue(prefabName, out var prefabPiece))
                            return;
                        prefabPiece.m_comfortGroup = entry.Value;
                        QueuePlacedPieceUpdate(prefabName);
                    };
                }

                piece.m_comfort = comfortConfig.Value;
                piece.m_comfortGroup = comfortGroupConfig.Value;
                allComfortPieces[prefabName] = piece;
            }

            ChangeWarmthPieces(pieces);
        }
    }

    [HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.CopyOtherDB))]
    private class fetchFirePieces
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(ObjectDB __instance)
        {
            if (__instance.GetItemPrefab("Hammer")?.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_buildPieces is { } pieces)
                SaveConfigOnce(() => ChangeWarmthPieces(pieces.m_pieces));
        }
    }

    [HarmonyPatch(typeof(SE_Cozy), nameof(SE_Cozy.Setup))]
    private class PatchSECozy
    {
        private static void Prefix(SE_Cozy __instance)
        {
            if (isEnabled.Value)
                ApplyCozyValues(__instance);
        }
    }

    [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.Setup))]
    [HarmonyPriority(Priority.First)]
    private class PatchSERested
    {
        private static void Prefix(SE_Rested __instance)
        {
            if (isEnabled.Value)
                ApplyRestedValues(__instance);
        }
    }

    // Prefabs already looked at that have no FireWarmth collider; prefabs live for the whole session, so later world loads skip them.
    private static readonly HashSet<int> checkedNoWarmth = new();
    private static readonly List<SphereCollider> colliderBuffer = new();

    private static void ChangeWarmthPieces(List<GameObject> prefabs)
    {
        var warmthColliders = new List<SphereCollider>();
        foreach (var fire in prefabs)
        {
            if (!fire || checkedNoWarmth.Contains(fire.GetInstanceID()) || !fire.TryGetComponent(out Piece piece))
                continue;
            warmthColliders.Clear();
            fire.GetComponentsInChildren(true, colliderBuffer);
            foreach (var collider in colliderBuffer)
                if (collider && collider.name == "FireWarmth")
                    warmthColliders.Add(collider);
            if (warmthColliders.Count == 0)
            {
                checkedNoWarmth.Add(fire.GetInstanceID());
                continue;
            }

            string pieceName = piece.m_name;

            if (IsDebug) logger.LogWarning($"GameObject: {fire.name},PieceName: {pieceName}, Count: {warmthColliders.Count}");

            if (!firePieces.TryGetValue(pieceName, out var fireConfig))
            {
                var displayName = regex.Replace(english.Localize(pieceName), "");
                fireConfig = mod.config("10 - Fire", displayName, warmthColliders[0].radius,
                    new ConfigDescription($"Set Radius of Fire Buff for {displayName}", new AcceptableValueRange<float>(1, 100),
                        new ConfigurationManagerAttributes { Category = "10 - Fire", Order = 10 }));
                firePieces[pieceName] = fireConfig;
                fireConfig.SettingChanged += FirePieceSettingChanged;
            }

            // Remember the prefab so a changed radius also applies to fires placed later, not only existing ones.
            if (!firePrefabs.TryGetValue(pieceName, out var prefabSet))
                firePrefabs[pieceName] = prefabSet = [];
            prefabSet.Add(fire);

            foreach (var collider in warmthColliders)
                collider.radius = fireConfig.Value;
        }
    }

    private static void FirePieceSettingChanged(object o, EventArgs e)
    {
        // Update the prefabs first so newly built fires use the new radius.
        foreach (var entry in firePrefabs)
        {
            if (!firePieces.TryGetValue(entry.Key, out var fireValue))
                continue;
            entry.Value.RemoveWhere(prefab => !prefab);
            foreach (var prefab in entry.Value)
            foreach (var collider in prefab.GetComponentsInChildren<SphereCollider>(true).Where(x => x && x.name == "FireWarmth"))
                collider.radius = fireValue.Value;
        }

        // Then the fires that already exist in the world.
        foreach (EffectArea fire in EffectArea.GetAllAreas())
        {
            if (!fire || fire.m_collider is not SphereCollider { name: "FireWarmth" } collider)
                continue;
            if (fire.GetComponentInParent<Piece>() is not { } piece)
                continue;
            if (firePieces.TryGetValue(piece.m_name, out ConfigEntry<float> fireValue))
                collider.radius = fireValue.Value;
        }
    }

    private const float WatchSeconds = 0.5f;
    private static float nextWatch;
    private static float scanWait = -1f;
    private static float nextSafetyScan;
    private static int watchedPieceCount = -1;
    private static int watchedComfort = -1;
    private static int watchedStatus = -1;
    private static Vector3 watchedPosition;
    private static bool scanPending;
    private static bool refreshPending;
    private static float panelPrewarmWait = -1f;

    /// <summary>
    /// Change-driven list updates while the panel is open. Twice a second it compares a few cheap values (number of
    /// comfort pieces in the world, where you stand, your comfort level, shelter/fire/resting state) and only rescans
    /// or redraws when one changed. A slow safety rescan catches anything else. The work itself waits for a quiet frame.
    /// </summary>
    private static void WatchComfort(Player player)
    {
        if (!ComfortPanel.Shown)
        {
            scanPending = refreshPending = false;
            scanWait = -1f;
            return;
        }

        if (Time.time >= nextWatch)
        {
            nextWatch = Time.time + WatchSeconds;
            int count = Piece.s_allComfortPieces.Count;
            int comfort = player.GetComfortLevel();
            int status = ComfortPanel.StatusSignature(player);
            if (count != watchedPieceCount || (player.transform.position - watchedPosition).sqrMagnitude > 1f || Time.time >= nextSafetyScan)
                scanPending = true;
            else if (comfort != watchedComfort || status != watchedStatus)
                refreshPending = true;
            watchedPieceCount = count;
            watchedComfort = comfort;
            watchedStatus = status;
        }

        if ((!scanPending && !refreshPending) || !QuietFrame.Ready(ref scanWait))
            return;

        if (scanPending)
            RecalculateComfortLists(player);
        ComfortPanel.Refresh();
        scanPending = refreshPending = false;
    }

    /// <summary>The panel just scanned and drew itself on opening: take the current values as seen, so the watcher doesn't scan and redraw again in the same frame.</summary>
    internal static void MarkPanelFresh(Player player)
    {
        nextWatch = Time.time + WatchSeconds;
        watchedPieceCount = Piece.s_allComfortPieces.Count;
        watchedPosition = player.transform.position;
        watchedComfort = player.GetComfortLevel();
        watchedStatus = ComfortPanel.StatusSignature(player);
        scanPending = refreshPending = false;
        scanWait = -1f;
    }

    internal static float lastComfortScan = -100f;

    /// <summary>Scans now unless the last scan is less than a second old (used when the panel opens).</summary>
    internal static void RecalculateComfortListsIfStale(Player player)
    {
        if (Time.time - lastComfortScan >= 1f)
            RecalculateComfortLists(player);
    }

    // Reused between scans so a scan allocates (almost) nothing.
    private static readonly List<Piece> scanNearby = new();
    private static readonly HashSet<string> scanNearbyNames = new();
    private static readonly HashSet<string> scanGainedNames = new();
    private static readonly Dictionary<int, int> scanNearbyBest = new();
    private static readonly Dictionary<int, Piece> scanGroupPick = new();
    private static readonly Dictionary<int, Piece> scanGainedPick = new();
    private static readonly Dictionary<int, string> prefabNameCache = new();

    /// <summary>Utils.GetPrefabName allocates a string each call; placed pieces never change prefab, so remember it.</summary>
    private static string PrefabName(Piece piece)
    {
        int id = piece.GetInstanceID();
        if (!prefabNameCache.TryGetValue(id, out var name))
        {
            if (prefabNameCache.Count > 8192) prefabNameCache.Clear();
            prefabNameCache[id] = name = Utils.GetPrefabName(piece.gameObject);
        }

        return name;
    }

    /// <summary>Works out which comfort pieces are in range and which are missing. Runs on the scan interval and right after a related setting changes.</summary>
    private static void RecalculateComfortLists(Player player)
    {
        lastComfortScan = Time.time;
        watchedPosition = player.transform.position;
        nextSafetyScan = Time.time + Mathf.Max(10, updateInterval.Value);
        scanNearby.Clear();
        scanNearbyNames.Clear();
        scanNearbyBest.Clear();
        scanGroupPick.Clear();
        scanGainedNames.Clear();
        scanGainedPick.Clear();
        missingComfortPieces.Clear();
        gainedComfortPieces.Clear();

        //get Pieces in comfortRadius
        Piece.GetAllComfortPiecesInRadius(player.transform.position, comfortRadius.Value, scanNearby);
        foreach (var piece in scanNearby)
        {
            if (!piece) continue;
            //Prefab names (not display names), so modded pieces with the same name don't collide
            string name = PrefabName(piece);
            scanNearbyNames.Add(name);
            int group = (int)piece.m_comfortGroup;
            if (piece.m_comfortGroup != Piece.ComfortGroup.None &&
                (!scanNearbyBest.TryGetValue(group, out int best) || piece.m_comfort > best))
                scanNearbyBest[group] = piece.m_comfort;

            //Gained: every distinct piece, and the best piece of each comfort group
            if (piece.m_comfort <= 0) continue;
            if (piece.m_comfortGroup == Piece.ComfortGroup.None)
            {
                if (scanGainedNames.Add(name)) gainedComfortPieces.Add(piece);
            }
            else if (!scanGainedPick.TryGetValue(group, out var current) || piece.m_comfort > current.m_comfort)
            {
                scanGainedPick[group] = piece;
            }
        }

        foreach (var pick in scanGainedPick.Values)
            gainedComfortPieces.Add(pick);

        //Missing: known pieces not in range; for a comfort group, its best piece if it beats what's in range
        bool knownOnly = showKnownComfortPieces.Value;
        foreach (var piece in comfortPieceSet)
        {
            if (!piece || (knownOnly && !player.HaveRequirements(piece, Player.RequirementMode.IsKnown))) continue;
            if (piece.m_comfortGroup == Piece.ComfortGroup.None)
            {
                if (piece.m_enabled && piece.m_comfort > 0 && piece.name != "ArmorStand_Female" && !scanNearbyNames.Contains(PrefabName(piece)))
                    missingComfortPieces.Add(piece);
            }
            else if (!scanGroupPick.TryGetValue((int)piece.m_comfortGroup, out var current) || piece.m_comfort > current.m_comfort)
            {
                scanGroupPick[(int)piece.m_comfortGroup] = piece;
            }
        }

        foreach (var pair in scanGroupPick)
        {
            scanNearbyBest.TryGetValue(pair.Key, out int inRange);
            if (pair.Value.m_comfort > inRange)
                missingComfortPieces.Add(pair.Value);
        }
    }

    /// <summary>Adds where the comfort level comes from to the Rested entry under Active effects.</summary>
    [HarmonyPatch(typeof(SE_Stats), nameof(SE_Stats.GetTooltipString))]
    private class RestedTooltipBreakdown
    {
        private static void Postfix(SE_Stats __instance, ref string __result)
        {
            if (!isEnabled.Value || !showComfortBreakdown.Value || __instance is not SE_Rested || Player.m_localPlayer is not { } player) return;
            __result += "\n\n" + BuildComfortBreakdown(player);
        }
    }

    internal static string BuildComfortBreakdown(Player player)
    {
        var lines = new List<string>();
        bool inShelter = player.InShelter() || ignoreShelter.Value;
        int counted = 1;
        lines.Add(ComfortPanel.T("ct_breakdown_base", "Base") + ": +1");
        if (inShelter)
        {
            counted++;
            lines.Add((player.InShelter() ? ComfortPanel.T("ct_breakdown_shelter", "Shelter") : ComfortPanel.T("ct_breakdown_shelterignored", "Shelter (ignored by config)")) + ": +1");
            List<Piece> pieces = new(SE_Rested.GetNearbyComfortPieces(player.transform.position));
            pieces.Sort(SE_Rested.PieceComfortSort);
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece piece = pieces[i];
                if (i > 0)
                {
                    Piece previous = pieces[i - 1];
                    if ((piece.m_comfortGroup != Piece.ComfortGroup.None && piece.m_comfortGroup == previous.m_comfortGroup) ||
                        piece.m_name == previous.m_name) continue;
                }

                int comfort = piece.GetComfort();
                if (comfort <= 0) continue;
                counted += comfort;
                string group = piece.m_comfortGroup == Piece.ComfortGroup.None ? "" : $" ({piece.m_comfortGroup})";
                lines.Add($"{Localization.instance.Localize(piece.m_name)}{group}: +{comfort}");
            }
        }
        else
        {
            lines.Add("<color=#ff8080>" + ComfortPanel.T("ct_breakdown_noshelter", "Not in shelter: comfort pieces don't count") + "</color>");
        }

        int level = player.GetComfortLevel();
        if (level > counted)
            lines.Add($"{ComfortPanel.T("ct_breakdown_other", "Other bonuses")}: +{level - counted}");

        return "<color=orange>" + ComfortPanel.T("ct_breakdown_title", "Comfort here") + ": " + Mathf.Max(level, counted) + "</color>\n" + string.Join("\n", lines);
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Load))]
    private class PatchPlayerLoad
    {
        private static void Postfix(Player __instance)
        {
            if ((!isEnabled.Value || ZNet.instance == null || !stayRested.Value ||
                 __instance != Player.m_localPlayer)) return;

            if (__instance.m_knownStations.TryGetValue("comfortTweaksRested_" + ZNet.m_world.m_uid,
                    out var comfortTTL) && comfortTTL > 0)
            {
                logger.LogDebug("Resting for " + comfortTTL + "s");
                __instance.m_seman.AddStatusEffect(restedHash, true).m_ttl = comfortTTL;
                __instance.m_knownStations["comfortTweaksRested_" + ZNet.m_world.m_uid] = 0;
            }
            else if (__instance.m_customData.TryGetValue("comfortTweaksRested_" + ZNet.m_world.m_uid,
                         out var custcomfortTTL) && int.TryParse(custcomfortTTL, out int savedTTL) && savedTTL > 0)
            {
                logger.LogDebug("Resting for " + savedTTL + "s");
                __instance.m_seman.AddStatusEffect(restedHash, true).m_ttl = savedTTL;
                __instance.m_customData["comfortTweaksRested_" + ZNet.m_world.m_uid] = 0.ToString();
            }
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Save))]
    private class PatchPlayerSave
    {
        private static void Prefix(Player __instance)
        {
            if ((!isEnabled.Value || !ZNet.instance)) return;
            __instance.m_customData["comfortTweaksRested_" + ZNet.m_world.m_uid] =
                __instance.IsDead() || __instance.m_seman.GetStatusEffect(restedHash) == null
                    ? 0.ToString()
                    : ((int)__instance.m_seman.GetStatusEffect(restedHash).GetRemaningTime()).ToString();
        }
    }

    #endregion

    #region CONFIG FUNCTIONS

    private ConfigEntry<T> config<T>(string group, string key, T value, ConfigDescription description,
        bool synchronizedSetting = true, bool showAsPercent = false)
    {
        _configOrderCount.TryGetValue(group, out var ordering);
        description = new ConfigDescription(description.Description, description.AcceptableValues,
            description.Tags.AddItem(new ConfigurationManagerAttributes
                { Order = ordering, ShowRangeAsPercent = showAsPercent }).ToArray());
        _configOrderCount[group] = --ordering;
        var configEntry = Config.Bind(group.Trim(), key.Trim(), value, description);

        var syncedConfigEntry = configSync.AddConfigEntry(configEntry);
        syncedConfigEntry.SynchronizedConfig = synchronizedSetting;

        return configEntry;
    }

    private ConfigEntry<T> config<T>(string group, string key, T value, string description,
        bool synchronizedSetting = true, bool showAsPercent = false)
    {
        return config(group, key, value, new ConfigDescription(description), synchronizedSetting, showAsPercent);
    }

    #endregion
}
