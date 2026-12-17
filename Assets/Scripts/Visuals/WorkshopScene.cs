using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NutCrown.Visuals
{
    /// <summary>
    /// Procedural carpenter's workshop that surrounds the puzzle board: a plank workbench,
    /// a back wall with a pegboard of hanging tools, shelves with jars and boxes, a window,
    /// and tools, offcuts and loose screws lying on the bench.
    /// Everything is built from two unit meshes (cube, cylinder) scaled per part, so it costs
    /// no assets. The layout is seeded by the level number: each level gets its own wood,
    /// wall paint, time of day in the window and tool arrangement.
    /// Nothing here has colliders, so it never interferes with bolt picking.
    /// </summary>
    public sealed class WorkshopScene
    {
        private const float BenchTop = -0.36f;

        private readonly MaterialLibrary _materials;
        private Transform _root;
        private Rng _rng;
        private Theme _theme;
        private float _wallZ;

        public WorkshopScene(MaterialLibrary materials)
        {
            _materials = materials;
        }

        // ------------------------------------------------------------------ themes
        private struct Theme
        {
            public Color WoodA, WoodB, WoodC, WoodDark;
            public Color Wall, WallTrim;
            public Color Pegboard;
            public Color Sky, SkyLow;
        }

        // Bounded colour sets keep the material cache small (materials are cached by colour).
        private static readonly Color[][] Woods =
        {
            new[] { C(0.80f, 0.56f, 0.32f), C(0.74f, 0.50f, 0.28f), C(0.86f, 0.62f, 0.38f), C(0.45f, 0.28f, 0.14f) }, // oak
            new[] { C(0.52f, 0.33f, 0.20f), C(0.46f, 0.29f, 0.17f), C(0.58f, 0.38f, 0.23f), C(0.28f, 0.17f, 0.10f) }, // walnut
            new[] { C(0.93f, 0.78f, 0.56f), C(0.88f, 0.72f, 0.50f), C(0.96f, 0.84f, 0.62f), C(0.62f, 0.45f, 0.28f) }, // maple
            new[] { C(0.74f, 0.38f, 0.24f), C(0.68f, 0.33f, 0.21f), C(0.80f, 0.44f, 0.28f), C(0.40f, 0.18f, 0.11f) }, // cherry
        };

        private static readonly Color[][] Walls =
        {
            new[] { C(0.95f, 0.86f, 0.66f), C(0.62f, 0.44f, 0.26f) }, // cream
            new[] { C(0.55f, 0.74f, 0.62f), C(0.30f, 0.46f, 0.36f) }, // sage
            new[] { C(0.85f, 0.50f, 0.36f), C(0.52f, 0.27f, 0.18f) }, // terracotta
            new[] { C(0.46f, 0.62f, 0.84f), C(0.24f, 0.34f, 0.52f) }, // workshop blue
            new[] { C(0.98f, 0.74f, 0.30f), C(0.62f, 0.40f, 0.14f) }, // mustard
        };

        private static readonly Color[][] Skies =
        {
            new[] { C(0.62f, 0.84f, 1.00f), C(0.98f, 0.92f, 0.76f) }, // morning
            new[] { C(0.36f, 0.66f, 1.00f), C(0.70f, 0.88f, 1.00f) }, // midday
            new[] { C(1.00f, 0.56f, 0.32f), C(1.00f, 0.82f, 0.46f) }, // sunset
            new[] { C(0.10f, 0.12f, 0.34f), C(0.32f, 0.22f, 0.52f) }, // night
        };

        private static readonly Color Metal = C(0.78f, 0.80f, 0.86f);
        private static readonly Color DarkMetal = C(0.32f, 0.34f, 0.40f);
        private static readonly Color[] Plastics =
        {
            C(1.00f, 0.20f, 0.20f), C(0.10f, 0.50f, 1.00f), C(1.00f, 0.80f, 0.05f),
            C(0.10f, 0.80f, 0.30f), C(1.00f, 0.50f, 0.05f), C(0.65f, 0.20f, 1.00f),
        };

        private static Color C(float r, float g, float b) => new Color(r, g, b);

        // ------------------------------------------------------------------ build
        /// <summary>
        /// Builds the workshop for a level under <paramref name="parent"/> (the board root, which is
        /// cleared between levels). <paramref name="boardWidth"/>/<paramref name="boardDepth"/> mark the
        /// area kept free for the puzzle.
        /// </summary>
        public void Build(Transform parent, int levelNumber, float boardWidth, float boardDepth)
        {
            _rng = new Rng(levelNumber * 7919 + 17);
            int l = Mathf.Max(0, levelNumber - 1);
            Color[] wood = Woods[l % Woods.Length];
            Color[] wall = Walls[(l / 2 + l) % Walls.Length];
            Color[] sky = Skies[(l / 3) % Skies.Length];
            _theme = new Theme
            {
                WoodA = wood[0], WoodB = wood[1], WoodC = wood[2], WoodDark = wood[3],
                Wall = wall[0], WallTrim = wall[1],
                Pegboard = C(0.86f, 0.70f, 0.48f),
                Sky = sky[0], SkyLow = sky[1],
            };

            _root = new GameObject("Workshop").transform;
            _root.SetParent(parent, false);
            _wallZ = boardDepth * 0.5f + 1.6f;

            BuildBench();
            BuildWall();
            BuildWindow(_rng.Chance(0.5f) ? -1f : 1f);
            BuildPegboard();
            BuildShelf();
            ScatterBenchItems(boardWidth, boardDepth);
        }

        // ------------------------------------------------------------------ bench + wall
        private void BuildBench()
        {
            // Under-layer (seen through the plank gaps) and plank top running front to back.
            const float width = 26f;
            float front = -14f;
            float depth = _wallZ - front;
            Box("BenchBase", new Vector3(0f, BenchTop - 0.32f, front + depth * 0.5f), new Vector3(width, 0.6f, depth), _theme.WoodDark, 0.2f);

            const float plank = 1.05f;
            int count = Mathf.CeilToInt(width / plank);
            for (int i = 0; i < count; i++)
            {
                float x = -width * 0.5f + plank * (i + 0.5f);
                Color c = Pick(_theme.WoodA, _theme.WoodB, _theme.WoodC);
                Box("Plank", new Vector3(x, BenchTop - 0.06f, front + depth * 0.5f), new Vector3(plank - 0.04f, 0.12f, depth), c, 0.35f);
            }
            // Front lip of the bench.
            Box("BenchEdge", new Vector3(0f, BenchTop - 0.1f, front), new Vector3(width, 0.3f, 0.25f), _theme.WoodDark, 0.3f);
        }

        private void BuildWall()
        {
            const float width = 26f;
            const float height = 16f;
            float z = _wallZ + 0.15f;
            Box("Wall", new Vector3(0f, BenchTop + height * 0.5f, z + 0.15f), new Vector3(width, height, 0.3f), _theme.Wall, 0.1f);
            // Skirting board and a chair rail add depth.
            Box("Skirting", new Vector3(0f, BenchTop + 0.18f, z - 0.02f), new Vector3(width, 0.36f, 0.12f), _theme.WallTrim, 0.3f);
            Box("Rail", new Vector3(0f, BenchTop + 5.6f, z - 0.02f), new Vector3(width, 0.14f, 0.1f), _theme.WallTrim, 0.3f);
            // Vertical boards on the lower wall.
            for (float x = -12.5f; x <= 12.5f; x += 1.3f)
                Box("WallBoard", new Vector3(x, BenchTop + 2.4f, z - 0.005f), new Vector3(0.05f, 4.2f, 0.02f), _theme.WallTrim, 0.1f);
        }

        private void BuildWindow(float side)
        {
            float x = side * _rng.Range(4.2f, 4.7f);
            float y = BenchTop + 3.6f;
            float z = _wallZ;
            const float w = 2.0f;
            const float h = 2.2f;
            // Sky: two bands (horizon glow below) drawn unlit so the time of day reads clearly.
            Quad("SkyTop", new Vector3(x, y + h * 0.25f, z - 0.01f), new Vector2(w, h * 0.5f), _theme.Sky);
            Quad("SkyLow", new Vector3(x, y - h * 0.25f, z - 0.01f), new Vector2(w, h * 0.5f), _theme.SkyLow);
            Color frame = _theme.WoodDark;
            Box("FrameT", new Vector3(x, y + h * 0.5f, z - 0.08f), new Vector3(w + 0.3f, 0.16f, 0.16f), frame, 0.3f);
            Box("FrameB", new Vector3(x, y - h * 0.5f, z - 0.12f), new Vector3(w + 0.5f, 0.16f, 0.3f), frame, 0.3f);
            Box("FrameL", new Vector3(x - w * 0.5f, y, z - 0.08f), new Vector3(0.16f, h, 0.16f), frame, 0.3f);
            Box("FrameR", new Vector3(x + w * 0.5f, y, z - 0.08f), new Vector3(0.16f, h, 0.16f), frame, 0.3f);
            Box("MullionV", new Vector3(x, y, z - 0.06f), new Vector3(0.08f, h, 0.08f), frame, 0.3f);
            Box("MullionH", new Vector3(x, y, z - 0.06f), new Vector3(w, 0.08f, 0.08f), frame, 0.3f);
            // A little potted plant on the sill now and then.
            if (_rng.Chance(0.6f))
            {
                Vector3 pot = new Vector3(x + _rng.Range(-0.8f, 0.8f), y - h * 0.5f + 0.25f, z - 0.2f);
                Cylinder("Pot", pot, new Vector3(0.32f, 0.36f, 0.32f), C(0.82f, 0.42f, 0.26f), 0.3f);
                Cylinder("Leaves", pot + new Vector3(0f, 0.36f, 0f), new Vector3(0.5f, 0.4f, 0.5f), C(0.20f, 0.72f, 0.30f), 0.2f);
            }
        }

        // ------------------------------------------------------------------ pegboard with tools
        private void BuildPegboard()
        {
            float z = _wallZ - 0.02f;
            float cx = _rng.Range(-0.4f, 0.4f);
            float bottom = BenchTop + 0.5f;
            const float w = 5.0f;
            const float h = 3.4f;
            Box("Pegboard", new Vector3(cx, bottom + h * 0.5f, z), new Vector3(w, h, 0.06f), _theme.Pegboard, 0.15f);
            // Peg holes.
            Color hole = C(0.35f, 0.26f, 0.16f);
            for (float px = cx - w * 0.5f + 0.25f; px < cx + w * 0.5f - 0.1f; px += 0.4f)
                for (float py = bottom + 0.25f; py < bottom + h - 0.1f; py += 0.4f)
                    Quad("Hole", new Vector3(px, py, z - 0.035f), new Vector2(0.06f, 0.06f), hole);

            // Hang 5-7 tools in slots across the board.
            int slots = 5;
            float slotW = w / slots;
            for (int i = 0; i < slots; i++)
            {
                if (_rng.Chance(0.15f)) continue;
                float x = cx - w * 0.5f + slotW * (i + 0.5f) + _rng.Range(-0.1f, 0.1f);
                float y = bottom + h * _rng.Range(0.42f, 0.6f);
                Transform tool = MakeTool(_rng.Next(ToolKinds));
                // Tools are modelled lying flat (long axis X); stand them up against the wall.
                tool.localRotation = Quaternion.Euler(-90f, 0f, 90f + _rng.Range(-12f, 12f));
                tool.localPosition = new Vector3(x, y, z - 0.12f);
                tool.localScale = Vector3.one * 1.1f;
            }
        }

        private void BuildShelf()
        {
            // Above the pegboard, shifted a little left or right each level.
            float x = _rng.Range(-1.2f, 1.2f);
            float y = BenchTop + 4.35f;
            float z = _wallZ - 0.35f;
            Color wood = _theme.WoodB;
            Box("Shelf", new Vector3(x, y, z), new Vector3(2.6f, 0.1f, 0.7f), wood, 0.3f);
            Box("Bracket", new Vector3(x - 1.1f, y - 0.25f, z + 0.2f), new Vector3(0.08f, 0.5f, 0.3f), DarkMetal, 0.5f);
            Box("Bracket", new Vector3(x + 1.1f, y - 0.25f, z + 0.2f), new Vector3(0.08f, 0.5f, 0.3f), DarkMetal, 0.5f);

            float px = x - 1.1f;
            while (px < x + 1.0f)
            {
                float kind = _rng.Value();
                if (kind < 0.4f)
                {
                    // Jar of screws: glass-ish body with a coloured lid.
                    float hJar = _rng.Range(0.35f, 0.55f);
                    Cylinder("Jar", new Vector3(px + 0.18f, y + 0.05f + hJar * 0.5f, z), new Vector3(0.34f, hJar, 0.34f), C(0.80f, 0.90f, 0.95f), 0.9f);
                    Cylinder("Lid", new Vector3(px + 0.18f, y + 0.08f + hJar, z), new Vector3(0.36f, 0.06f, 0.36f), Pick(Plastics), 0.6f);
                    px += 0.42f;
                }
                else if (kind < 0.75f)
                {
                    float bw = _rng.Range(0.4f, 0.6f);
                    float bh = _rng.Range(0.3f, 0.5f);
                    Box("Box", new Vector3(px + bw * 0.5f, y + 0.05f + bh * 0.5f, z), new Vector3(bw, bh, 0.45f), Pick(Plastics), 0.3f);
                    px += bw + 0.06f;
                }
                else
                {
                    // Paint can.
                    Cylinder("PaintCan", new Vector3(px + 0.2f, y + 0.25f, z), new Vector3(0.38f, 0.4f, 0.38f), Pick(Plastics), 0.5f);
                    Cylinder("CanRim", new Vector3(px + 0.2f, y + 0.46f, z), new Vector3(0.4f, 0.03f, 0.4f), Metal, 0.8f);
                    px += 0.44f;
                }
            }
        }

        // ------------------------------------------------------------------ bench clutter
        private void ScatterBenchItems(float boardWidth, float boardDepth)
        {
            float freeX = boardWidth * 0.5f + 0.55f;
            float freeZ = boardDepth * 0.5f + 0.45f;

            // Big tools placed around the board: left side, right side, behind and in front.
            var spots = new List<Vector3>
            {
                new Vector3(-freeX - 0.9f, 0f, _rng.Range(-freeZ * 0.6f, freeZ * 0.6f)),
                new Vector3(freeX + 0.9f, 0f, _rng.Range(-freeZ * 0.6f, freeZ * 0.6f)),
                new Vector3(_rng.Range(-boardWidth * 0.35f, boardWidth * 0.35f), 0f, freeZ + 0.5f),
                new Vector3(_rng.Range(-boardWidth * 0.4f, boardWidth * 0.4f), 0f, -freeZ - 0.9f),
                new Vector3(-freeX - 0.8f, 0f, -freeZ - 0.6f),
                new Vector3(freeX + 0.8f, 0f, freeZ + 0.2f),
            };
            Shuffle(spots);
            int tools = 3 + _rng.Next(3);
            for (int i = 0; i < tools && i < spots.Count; i++)
            {
                Transform tool = MakeTool(_rng.Next(ToolKinds));
                tool.localRotation = Quaternion.Euler(0f, _rng.Range(0f, 360f), 0f);
                tool.localPosition = new Vector3(spots[i].x, BenchTop, spots[i].z);
            }

            // Wood offcuts stacked off to one side.
            float side = _rng.Chance(0.5f) ? -1f : 1f;
            Vector3 stack = new Vector3(side * (freeX + 1.4f), BenchTop, _rng.Range(-1f, 1.5f));
            int pieces = 2 + _rng.Next(3);
            for (int i = 0; i < pieces; i++)
            {
                Color c = Pick(_theme.WoodA, _theme.WoodC, _theme.WoodB);
                var piece = Box("Offcut", Vector3.zero, new Vector3(_rng.Range(1.2f, 2f), 0.16f, _rng.Range(0.35f, 0.55f)), c, 0.3f);
                piece.localPosition = stack + new Vector3(_rng.Range(-0.1f, 0.1f), 0.08f + i * 0.16f, _rng.Range(-0.1f, 0.1f));
                piece.localRotation = Quaternion.Euler(0f, 80f + _rng.Range(-15f, 15f), 0f);
            }

            // Loose screws and nuts, sawdust patches.
            int bits = 8 + _rng.Next(8);
            for (int i = 0; i < bits; i++)
            {
                Vector3 p = RandomOutside(freeX, freeZ);
                if (_rng.Chance(0.5f))
                {
                    Transform s = Cylinder("Screw", p + new Vector3(0f, 0.04f, 0f), new Vector3(0.05f, 0.18f, 0.05f), Metal, 0.85f, 0.9f);
                    s.localRotation = Quaternion.Euler(90f, _rng.Range(0f, 360f), 0f);
                }
                else
                {
                    Cylinder("SmallNut", p + new Vector3(0f, 0.04f, 0f), new Vector3(0.18f, 0.08f, 0.18f), Metal, 0.85f, 0.9f);
                }
            }
            int dust = 3 + _rng.Next(3);
            for (int i = 0; i < dust; i++)
            {
                Vector3 p = RandomOutside(freeX, freeZ);
                float s = _rng.Range(0.6f, 1.2f);
                Cylinder("Sawdust", p + new Vector3(0f, 0.005f, 0f), new Vector3(s, 0.01f, s * 0.7f), _theme.WoodC, 0.05f);
            }
        }

        private Vector3 RandomOutside(float freeX, float freeZ)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                var p = new Vector3(_rng.Range(-freeX - 2.2f, freeX + 2.2f), BenchTop, _rng.Range(-freeZ - 2.5f, _wallZ - 0.3f));
                if (Mathf.Abs(p.x) > freeX || Mathf.Abs(p.z) > freeZ) return p;
            }
            return new Vector3(freeX + 1f, BenchTop, 0f);
        }

        // ------------------------------------------------------------------ tools
        private const int ToolKinds = 8;

        /// <summary>Builds a tool lying flat on the XZ plane, long axis along X, origin at its base.</summary>
        private Transform MakeTool(int kind)
        {
            var t = new GameObject("Tool").transform;
            t.SetParent(_root, false);
            Color handle = Pick(Plastics);
            switch (kind)
            {
                case 0: // Hammer
                    Part(t, true, new Vector3(0f, 0.07f, 0f), new Vector3(0.13f, 0.6f, 0.13f), _theme.WoodC, 0.4f, Quaternion.Euler(0f, 0f, 90f));
                    Part(t, false, new Vector3(0.62f, 0.1f, 0f), new Vector3(0.2f, 0.2f, 0.55f), DarkMetal, 0.7f, Quaternion.identity, 0.9f);
                    break;
                case 1: // Screwdriver
                    Part(t, true, new Vector3(-0.25f, 0.09f, 0f), new Vector3(0.18f, 0.22f, 0.18f), handle, 0.6f, Quaternion.Euler(0f, 0f, 90f));
                    Part(t, true, new Vector3(0.22f, 0.09f, 0f), new Vector3(0.05f, 0.28f, 0.05f), Metal, 0.85f, Quaternion.Euler(0f, 0f, 90f), 0.9f);
                    break;
                case 2: // Wrench
                    Part(t, false, new Vector3(0f, 0.03f, 0f), new Vector3(1.0f, 0.06f, 0.14f), Metal, 0.85f, Quaternion.identity, 0.9f);
                    Part(t, true, new Vector3(-0.52f, 0.03f, 0f), new Vector3(0.28f, 0.03f, 0.28f), Metal, 0.85f, Quaternion.identity, 0.9f);
                    Part(t, true, new Vector3(0.52f, 0.03f, 0f), new Vector3(0.24f, 0.03f, 0.24f), Metal, 0.85f, Quaternion.identity, 0.9f);
                    break;
                case 3: // Hand saw
                    Part(t, false, new Vector3(0.2f, 0.02f, 0f), new Vector3(1.3f, 0.03f, 0.36f), Metal, 0.8f, Quaternion.Euler(0f, 6f, 0f), 0.9f);
                    Part(t, false, new Vector3(-0.58f, 0.06f, 0f), new Vector3(0.34f, 0.1f, 0.34f), _theme.WoodA, 0.4f, Quaternion.identity);
                    break;
                case 4: // Pliers
                    Part(t, false, new Vector3(0.05f, 0.03f, 0.06f), new Vector3(0.8f, 0.05f, 0.07f), DarkMetal, 0.8f, Quaternion.Euler(0f, 10f, 0f), 0.9f);
                    Part(t, false, new Vector3(0.05f, 0.06f, -0.06f), new Vector3(0.8f, 0.05f, 0.07f), DarkMetal, 0.8f, Quaternion.Euler(0f, -10f, 0f), 0.9f);
                    Part(t, false, new Vector3(-0.22f, 0.05f, 0.11f), new Vector3(0.36f, 0.08f, 0.1f), handle, 0.5f, Quaternion.Euler(0f, 10f, 0f));
                    Part(t, false, new Vector3(-0.22f, 0.08f, -0.11f), new Vector3(0.36f, 0.08f, 0.1f), handle, 0.5f, Quaternion.Euler(0f, -10f, 0f));
                    break;
                case 5: // Mallet
                    Part(t, true, new Vector3(-0.1f, 0.06f, 0f), new Vector3(0.11f, 0.45f, 0.11f), _theme.WoodC, 0.4f, Quaternion.Euler(0f, 0f, 90f));
                    Part(t, true, new Vector3(0.48f, 0.17f, 0f), new Vector3(0.34f, 0.26f, 0.34f), _theme.WoodDark, 0.35f, Quaternion.Euler(90f, 0f, 0f));
                    break;
                case 6: // Tape measure
                    Part(t, true, new Vector3(0f, 0.12f, 0f), new Vector3(0.4f, 0.12f, 0.4f), C(1f, 0.82f, 0.08f), 0.6f, Quaternion.Euler(90f, 0f, 0f));
                    Part(t, false, new Vector3(0.45f, 0.01f, 0f), new Vector3(0.6f, 0.01f, 0.1f), C(1f, 0.92f, 0.4f), 0.4f, Quaternion.identity);
                    break;
                default: // Chisel
                    Part(t, true, new Vector3(-0.22f, 0.08f, 0f), new Vector3(0.16f, 0.2f, 0.16f), _theme.WoodA, 0.4f, Quaternion.Euler(0f, 0f, 90f));
                    Part(t, false, new Vector3(0.26f, 0.04f, 0f), new Vector3(0.6f, 0.04f, 0.12f), Metal, 0.85f, Quaternion.identity, 0.9f);
                    break;
            }
            return t;
        }

        private void Part(Transform parent, bool cylinder, Vector3 pos, Vector3 scale, Color color, float smooth,
            Quaternion rot, float metallic = 0f)
        {
            Transform p = cylinder
                ? Cylinder("Part", pos, scale, color, smooth, metallic)
                : Box("Part", pos, scale, color, smooth, metallic);
            p.SetParent(parent, false);
            p.localPosition = pos;
            p.localRotation = rot;
        }

        // ------------------------------------------------------------------ primitives
        private Transform Box(string name, Vector3 pos, Vector3 scale, Color color, float smooth, float metallic = 0f) =>
            Make(name, UnitCube, pos, scale, _materials.Lit(color, metallic, smooth, "ws"));

        private Transform Cylinder(string name, Vector3 pos, Vector3 scale, Color color, float smooth, float metallic = 0f) =>
            Make(name, UnitCylinder, pos, scale, _materials.Lit(color, metallic, smooth, "ws"));

        private Transform Quad(string name, Vector3 pos, Vector2 size, Color color)
        {
            // Quads face -Z (towards the camera).
            Transform t = Make(name, ProceduralMeshes.Quad(), pos, new Vector3(size.x, size.y, 1f), _materials.Transparent(color, null, "ws"));
            t.localRotation = Quaternion.identity;
            return t;
        }

        private Transform Make(string name, Mesh mesh, Vector3 pos, Vector3 scale, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go.transform;
        }

        private Color Pick(params Color[] options) => options[_rng.Next(options.Length)];

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        // ------------------------------------------------------------------ unit meshes
        private static Mesh _cube;
        private static Mesh _cylinder;

        /// <summary>1x1x1 cube centred on the origin, flat-shaded faces.</summary>
        private static Mesh UnitCube
        {
            get
            {
                if (_cube != null) return _cube;
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var tris = new List<int>();
                Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (Vector3 d in dirs)
                {
                    Vector3 u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 w = Vector3.Cross(d, u);
                    int start = v.Count;
                    Vector3 c = d * 0.5f;
                    v.Add(c + (-u - w) * 0.5f);
                    v.Add(c + (u - w) * 0.5f);
                    v.Add(c + (u + w) * 0.5f);
                    v.Add(c + (-u + w) * 0.5f);
                    for (int k = 0; k < 4; k++) n.Add(d);
                    AddQuad(tris, v, start, d);
                }
                _cube = Finish("ws_cube", v, n, tris);
                return _cube;
            }
        }

        /// <summary>Cylinder of diameter 1 and height 1 centred on the origin, axis Y, capped.</summary>
        private static Mesh UnitCylinder
        {
            get
            {
                if (_cylinder != null) return _cylinder;
                const int seg = 20;
                var v = new List<Vector3>();
                var n = new List<Vector3>();
                var tris = new List<int>();
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i / (float)seg * Mathf.PI * 2f;
                    float a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                    var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    // Side quad (smooth normals).
                    int s = v.Count;
                    v.Add(d0 * 0.5f + Vector3.down * 0.5f); n.Add(d0);
                    v.Add(d0 * 0.5f + Vector3.up * 0.5f); n.Add(d0);
                    v.Add(d1 * 0.5f + Vector3.up * 0.5f); n.Add(d1);
                    v.Add(d1 * 0.5f + Vector3.down * 0.5f); n.Add(d1);
                    AddQuad(tris, v, s, (d0 + d1).normalized);
                    // Caps.
                    AddTri(tris, v, n, Vector3.up * 0.5f, d0 * 0.5f + Vector3.up * 0.5f, d1 * 0.5f + Vector3.up * 0.5f, Vector3.up);
                    AddTri(tris, v, n, Vector3.down * 0.5f, d1 * 0.5f + Vector3.down * 0.5f, d0 * 0.5f + Vector3.down * 0.5f, Vector3.down);
                }
                _cylinder = Finish("ws_cylinder", v, n, tris);
                return _cylinder;
            }
        }

        /// <summary>Adds a quad (4 verts from <paramref name="start"/>) wound so it faces <paramref name="normal"/>.</summary>
        private static void AddQuad(List<int> tris, List<Vector3> v, int start, Vector3 normal)
        {
            Vector3 face = Vector3.Cross(v[start + 1] - v[start], v[start + 2] - v[start]);
            // Same convention as ProceduralMeshes.MeshBuilder: in Unity's left-handed space a
            // front face's Cross(b - a, c - a) points along the outward normal.
            if (Vector3.Dot(face, normal) >= 0f)
            {
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
            }
            else
            {
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
                tris.Add(start); tris.Add(start + 3); tris.Add(start + 2);
            }
        }

        private static void AddTri(List<int> tris, List<Vector3> v, List<Vector3> n, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(normal); n.Add(normal); n.Add(normal);
            Vector3 face = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(face, normal) >= 0f) { tris.Add(s); tris.Add(s + 1); tris.Add(s + 2); }
            else { tris.Add(s); tris.Add(s + 2); tris.Add(s + 1); }
        }

        private static Mesh Finish(string name, List<Vector3> v, List<Vector3> n, List<int> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tris, 0);
            var colors = new Color[v.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            m.colors = colors;
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ rng
        /// <summary>Tiny deterministic PRNG so the same level always looks the same.</summary>
        private struct Rng
        {
            private uint _s;
            public Rng(int seed) { _s = (uint)seed * 2654435761u + 1013904223u; if (_s == 0) _s = 1; }
            private uint NextU() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
            public float Value() => (NextU() & 0xFFFFFF) / 16777216f;
            public float Range(float a, float b) => a + (b - a) * Value();
            public int Next(int max) => max <= 1 ? 0 : (int)(NextU() % (uint)max);
            public bool Chance(float p) => Value() < p;
        }
    }
}
