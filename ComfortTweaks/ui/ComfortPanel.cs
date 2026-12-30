using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ComfortTweaks.ui;

/// <summary>
/// The comfort pieces list as a HUD panel in Valheim's own style (panel background and fonts copied
/// from the game), replacing the old OnGUI overlay. Toggled with the list hotkey; the text is only
/// rebuilt when the comfort scan runs, never per frame.
/// </summary>
internal static class ComfortPanel
{
    private const string PanelName = "ComfortTweaks_ComfortPanel";
    private static readonly Color Gold = new(1f, 0.74f, 0.36f, 1f);
    private static readonly Regex Clean = new(@"[=\n\t\\""\'\[\]]+");
    private static readonly List<Piece> NoPieces = new();

    private static RectTransform? panel;
    private static TMP_Text? title;
    private static TMP_Text? body;
    private static bool shown;

    /// <summary>True while the panel is on screen; the comfort scan only runs then.</summary>
    public static bool Shown => shown && panel != null;

    /// <summary>True once the panel's objects exist.</summary>
    public static bool Created => panel != null;

    /// <summary>Builds the panel hidden ahead of time, in a quiet frame, so the first open doesn't pay for it.</summary>
    public static void Prewarm() => EnsureCreated();

    public static void SetVisible(bool visible)
    {
        if (visible && !EnsureCreated())
        {
            return;
        }

        if (panel == null || visible == shown)
        {
            return;
        }

        shown = visible;
        panel.gameObject.SetActive(visible);
        if (visible)
        {
            // Scans only run while the panel is open, so catch up first if the last one is old.
            if (Player.m_localPlayer is { } player && ComfortTweaks.isEnabled.Value)
            {
                ComfortTweaks.RecalculateComfortListsIfStale(player);
            }

            Refresh();
            if (Player.m_localPlayer is { } shownFor)
            {
                ComfortTweaks.MarkPanelFresh(shownFor);
            }
        }
        else
        {
            ComfortHighlight.Clear();
        }
    }

    /// <summary>Rebuilds the text from the latest comfort scan. Cheap no-op while hidden.</summary>
    public static void Refresh()
    {
        if (!shown || panel == null || title == null || body == null)
        {
            return;
        }

        Player? player = Player.m_localPlayer;
        int fontSize = Mathf.Clamp(ComfortTweaks.showPiecesFontSize.Value, 12, 40);
        title.fontSize = fontSize + 4;
        body.fontSize = fontSize;
        PlacePanel();

        string hotkey = ComfortTweaks.showPiecesHotkey.Value.ToString();
        int comfort = player != null ? player.GetComfortLevel() : 0;
        string status = player != null && ComfortTweaks.showRestBlockers.Value ? RestStatus(player) : string.Empty;
        // The rest status gets its own line under the comfort level so the title stays short.
        title.text = $"{T("ct_panel_comfort", "Comfort")} {comfort}   <size=70%><alpha=#88>{string.Format(T("ct_panel_hide", "{0} to hide"), hotkey)}</size>" +
                     (status.Length > 0 ? "\n" + status : string.Empty) +
                     (player != null ? TargetLine(player, comfort) : string.Empty);

        List<Piece> gained = ComfortTweaks.showGainedComfortPieces.Value ? ComfortTweaks.gainedComfortPieces : NoPieces;
        List<Piece> missing = ComfortTweaks.showMissingComfortPieces.Value ? ComfortTweaks.missingComfortPieces : NoPieces;

        IEnumerable<Piece> all = gained.Concat(missing);
        int longest = all.Select(piece => Name(piece).Length).DefaultIfEmpty(10).Max();
        float comfortColumn = Mathf.Max(10, longest + 2) * 0.55f;
        float groupColumn = comfortColumn + 4.5f;

        var text = new StringBuilder();
        if (ComfortTweaks.showGainedComfortPieces.Value)
        {
            AppendSection(text, T("ct_panel_inrange", "In range"), Sorted(gained), ComfortTweaks.showPiecesFontColor.Value, comfortColumn, groupColumn,
                T("ct_panel_noneinrange", "Nothing in range yet."));
        }

        if (ComfortTweaks.showMissingComfortPieces.Value)
        {
            if (text.Length > 0)
            {
                text.Append('\n');
            }

            AppendSection(text, T("ct_panel_missing", "Missing"), Sorted(missing), ComfortTweaks.missingPiecesFontColor.Value, comfortColumn, groupColumn,
                T("ct_panel_nonemissing", "Nothing missing. Every comfort you know is here."));
        }

        body.text = text.ToString().TrimEnd('\n');

        if (player != null)
        {
            ComfortHighlight.Apply(player, ComfortTweaks.gainedComfortPieces, ComfortTweaks.comfortRadius.Value);
        }
    }

    /// <summary>Drops the cached references when the HUD is destroyed (logout).</summary>
    public static void Reset()
    {
        ComfortHighlight.Clear();
        ComfortTweaks.lastComfortScan = -100f;
        panel = null;
        title = null;
        body = null;
        shown = false;
    }

    private static void AppendSection(StringBuilder text, string header, IReadOnlyList<Piece> pieces, Color color,
        float comfortColumn, float groupColumn, string emptyText)
    {
        text.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Gold)).Append('>').Append(header)
            .Append("</color>\n");
        if (pieces.Count == 0)
        {
            text.Append("<alpha=#88>").Append(emptyText).Append("<alpha=#FF>\n");
            return;
        }

        string hex = ColorUtility.ToHtmlStringRGBA(color);
        foreach (Piece piece in pieces)
        {
            text.Append("<color=#").Append(hex).Append('>')
                .Append(Name(piece))
                .Append("<pos=").Append(comfortColumn.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)).Append("em>+")
                .Append(Comfort(piece))
                .Append(OffReason(piece))
                .Append("<pos=").Append(groupColumn.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)).Append("em><alpha=#99>")
                .Append(piece.m_comfortGroup == Piece.ComfortGroup.None ? string.Empty : piece.m_comfortGroup.ToString())
                .Append("<alpha=#FF></color>\n");
        }
    }

    /// <summary>
    /// "4 more to reach 20: Banner +1, Rug +1, ..." from the Missing list, biggest gain first. For a comfort group,
    /// the gain is only what the better piece adds over the one you already have.
    /// </summary>
    private static string TargetLine(Player player, int comfort)
    {
        int target = ComfortTweaks.targetComfort.Value;
        if (target <= 0)
        {
            return string.Empty;
        }

        if (comfort >= target)
        {
            return $"\n<size=70%><color=#8fdc8f>{string.Format(T("ct_target_reached", "Target {0} reached"), target)}</color></size>";
        }

        if (!ComfortTweaks.ignoreShelter.Value && !player.InShelter())
        {
            return string.Empty;
        }

        var groupBest = new Dictionary<Piece.ComfortGroup, int>();
        foreach (Piece piece in ComfortTweaks.gainedComfortPieces)
        {
            if (piece != null && piece.m_comfortGroup != Piece.ComfortGroup.None)
            {
                groupBest.TryGetValue(piece.m_comfortGroup, out int best);
                groupBest[piece.m_comfortGroup] = Mathf.Max(best, piece.m_comfort);
            }
        }

        var options = ComfortTweaks.missingComfortPieces
            .Where(piece => piece != null)
            .Select(piece =>
            {
                groupBest.TryGetValue(piece.m_comfortGroup, out int have);
                int gain = piece.m_comfortGroup == Piece.ComfortGroup.None ? piece.m_comfort : piece.m_comfort - have;
                return (piece, gain);
            })
            .Where(option => option.gain > 0)
            .OrderByDescending(option => option.gain)
            .ThenBy(option => Name(option.piece));

        int needed = target - comfort;
        int sum = 0;
        var picks = new List<string>();
        foreach ((Piece piece, int gain) in options)
        {
            picks.Add($"{Name(piece)} +{gain}");
            sum += gain;
            if (sum >= needed)
            {
                break;
            }
        }

        string head = string.Format(T("ct_target_more", "{0} more to reach {1}"), needed, target);
        if (picks.Count == 0)
        {
            return $"\n<size=70%><color=#ff9a6a>{head}: {T("ct_target_nothing", "nothing left you can build")}</color></size>";
        }

        string tail = sum < needed ? " " + string.Format(T("ct_target_short", "(still {0} short)"), needed - sum) : string.Empty;
        return $"\n<size=70%><color=#a8d0ff>{head}: {string.Join(", ", picks)}{tail}</color></size>";
    }

    private static readonly int CampFireHash = "CampFire".GetStableHashCode();
    private static readonly int WetHash = "Wet".GetStableHashCode();
    private static readonly int ColdHash = "Cold".GetStableHashCode();
    private static readonly int FreezingHash = "Freezing".GetStableHashCode();
    private static readonly int BurningHash = "Burning".GetStableHashCode();

    /// <summary>Why comfort pieces don't count or resting doesn't start, mirroring Valheim's own resting rules.</summary>
    private static string RestStatus(Player player)
    {
        var notes = new List<string>();
        bool inShelter = player.InShelter();
        if (!inShelter && !ComfortTweaks.ignoreShelter.Value)
        {
            notes.Add(T("ct_panel_noshelter", "not in shelter, pieces don't count"));
        }

        SEMan seman = player.GetSEMan();
        if (seman.HaveStatusEffect(ComfortTweaks.restingHash))
        {
            notes.Add(T("ct_panel_resting", "resting"));
        }
        else
        {
            string? blocker =
                !seman.HaveStatusEffect(CampFireHash) ? T("ct_panel_nofire", "no fire nearby") :
                IsSensedSafe(player) ? T("ct_panel_enemies", "enemies nearby") :
                !player.IsSitting() && !inShelter ? T("ct_panel_sit", "sit down to rest") :
                seman.HaveStatusEffect(BurningHash) ? T("ct_panel_burning", "burning") :
                seman.HaveStatusEffect(FreezingHash) || seman.HaveStatusEffect(ColdHash) ? T("ct_panel_cold", "too cold") :
                seman.HaveStatusEffect(WetHash) ? T("ct_panel_wet", "wet") : null;
            if (blocker != null)
            {
                notes.Add(string.Format(T("ct_panel_cantrest", "can't rest: {0}"), blocker));
            }
        }

        return notes.Count == 0 ? string.Empty : $"<size=70%><color=#ff9a6a>({string.Join(", ", notes)})</color></size>";
    }

    /// <summary>A few bits for everything RestStatus looks at, so the panel only redraws when one of them changes.</summary>
    internal static int StatusSignature(Player player)
    {
        SEMan seman = player.GetSEMan();
        int bits = 0;
        if (player.InShelter()) bits |= 1;
        if (seman.HaveStatusEffect(ComfortTweaks.restingHash)) bits |= 2;
        if (seman.HaveStatusEffect(CampFireHash)) bits |= 4;
        if (player.IsSitting()) bits |= 8;
        if (seman.HaveStatusEffect(BurningHash)) bits |= 16;
        if (seman.HaveStatusEffect(FreezingHash) || seman.HaveStatusEffect(ColdHash)) bits |= 32;
        if (seman.HaveStatusEffect(WetHash)) bits |= 64;
        if (IsSensedSafe(player)) bits |= 128;
        return bits;
    }

    private static bool IsSensedSafe(Player player)
    {
        try
        {
            return Sensed(player);
        }
        catch (System.MemberAccessException)
        {
            return false;
        }
    }

    private static bool Sensed(Player player) => player.IsSensed();

    /// <summary>
    /// A missing piece isn't built, so it shows what it would give. GetComfort() is 0 for one that needs fuel, like the hot tub.
    /// </summary>
    private static int Comfort(Piece piece) => piece.gameObject.scene.IsValid() ? piece.GetComfort() : piece.m_comfort;

    /// <summary>Why a placed piece gives no comfort right now, e.g. a hot tub without wood.</summary>
    private static string OffReason(Piece piece)
    {
        if (piece.m_comfort <= 0 || piece.GetComfort() > 0 || !piece.gameObject.scene.IsValid())
        {
            return string.Empty;
        }

        try
        {
            return FireReason(piece);
        }
        catch (System.MemberAccessException)
        {
            return $" <alpha=#99>({T("ct_panel_off", "off")})<alpha=#FF>";
        }
    }

    private static string FireReason(Piece piece)
    {
        Fireplace? fireplace = piece.GetComponentInChildren<Fireplace>();
        if (fireplace != null && fireplace.m_fuelItem != null && !fireplace.IsBurning())
        {
            string fuel = Name(fireplace.m_fuelItem.m_itemData.m_shared.m_name);
            return $" <alpha=#99>({string.Format(T("ct_panel_nofuel", "no {0}"), fuel.ToLowerInvariant())})<alpha=#FF>";
        }

        return $" <alpha=#99>({T("ct_panel_off", "off")})<alpha=#FF>";
    }

    private static List<Piece> Sorted(IEnumerable<Piece> pieces)
    {
        // Biggest comfort first, so the top of the Missing list is the best thing to build next.
        return pieces.Where(piece => piece != null)
            .OrderByDescending(piece => Comfort(piece))
            .ThenBy(piece => (int)piece.m_comfortGroup)
            .ThenBy(piece => Name(piece))
            .ToList();
    }

    private static string Name(Piece piece) => Name(piece.m_name);

    /// <summary>Panel text from CT's translations/*.yml (LocalizationManager), English if the key is missing.</summary>
    internal static string T(string key, string english)
    {
        if (Localization.instance == null)
        {
            return english;
        }

        string localized = Localization.instance.Localize("$" + key);
        return string.IsNullOrEmpty(localized) || localized.StartsWith("[") ? english : localized;
    }

    // Piece names only change with the language, so each is localized and cleaned once and then reused.
    // Working them all out when the panel opened was a 3 ms frame.
    private static readonly Dictionary<string, string> NameCache = new();
    private static string? nameCacheLanguage;

    private static string Name(string token)
    {
        if (token == null)
        {
            return string.Empty;
        }

        Localization? localization = Localization.instance;
        string? language = localization?.GetSelectedLanguage();
        if (language != nameCacheLanguage)
        {
            NameCache.Clear();
            nameCacheLanguage = language;
        }

        if (!NameCache.TryGetValue(token, out string name))
        {
            string localized = localization != null ? localization.Localize(token) : token;
            name = Clean.Replace(localized, string.Empty);
            NameCache[token] = name;
        }

        return name;
    }

    private static bool EnsureCreated()
    {
        if (panel != null)
        {
            return true;
        }

        Hud? hud = Hud.instance;
        if (hud == null || hud.m_rootObject == null)
        {
            return false;
        }

        TMP_Text? fontSource = hud.m_hoverName != null ? hud.m_hoverName : hud.GetComponentInChildren<TMP_Text>(true);
        if (fontSource == null)
        {
            return false;
        }

        var root = new GameObject(PanelName, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        root.SetActive(false);
        root.transform.SetParent(hud.m_rootObject.transform, false);
        panel = (RectTransform)root.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);

        StyleBackground(root.GetComponent<Image>());

        VerticalLayoutGroup layout = root.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 16, 18);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = root.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        title = CreateText(root.transform, fontSource, Gold);
        body = CreateText(root.transform, fontSource, Color.white);

        // Make sure Valheim's own scene cleanup also clears our references.
        root.AddComponent<PanelLifetime>();
        return true;
    }

    private static void PlacePanel()
    {
        if (panel == null || panel.parent is not RectTransform parent)
        {
            return;
        }

        Vector2 size = parent.rect.size;
        panel.anchoredPosition = new Vector2(
            ComfortTweaks.showPiecesLocationX.Value / 100f * size.x,
            -ComfortTweaks.showPiecesLocationY.Value / 100f * size.y);
    }

    private static TMP_Text CreateText(Transform parent, TMP_Text source, Color color)
    {
        var textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = source.font;
        text.fontSharedMaterial = source.fontSharedMaterial;
        text.color = color;
        text.richText = true;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.TopLeft;
        return text;
    }

    /// <summary>Copies the dark panel background from the inventory, falling back to a known sprite or plain shade.</summary>
    private static void StyleBackground(Image image)
    {
        image.raycastTarget = false;
        Image? source = null;
        if (InventoryGui.instance != null && InventoryGui.instance.m_player != null)
        {
            source = InventoryGui.instance.m_player.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(candidate => candidate.sprite != null && candidate.name == "Bkg");
        }

        if (source != null)
        {
            image.sprite = source.sprite;
            image.type = source.type;
            image.material = source.material;
            image.color = source.color;
            image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            return;
        }

        Sprite? sprite = Resources.FindObjectsOfTypeAll<Sprite>()
            .FirstOrDefault(candidate => candidate.name is "woodpanel_trophys" or "woodpanel_settings");
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            return;
        }

        image.color = new Color(0f, 0f, 0f, 0.75f);
    }

    private sealed class PanelLifetime : MonoBehaviour
    {
        private void OnDestroy() => Reset();
    }
}
