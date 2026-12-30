using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ComfortTweaks.ui;

/// <summary>
/// While the comfort panel is open: a glow on the pieces that give comfort right now, and a ring on the
/// ground at the comfort range. The ring follows the terrain and is only rebuilt on a comfort scan or after
/// the player has moved a bit, never every frame. An optional dimmer copy draws through the ground.
/// </summary>
internal static class ComfortHighlight
{
    private const int RingSegments = 96;
    private const float RebuildDistance = 0.75f;
    private static readonly HashSet<GameObject> highlighted = new();
    private static readonly HashSet<GameObject> current = new();
    private static LineRenderer? ring;
    private static LineRenderer? ringThroughGround;
    private static Material? ringMaterial;
    private static Material? throughGroundMaterial;
    private static Vector3 ringCenter;
    private static float ringRadius = -1f;

    public static void Apply(Player player, IEnumerable<Piece> pieces, float radius)
    {
        ApplyGlow(ComfortTweaks.highlightComfortPieces.Value ? pieces : null);

        if (ComfortTweaks.showRangeRing.Value)
        {
            BuildRing(player, radius);
        }
        else
        {
            DestroyRing();
        }
    }

    /// <summary>Cheap per-frame check from the plugin's Update: only rebuilds after the player moved.</summary>
    public static void FollowPlayer(Player player)
    {
        if (ring == null || (player.transform.position - ringCenter).sqrMagnitude < RebuildDistance * RebuildDistance)
        {
            return;
        }

        BuildRing(player, ringRadius);
    }

    public static void Clear()
    {
        ApplyGlow(null);
        DestroyRing();
    }

    private static void ApplyGlow(IEnumerable<Piece>? pieces)
    {
        current.Clear();
        if (pieces != null)
        {
            foreach (Piece piece in pieces)
            {
                if (piece != null && piece.gameObject.scene.IsValid())
                {
                    current.Add(piece.gameObject);
                }
            }
        }

        if (MaterialMan.instance == null)
        {
            highlighted.Clear();
            return;
        }

        foreach (GameObject old in highlighted)
        {
            if (old != null && !current.Contains(old))
            {
                MaterialMan.instance.ResetValue(old, ShaderProps._EmissionColor);
            }
        }

        highlighted.Clear();
        Color glow = ComfortTweaks.highlightColor.Value * 0.35f;
        foreach (GameObject piece in current)
        {
            MaterialMan.instance.SetValue(piece, ShaderProps._EmissionColor, glow);
            highlighted.Add(piece);
        }
    }

    private static void BuildRing(Player player, float radius)
    {
        ring ??= CreateRing("ComfortTweaks_ComfortRing", ref ringMaterial, throughGround: false);
        if (ring == null)
        {
            return;
        }

        if (ComfortTweaks.ringThroughGround.Value)
        {
            ringThroughGround ??= CreateRing("ComfortTweaks_ComfortRingThroughGround", ref throughGroundMaterial, throughGround: true);
        }
        else if (ringThroughGround != null)
        {
            Object.Destroy(ringThroughGround.gameObject);
            ringThroughGround = null;
        }

        Color color = ComfortTweaks.ringColor.Value;
        ring.startColor = ring.endColor = color;
        if (ringThroughGround != null)
        {
            Color dim = new(color.r, color.g, color.b, color.a * 0.3f);
            ringThroughGround.startColor = ringThroughGround.endColor = dim;
        }

        ringRadius = radius;
        ringCenter = player.transform.position;
        ZoneSystem? zones = ZoneSystem.instance;
        float playerGround = zones != null ? zones.GetGroundHeight(ringCenter) : ringCenter.y;
        bool standingOnFloor = ringCenter.y > playerGround + 0.5f;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            var point = new Vector3(ringCenter.x + Mathf.Cos(angle) * radius, ringCenter.y, ringCenter.z + Mathf.Sin(angle) * radius);
            float ground = zones != null ? zones.GetGroundHeight(point) : ringCenter.y;
            // Hug the terrain; inside a raised building keep the ring at floor level unless the hill is higher.
            point.y = (standingOnFloor ? Mathf.Max(ground, ringCenter.y) : ground) + 0.15f;
            ring.SetPosition(i, point);
            ringThroughGround?.SetPosition(i, point);
        }
    }

    private static LineRenderer? CreateRing(string name, ref Material? material, bool throughGround)
    {
        material ??= CreateMaterial(throughGround);
        if (material == null)
        {
            return null;
        }

        var ringObject = new GameObject(name);
        LineRenderer line = ringObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = RingSegments;
        line.widthMultiplier = 0.07f;
        line.material = material;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    private static Material? CreateMaterial(bool throughGround)
    {
        Shader? shader = throughGround
            ? Shader.Find("UI/Default")
            : Shader.Find("Sprites/Default") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (shader == null)
        {
            ComfortTweaks.logger.LogWarning($"No shader found for the comfort range ring{(throughGround ? " (through ground)" : "")}; it is skipped.");
            return null;
        }

        var material = new Material(shader);
        if (throughGround)
        {
            // Ignore depth so the ring stays visible behind terrain and walls; drawn after normal transparents.
            material.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            material.renderQueue = 3100;
        }

        return material;
    }

    private static void DestroyRing()
    {
        if (ring != null)
        {
            Object.Destroy(ring.gameObject);
        }

        if (ringThroughGround != null)
        {
            Object.Destroy(ringThroughGround.gameObject);
        }

        ring = null;
        ringThroughGround = null;
        ringRadius = -1f;
    }
}
