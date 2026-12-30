using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ComfortTweaks.ui;

/// <summary>
/// Build preview: while the hammer holds a comfort piece, a small line under the crosshair says what placing it
/// would do to the comfort where you stand, e.g. "+2 comfort here (14 → 16)" or "no gain: Chair already counts".
/// Updates four times a second, only in build mode with a comfort piece selected.
/// </summary>
internal static class ComfortPreview
{
    private const float Interval = 0.25f;
    private static readonly List<Piece> Nearby = new();
    private static readonly List<Piece> Scratch = new();
    private static string lastText = string.Empty;
    private static GameObject? lastGhost;
    private static Vector3 lastGhostPosition;
    private static Vector3 lastPlayerPosition;
    private static int lastPieceCount = -1;
    private static int lastComfort = -1;

    private static GameObject? root;
    private static TMP_Text? text;
    private static float nextUpdate;

    public static void Tick(Player? player, bool menuOpen)
    {
        if (!ComfortTweaks.showBuildPreview.Value || player == null || menuOpen || !player.InPlaceMode())
        {
            SetActive(false);
            return;
        }

        if (Time.time < nextUpdate)
        {
            return;
        }

        nextUpdate = Time.time + Interval;
        GameObject? ghost = player.m_placementGhost;
        Piece? piece = ghost != null ? ghost.GetComponent<Piece>() : null;
        if (piece == null || piece.m_comfort <= 0 || !EnsureCreated())
        {
            SetActive(false);
            return;
        }

        // Change-driven: only work it out again when the ghost, where you stand, or the pieces around changed.
        Vector3 ghostPosition = ghost!.transform.position;
        Vector3 playerPosition = player.transform.position;
        int pieceCount = Piece.s_allComfortPieces.Count;
        int comfort = player.GetComfortLevel();
        if (ghost == lastGhost && pieceCount == lastPieceCount && comfort == lastComfort &&
            (ghostPosition - lastGhostPosition).sqrMagnitude < 0.0625f &&
            (playerPosition - lastPlayerPosition).sqrMagnitude < 0.0625f)
        {
            SetActive(true);
            return;
        }

        lastGhost = ghost;
        lastGhostPosition = ghostPosition;
        lastPlayerPosition = playerPosition;
        lastPieceCount = pieceCount;
        lastComfort = comfort;
        string line = Describe(player, piece, ghostPosition);
        if (line != lastText)
        {
            // Setting a TextMeshPro text rebuilds its mesh, so only do it when the line changed.
            lastText = line;
            text!.text = line;
        }

        SetActive(true);
    }

    public static void Reset()
    {
        root = null;
        text = null;
        lastText = string.Empty;
        lastGhost = null;
    }

    private static string Describe(Player player, Piece ghost, Vector3 ghostPosition)
    {
        Vector3 standing = player.transform.position;
        float radius = ComfortTweaks.comfortRadius.Value;
        string name = Localization.instance != null ? Localization.instance.Localize(ghost.m_name) : ghost.m_name;
        bool sheltered = ComfortTweaks.ignoreShelter.Value || player.InShelter();

        if (Vector3.Distance(standing, ghostPosition) >= radius)
        {
            return string.Format(ComfortPanel.T("ct_preview_outofrange", "{0}: too far from you to count ({1} m range)"), name, (int)radius);
        }

        if (!sheltered)
        {
            return string.Format(ComfortPanel.T("ct_preview_noshelter", "{0}: won't count here, you're not in shelter"), name);
        }

        Nearby.Clear();
        Piece.GetAllComfortPiecesInRadius(standing, radius, Nearby);
        int before = Level(Nearby, null);
        int after = Level(Nearby, ghost);
        int gain = after - before;

        // A fireplace or hot tub only gives comfort once it burns.
        string fuel = ghost.GetComponentInChildren<Fireplace>() != null ? " " + ComfortPanel.T("ct_preview_needsfuel", "(once lit)") : string.Empty;
        if (gain > 0)
        {
            return string.Format(ComfortPanel.T("ct_preview_gain", "{0}: +{1} comfort here ({2} → {3})"), name, gain, before, after) + fuel;
        }

        Piece? blocker = Nearby.FirstOrDefault(other =>
            (ghost.m_comfortGroup != Piece.ComfortGroup.None && other.m_comfortGroup == ghost.m_comfortGroup) ||
            Utils.GetPrefabName(other.gameObject) == Utils.GetPrefabName(ghost.gameObject));
        if (blocker != null)
        {
            string other = Localization.instance != null ? Localization.instance.Localize(blocker.m_name) : blocker.m_name;
            return string.Format(ComfortPanel.T("ct_preview_nogain", "{0}: no gain, {1} already counts"), name, other);
        }

        return string.Format(ComfortPanel.T("ct_preview_nogainplain", "{0}: no gain here"), name);
    }

    /// <summary>Vanilla comfort rules (SE_Rested.CalculateComfortLevel), sheltered, optionally with one extra piece.</summary>
    private static int Level(List<Piece> pieces, Piece? extra)
    {
        List<Piece> list = Scratch;
        list.Clear();
        list.AddRange(pieces);
        if (extra != null)
        {
            list.Add(extra);
        }

        // Same order as SE_Rested.PieceComfortSort, but the ghost sorts by its listed comfort: a fire's ghost has its flame
        // off, so GetComfort() is 0 and vanilla's sort would put it behind a weaker or unlit piece of its group.
        sortExtra = extra;
        list.Sort(ComfortSort);
        int level = 2;
        for (int i = 0; i < list.Count; i++)
        {
            Piece piece = list[i];
            if (i > 0)
            {
                Piece previous = list[i - 1];
                if ((piece.m_comfortGroup != Piece.ComfortGroup.None && piece.m_comfortGroup == previous.m_comfortGroup) ||
                    piece.m_name == previous.m_name)
                {
                    continue;
                }
            }

            level += Comfort(piece);
        }

        sortExtra = null;
        return level;
    }

    private static Piece? sortExtra;
    private static readonly Comparison<Piece> ComfortSort = CompareComfort;

    private static int Comfort(Piece piece) => piece == sortExtra ? piece.m_comfort : piece.GetComfort();

    private static int CompareComfort(Piece x, Piece y)
    {
        if (x.m_comfortGroup != y.m_comfortGroup)
        {
            return x.m_comfortGroup.CompareTo(y.m_comfortGroup);
        }

        int cx = Comfort(x), cy = Comfort(y);
        if (cx != cy)
        {
            return cy.CompareTo(cx);
        }

        return y.m_name.CompareTo(x.m_name);
    }

    private static void SetActive(bool active)
    {
        if (root != null && root.activeSelf != active)
        {
            root.SetActive(active);
        }
    }

    private static bool EnsureCreated()
    {
        if (root != null)
        {
            return true;
        }

        Hud? hud = Hud.instance;
        if (hud == null || hud.m_rootObject == null)
        {
            return false;
        }

        TMP_Text? source = hud.m_hoverName != null ? hud.m_hoverName : hud.GetComponentInChildren<TMP_Text>(true);
        if (source == null)
        {
            return false;
        }

        root = new GameObject("ComfortTweaks_BuildPreview", typeof(RectTransform), typeof(Image));
        root.SetActive(false);
        root.transform.SetParent(hud.m_rootObject.transform, false);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -90f);
        rect.sizeDelta = new Vector2(620f, 34f);
        Image background = root.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.55f);
        background.raycastTarget = false;

        var textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(root.transform, false);
        var textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        label.font = source.font;
        label.fontSharedMaterial = source.fontSharedMaterial;
        label.fontSize = 20f;
        label.color = new Color(1f, 0.74f, 0.36f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        text = label;
        root.AddComponent<Lifetime>();
        return true;
    }

    private sealed class Lifetime : MonoBehaviour
    {
        private void OnDestroy() => ComfortPreview.Reset();
    }
}
