using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace ComfortTweaks.ui;

/// <summary>
/// Comfort heatmap: floor tiles around the player coloured by the comfort level (and so the Rested time)
/// you would get standing there. For planning where the bed and chairs go and spotting dead corners.
/// Computed time-sliced in a coroutine (about 1 ms per frame), only while shown, and only again after the
/// player moves, a setting, comfort piece or fire changes, or the refresh interval passes. Drawn as one mesh.
/// </summary>
internal static class ComfortHeatmap
{
    private const float FrameBudgetMs = 1f;
    private const int MaxCells = 10000;
    // Safety refresh only: built or removed comfort pieces and fires going out are noticed within a second.
    private const float RefreshSeconds = 60f;
    private const float WatchSeconds = 1f;

    private static readonly int SolidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
    private static readonly List<Piece> Candidates = new();

    private static bool visible;
    private static bool dirty = true;
    private static bool computing;
    private static bool announce;
    private static Vector3 lastCenter;
    private static float lastBuilt;
    private static GameObject? root;
    private static Mesh? mesh;
    private static Material? material;
    private static readonly List<TextMeshPro> Labels = new();
    private static TMP_FontAsset? font;

    private const byte NoRoof = 1;
    private const byte NoFire = 2;

    public static bool Visible => visible;

    public static void Toggle()
    {
        visible = !visible;
        if (visible)
        {
            announce = true;
            // Show the last result at once if it's still for this spot; Tick refreshes it in the background.
            Player? player = Player.m_localPlayer;
            if (root != null && player != null && !dirty &&
                (player.transform.position - lastCenter).sqrMagnitude < MoveLimit() * MoveLimit())
            {
                root.SetActive(true);
                forceRefresh = true;
            }
            else
            {
                dirty = true;
            }
        }
        else
        {
            if (root != null)
            {
                root.SetActive(false);
            }

            Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, ComfortPanel.T("ct_heatmap_off", "Comfort heatmap off"));
        }
    }

    /// <summary>Settings changed: recompute on the next frame if shown.</summary>
    public static void Invalidate() => dirty = true;

    private static bool forceRefresh;
    private static float nextWatch;
    private static float rebuildWait = -1f;
    private static bool piecesChanged;
    private static int builtPieceCount = -1;
    private static int builtFireSignature;

    private static float MoveLimit() => Mathf.Max(3f, ComfortTweaks.heatmapRadius.Value / 4f);

    /// <summary>Cheap per-frame check from the plugin's Update.</summary>
    public static void Tick(ComfortTweaks host, Player? player)
    {
        if (!visible || computing)
        {
            return;
        }

        if (player == null)
        {
            Hide();
            return;
        }

        float moveLimit = MoveLimit();
        bool moved = (player.transform.position - lastCenter).sqrMagnitude > moveLimit * moveLimit;
        if (!dirty && Time.time >= nextWatch)
        {
            // Change-driven: a comfort piece built or removed anywhere, or a fire in range lit or gone out.
            nextWatch = Time.time + WatchSeconds;
            piecesChanged |= Piece.s_allComfortPieces.Count != builtPieceCount || FireSignature() != builtFireSignature;
        }

        bool stale = forceRefresh || piecesChanged || Time.time - lastBuilt > RefreshSeconds;
        bool due = stale || moved;
        // A setting change or showing the map with nothing cached starts at once; automatic refreshes wait for a quiet frame.
        if (dirty || (due && QuietFrame.Ready(ref rebuildWait)))
        {
            // Fill in from nothing only when there's no usable map on screen. A refresh in the same spot keeps the
            // old map up until the new one is ready, instead of shrinking to the nearest tiles and regrowing.
            // While walking, the old tiles stay where they were in the world and are still right, so they stay up too:
            // the partial draws (a full fill mesh each) were the slowest frames with the map open.
            bool progressive = root == null || !root.activeSelf ||
                               (player.transform.position - lastCenter).sqrMagnitude > ComfortTweaks.heatmapRadius.Value * ComfortTweaks.heatmapRadius.Value;
            // Only moving: tiles still inside the circle keep their samples, so just the new strip gets sampled.
            bool reuse = !dirty && !stale && gridReady;
            dirty = false;
            forceRefresh = false;
            piecesChanged = false;
            rebuildWait = -1f;
            host.StartCoroutine(Build(player, progressive, reuse));
        }
    }

    public static void Hide()
    {
        if (root != null)
        {
            Object.Destroy(root);
        }

        // The mesh isn't owned by the GameObject, so it would leak without this.
        if (mesh != null)
        {
            Object.Destroy(mesh);
        }

        root = null;
        mesh = null;
        Labels.Clear();
        gridReady = false;
    }

    private const byte NotStandable = 1;
    private const byte Valid = 2;
    private static readonly List<Vector3> DrawVertices = new();
    private static readonly List<Color> DrawColors = new();
    private static readonly List<int> DrawTriangles = new();
    private static readonly List<byte> DrawFlags = new();
    private static byte[] gridState = new byte[0];
    private static Vector3[] gridFloors = new Vector3[0];
    private static int[] gridLevels = new int[0];
    private static byte[] gridFlags = new byte[0];
    // Previous grid, kept for moving the map without sampling it all again.
    private static byte[] spareState = new byte[0];
    private static Vector3[] spareFloors = new Vector3[0];
    private static int[] spareLevels = new int[0];
    private static byte[] spareFlags = new byte[0];
    private static bool gridReady;
    private static Vector3 gridCenter;
    private static int gridSize;
    private static float gridCell;
    private static bool gridShelter;
    private static readonly List<int> Order = new();
    private static int orderSize = -1;
    private static float orderCell = -1f, orderRadius = -1f;
    private static readonly List<Vector3> DrawPositions = new();
    private static readonly List<int> DrawLevels = new();
    private static readonly string[] Numbers = new string[100];

    /// <summary>Tile indices inside the circle, nearest first, so the area around you shows up within a frame or two.</summary>
    private static List<int> VisitOrder(int size, int half, float cell, float radius)
    {
        if (size == orderSize && Mathf.Approximately(cell, orderCell) && Mathf.Approximately(radius, orderRadius))
        {
            return Order;
        }

        orderSize = size;
        orderCell = cell;
        orderRadius = radius;
        Order.Clear();

        // Nearest first by squared tile distance. Those are small whole numbers, so a counting pass orders them without
        // comparisons: a List.Sort with a lambda here was a 10+ ms frame the first time the map opened.
        int maxDistance = 2 * half * half;
        int[] counts = new int[maxDistance + 2];
        float limit = radius * radius / (cell * cell);
        for (int ix = -half; ix <= half; ix++)
        {
            for (int iz = -half; iz <= half; iz++)
            {
                int d = ix * ix + iz * iz;
                if (d <= limit)
                {
                    counts[d + 1]++;
                }
            }
        }

        for (int d = 1; d < counts.Length; d++)
        {
            counts[d] += counts[d - 1];
        }

        int total = counts[counts.Length - 1];
        for (int i = 0; i < total; i++)
        {
            Order.Add(0);
        }

        for (int ix = -half; ix <= half; ix++)
        {
            for (int iz = -half; iz <= half; iz++)
            {
                int d = ix * ix + iz * iz;
                if (d <= limit)
                {
                    Order[counts[d]++] = (ix + half) * size + iz + half;
                }
            }
        }

        return Order;
    }

    private static readonly int[] NeighbourX = { -1, 0, 1, -1, 1, -1, 0, 1 };
    private static readonly int[] NeighbourZ = { -1, -1, -1, 0, 0, 1, 1, 1 };

    private static IEnumerator Build(Player player, bool progressive, bool reuse)
    {
        computing = true;
        try
        {
            Vector3 start = player.transform.position;
            Vector3 center = start;
            float radius = Mathf.Clamp(ComfortTweaks.heatmapRadius.Value, 5, 40);
            float cell = Mathf.Clamp(ComfortTweaks.heatmapCellSize.Value, 0.5f, 4f);
            int half = Mathf.CeilToInt(radius / cell);
            while ((2 * half + 1) * (2 * half + 1) > MaxCells)
            {
                cell *= 1.25f;
                half = Mathf.CeilToInt(radius / cell);
            }

            int size = 2 * half + 1;
            // Tiles sit on a fixed world grid, so a moved map lines up with the old one tile for tile.
            center.x = Mathf.Round(center.x / cell) * cell;
            center.z = Mathf.Round(center.z / cell) * cell;
            float comfortRadius = ComfortTweaks.comfortRadius.Value;
            Candidates.Clear();
            Piece.GetAllComfortPiecesInRadius(center, radius + comfortRadius + 1f, Candidates);
            Candidates.Sort(SE_Rested.PieceComfortSort);
            builtPieceCount = Piece.s_allComfortPieces.Count;
            builtFireSignature = FireSignature();

            bool checkShelter = ComfortTweaks.heatmapShelterCheck.Value && !ComfortTweaks.ignoreShelter.Value;
            float waterLevel = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;

            // Grids and the visiting order are kept between rebuilds; only a changed radius or tile size makes new ones.
            int shiftX = 0, shiftZ = 0;
            bool shifting = reuse && gridState.Length == size * size && size == gridSize && Mathf.Approximately(cell, gridCell) &&
                            checkShelter == gridShelter && Mathf.Abs(center.y - gridCenter.y) < 0.5f;
            if (shifting)
            {
                shiftX = Mathf.RoundToInt((center.x - gridCenter.x) / cell);
                shiftZ = Mathf.RoundToInt((center.z - gridCenter.z) / cell);
                shifting = Mathf.Abs(shiftX) < size && Mathf.Abs(shiftZ) < size;
            }

            if (shifting)
            {
                // Same columns as last time: the sample cast starts from the old height, so keep it for the new tiles.
                center.y = gridCenter.y;
                (spareState, gridState) = (gridState, spareState);
                (spareFloors, gridFloors) = (gridFloors, spareFloors);
                (spareLevels, gridLevels) = (gridLevels, spareLevels);
                (spareFlags, gridFlags) = (gridFlags, spareFlags);
                if (gridState.Length != size * size)
                {
                    gridState = new byte[size * size];
                    gridFloors = new Vector3[size * size];
                    gridLevels = new int[size * size];
                    gridFlags = new byte[size * size];
                }
            }
            else if (gridState.Length != size * size)
            {
                gridState = new byte[size * size];
                gridFloors = new Vector3[size * size];
                gridLevels = new int[size * size];
                gridFlags = new byte[size * size];
            }

            System.Array.Clear(gridState, 0, gridState.Length);
            gridReady = false;

            byte[] state = gridState;
            Vector3[] floors = gridFloors;
            int[] levelGrid = gridLevels;
            byte[] flagGrid = gridFlags;
            List<int> order = VisitOrder(size, half, cell, radius);

            var stopwatch = Stopwatch.StartNew();
            int frames = 1;
            int nextPartial = 1;

            foreach (int index in order)
            {
                if (stopwatch.Elapsed.TotalMilliseconds > FrameBudgetMs)
                {
                    if (progressive && frames >= nextPartial)
                    {
                        // Show what's done so far: right away on the first frames, then every few frames.
                        // Fills only: the borders are most of the mesh and wait for the final draw.
                        SelectTiles(state, floors, levelGrid, flagGrid, size, checkShelter);
                        RunNow(BuildMesh(cell, borders: false, budget: null));
                        nextPartial = frames < 2 ? frames + 1 : frames + 10;
                    }

                    yield return null;
                    frames++;
                    if (!visible || Player.m_localPlayer != player)
                    {
                        yield break;
                    }

                    stopwatch.Restart();
                }

                int ix = index / size - half, iz = index % size - half;
                if (shifting)
                {
                    // Index 0 in state means "not sampled", so only Valid or NotStandable from the old grid is copied.
                    int ox = ix + shiftX + half, oz = iz + shiftZ + half;
                    if (ox >= 0 && oz >= 0 && ox < size && oz < size)
                    {
                        int old = ox * size + oz;
                        if (spareState[old] != 0)
                        {
                            state[index] = spareState[old];
                            floors[index] = spareFloors[old];
                            levelGrid[index] = spareLevels[old];
                            flagGrid[index] = spareFlags[old];
                            continue;
                        }
                    }
                }

                state[index] = Sample(center + new Vector3(ix * cell, 0f, iz * cell), waterLevel, checkShelter, comfortRadius,
                    out floors[index], out levelGrid[index], out flagGrid[index]);
            }

            if (!visible)
            {
                yield break;
            }

            // The full mesh with borders is built across frames too (it was a 4-11 ms frame); applied in one go at the end.
            SelectTiles(state, floors, levelGrid, flagGrid, size, checkShelter);
            List<Vector3> positions = DrawPositions;
            List<int> levels = DrawLevels;
            IEnumerator meshing = BuildMesh(cell, borders: true, budget: stopwatch);
            while (meshing.MoveNext())
            {
                yield return null;
                frames++;
                if (!visible)
                {
                    yield break;
                }

                stopwatch.Restart();
            }

            // Labels are created a few per frame: making ~1,000 texts at once was the one long frame in profiling.
            IEnumerator labels = DrawLabels(positions, levels, cell);
            while (labels.MoveNext())
            {
                yield return labels.Current;
                if (!visible)
                {
                    yield break;
                }
            }

            lastCenter = start;
            if (!shifting)
            {
                // A full sample; a shifted map keeps the time of the last full one, so the minute refresh still happens.
                lastBuilt = Time.time;
            }

            gridReady = true;
            gridCenter = center;
            gridSize = size;
            gridCell = cell;
            gridShelter = checkShelter;

            if (announce && levels.Count > 0)
            {
                announce = false;
                int min = int.MaxValue, max = 0;
                foreach (int level in levels)
                {
                    min = Mathf.Min(min, level);
                    max = Mathf.Max(max, level);
                }

                player.Message(MessageHud.MessageType.TopLeft, string.Format(
                    ComfortPanel.T("ct_heatmap_on", "Comfort heatmap: {0} to {1} here, best spot gives {2} min Rested"),
                    min, max, Mathf.RoundToInt(RestedSeconds(max) / 60f)));
            }
        }
        finally
        {
            computing = false;
        }
    }

    /// <summary>Changes when a piece the map counted starts or stops giving comfort (a fire lit or burnt out).</summary>
    private static int FireSignature()
    {
        int signature = 0;
        for (int i = 0; i < Candidates.Count; i++)
        {
            Piece piece = Candidates[i];
            if (piece != null && piece.GetComfort() > 0)
            {
                signature = signature * 31 + i + 1;
            }
        }

        return signature;
    }

    /// <summary>One tile: floor under it, whether a player can stand there, and its comfort, roof and fire state.</summary>
    private static byte Sample(Vector3 column, float waterLevel, bool checkShelter, float comfortRadius,
        out Vector3 floor, out int level, out byte flag)
    {
        floor = default;
        level = 0;
        flag = 0;

        // Floor of the storey the player is on: cast down from just above their feet.
        if (!Physics.Raycast(column + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 8f, SolidMask, QueryTriggerInteraction.Ignore))
        {
            return NotStandable;
        }

        // Too steep to stand on, under water, or no headroom (inside a wall or under a low beam).
        if (hit.normal.y < 0.7f || hit.point.y < waterLevel - 0.3f ||
            Physics.Raycast(hit.point + Vector3.up * 0.1f, Vector3.up, 1.6f, SolidMask, QueryTriggerInteraction.Ignore))
        {
            return NotStandable;
        }

        floor = hit.point;
        Vector3 body = floor + Vector3.up * 1f;
        bool sheltered = !checkShelter || InShelter(body);
        if (checkShelter && !sheltered)
        {
            flag |= NoRoof;
        }

        if (EffectArea.IsPointInsideArea(body, EffectArea.Type.Heat) == null)
        {
            flag |= NoFire;
        }

        level = ComfortAt(floor, sheltered, comfortRadius);
        return Valid;
    }

    /// <summary>
    /// Picks the tiles worth showing and draws them. A tile without roof (or fire) only shows when a neighbour has
    /// one, so the edges of a base are visible but not the whole outdoors. If no tile has a roof (or fire) at all,
    /// that filter is skipped, so you can still plan an open area.
    /// </summary>
    private static void SelectTiles(byte[] state, Vector3[] floors, int[] levelGrid, byte[] flagGrid, int size, bool checkShelter)
    {
        bool anyRoof = false, anyFire = false;
        for (int i = 0; i < state.Length; i++)
        {
            if (state[i] == Valid)
            {
                anyRoof |= (flagGrid[i] & NoRoof) == 0;
                anyFire |= (flagGrid[i] & NoFire) == 0;
            }
        }

        bool filterRoof = checkShelter && anyRoof;
        bool markFire = ComfortTweaks.heatmapShowNoFire.Value;
        List<Vector3> positions = DrawPositions;
        List<int> levels = DrawLevels;
        positions.Clear();
        levels.Clear();
        List<byte> flags = DrawFlags;
        flags.Clear();
        for (int i = 0; i < state.Length; i++)
        {
            if (state[i] != Valid)
            {
                continue;
            }

            byte flag = flagGrid[i];
            if ((filterRoof && (flag & NoRoof) != 0 && !NeighbourWithout(state, flagGrid, size, i, NoRoof)) ||
                (anyFire && (flag & NoFire) != 0 && !NeighbourWithout(state, flagGrid, size, i, NoFire)))
            {
                continue;
            }

            positions.Add(floors[i]);
            levels.Add(levelGrid[i]);
            flags.Add(markFire ? flag : (byte)(flag & ~NoFire));
        }
    }

    private static void RunNow(IEnumerator work)
    {
        while (work.MoveNext())
        {
        }
    }

    private static bool NeighbourWithout(byte[] state, byte[] flagGrid, int size, int index, byte missing)
    {
        int x = index / size, z = index % size;
        for (int n = 0; n < NeighbourX.Length; n++)
        {
            int nx = x + NeighbourX[n], nz = z + NeighbourZ[n];
            if (nx < 0 || nz < 0 || nx >= size || nz >= size)
            {
                continue;
            }

            int other = nx * size + nz;
            if (state[other] == Valid && (flagGrid[other] & missing) == 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Same rules as SE_Rested.CalculateComfortLevel, against the pre-sorted nearby pieces.</summary>
    private static int ComfortAt(Vector3 point, bool sheltered, float comfortRadius)
    {
        int level = 1;
        if (!sheltered)
        {
            return level;
        }

        level++;
        Piece? previous = null;
        foreach (Piece piece in Candidates)
        {
            if (piece == null || Vector3.Distance(point, piece.transform.position) >= comfortRadius)
            {
                continue;
            }

            // Like vanilla, compare with the previous piece in range whether or not it counted.
            bool duplicate = previous != null &&
                             ((piece.m_comfortGroup != Piece.ComfortGroup.None && piece.m_comfortGroup == previous.m_comfortGroup) ||
                              piece.m_name == previous.m_name);
            previous = piece;
            if (!duplicate)
            {
                level += piece.GetComfort();
            }
        }

        return level;
    }

    private static bool InShelter(Vector3 point)
    {
        // Same thresholds as Player.InShelter.
        Cover.GetCoverForPoint(point, out float cover, out bool underRoof, 0.5f);
        return cover >= 0.8f && underRoof;
    }

    private static float RestedSeconds(int comfort)
    {
        // Comfort Tweaks' own Rested settings (the ObjectDB copy still holds Valheim's defaults; ours apply in Setup).
        return ComfortTweaks.baseRestedTime.Value + (comfort - 1) * ComfortTweaks.restedPerComfort.Value;
    }

    /// <summary>
    /// Builds the tile mesh from the selected tiles. With a budget it pauses (yields) whenever the frame's share is
    /// used up and carries on next frame; the mesh on screen only changes once everything is ready.
    /// </summary>
    private static IEnumerator BuildMesh(float cell, bool borders, Stopwatch? budget)
    {
        List<Vector3> positions = DrawPositions;
        List<int> levels = DrawLevels;
        List<byte> flags = DrawFlags;
        int max = 1;
        foreach (int level in levels)
        {
            max = Mathf.Max(max, level);
        }

        Color low = ComfortTweaks.heatmapLowColor.Value;
        Color high = ComfortTweaks.heatmapHighColor.Value;
        Color best = ComfortTweaks.heatmapBestColor.Value;
        bool markBest = ComfortTweaks.heatmapHighlightBest.Value;
        Color fireBorder = ComfortTweaks.heatmapNoFireBorder.Value;
        Color roofBorder = ComfortTweaks.heatmapNoRoofBorder.Value;
        float h = cell * 0.46f;
        float edge = Mathf.Max(0.04f, cell * 0.07f);

        // Reused between draws: a rebuild used to allocate ~170 KB of lists every time.
        List<Vector3> vertices = DrawVertices;
        List<Color> colors = DrawColors;
        List<int> triangles = DrawTriangles;
        vertices.Clear();
        colors.Clear();
        triangles.Clear();
        for (int i = 0; i < positions.Count; i++)
        {
            if (budget != null && (i & 31) == 0 && budget.Elapsed.TotalMilliseconds > FrameBudgetMs)
            {
                yield return null;
            }

            Vector3 p = positions[i] + Vector3.up * 0.06f;
            int level = levels[i];
            float t = max <= 1 ? 0f : (level - 1f) / (max - 1f);
            Color fill = markBest && level >= max && max > 2 ? best : Color.Lerp(low, high, t);
            AddQuad(vertices, colors, triangles, p, h, h, fill);
            if (!borders)
            {
                continue;
            }

            // Borders sit just above the fill so the comfort colour still shows inside.
            // No roof: white border. No fire: black border. Both: one border of alternating dashes.
            Vector3 b = p + Vector3.up * 0.005f;
            bool noRoof = (flags[i] & NoRoof) != 0;
            bool noFire = (flags[i] & NoFire) != 0;
            if (noRoof && noFire)
            {
                AddDashedFrame(vertices, colors, triangles, b, h, edge, roofBorder, fireBorder);
            }
            else if (noRoof)
            {
                AddFrame(vertices, colors, triangles, b, h, edge, roofBorder);
            }
            else if (noFire)
            {
                AddFrame(vertices, colors, triangles, b, h, edge, fireBorder);
            }
        }

        EnsureObjects();
        if (mesh != null && root != null)
        {
            if (!root.activeSelf)
            {
                root.SetActive(true);
            }

            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }
    }

    private static void AddQuad(List<Vector3> v, List<Color> c, List<int> t, Vector3 center, float hx, float hz, Color color)
    {
        int start = v.Count;
        v.Add(center + new Vector3(-hx, 0f, -hz));
        v.Add(center + new Vector3(-hx, 0f, hz));
        v.Add(center + new Vector3(hx, 0f, hz));
        v.Add(center + new Vector3(hx, 0f, -hz));
        c.Add(color);
        c.Add(color);
        c.Add(color);
        c.Add(color);
        t.Add(start);
        t.Add(start + 1);
        t.Add(start + 2);
        t.Add(start);
        t.Add(start + 2);
        t.Add(start + 3);
    }

    /// <summary>A square ring of the given half size and thickness, as four strips.</summary>
    private static void AddFrame(List<Vector3> v, List<Color> c, List<int> t, Vector3 center, float half, float width, Color color)
    {
        float mid = half - width / 2f;
        AddQuad(v, c, t, center + new Vector3(0f, 0f, mid), half, width / 2f, color);
        AddQuad(v, c, t, center + new Vector3(0f, 0f, -mid), half, width / 2f, color);
        AddQuad(v, c, t, center + new Vector3(mid, 0f, 0f), width / 2f, half - width, color);
        AddQuad(v, c, t, center + new Vector3(-mid, 0f, 0f), width / 2f, half - width, color);
    }

    /// <summary>Like AddFrame, but each side is split into dashes alternating between two colours.</summary>
    private static void AddDashedFrame(List<Vector3> v, List<Color> c, List<int> t, Vector3 center, float half, float width,
        Color first, Color second)
    {
        const int dashes = 4;
        float length = half * 2f / dashes;
        float mid = half - width / 2f;
        for (int d = 0; d < dashes; d++)
        {
            float along = -half + length * (d + 0.5f);
            Color a = d % 2 == 0 ? first : second;
            Color b = d % 2 == 0 ? second : first;
            AddQuad(v, c, t, center + new Vector3(along, 0f, mid), length / 2f, width / 2f, a);
            AddQuad(v, c, t, center + new Vector3(-along, 0f, -mid), length / 2f, width / 2f, a);
            AddQuad(v, c, t, center + new Vector3(mid, 0f, -along), width / 2f, length / 2f, b);
            AddQuad(v, c, t, center + new Vector3(-mid, 0f, along), width / 2f, length / 2f, b);
        }
    }

    private const int MaxLabels = 1600;

    /// <summary>Optional comfort number lying flat on each tile, from a reused pool of world-space texts.</summary>
    private static IEnumerator DrawLabels(List<Vector3> positions, List<int> levels, float cell)
    {
        var budget = Stopwatch.StartNew();
        bool show = ComfortTweaks.heatmapShowNumbers.Value && root != null;
        int count = show ? Mathf.Min(positions.Count, MaxLabels) : 0;
        if (show && font == null)
        {
            font = FindFont();
        }

        for (int i = 0; i < count; i++)
        {
            if (i >= Labels.Count)
            {
                // Inactive until the font is set: TextMeshPro's Awake on an active object logs a missing-font warning per label.
                var go = new GameObject("ComfortLabel");
                go.SetActive(false);
                go.transform.SetParent(root!.transform, false);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                TextMeshPro text = go.AddComponent<TextMeshPro>();
                if (font != null)
                {
                    text.font = font;
                }

                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.color = Color.white;
                text.outlineWidth = 0.25f;
                text.outlineColor = Color.black;
                text.rectTransform.sizeDelta = new Vector2(2f, 1f);
                Labels.Add(text);
            }

            if (budget.Elapsed.TotalMilliseconds > FrameBudgetMs)
            {
                yield return null;
                if (root == null)
                {
                    yield break;
                }

                budget.Restart();
            }

            TextMeshPro label = Labels[i];
            label.gameObject.SetActive(true);
            label.transform.position = positions[i] + Vector3.up * 0.08f;
            label.fontSize = Mathf.Clamp(cell * 4f, 1.5f, 10f);
            string number = Number(levels[i]);
            if (!ReferenceEquals(label.text, number))
            {
                // TextMeshPro rebuilds its mesh on every text set, so skip labels that already show this number.
                label.text = number;
            }
        }

        for (int i = count; i < Labels.Count; i++)
        {
            Labels[i].gameObject.SetActive(false);
        }
    }

    private static string Number(int level)
    {
        if (level < 0 || level >= Numbers.Length)
        {
            return level.ToString();
        }

        return Numbers[level] ??= level.ToString();
    }

    private static TMP_FontAsset? FindFont()
    {
        TMP_FontAsset? fallback = null;
        foreach (TMP_FontAsset asset in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (asset.name.Contains("Averia"))
            {
                return asset;
            }

            fallback ??= asset;
        }

        return fallback;
    }

    private static void EnsureObjects()
    {
        if (root != null)
        {
            return;
        }

        root = new GameObject("ComfortTweaks_Heatmap");
        mesh = new Mesh { name = "ComfortHeatmap" };
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = root.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if (material == null)
        {
            material = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3000 };
        }

        renderer.sharedMaterial = material;
    }
}
