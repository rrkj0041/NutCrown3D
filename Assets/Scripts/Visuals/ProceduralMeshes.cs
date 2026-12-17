using System.Collections.Generic;
using UnityEngine;

namespace NutCrown.Visuals
{
    /// <summary>
    /// Small helper to assemble meshes with explicit normals. Triangle winding is fixed
    /// automatically from a "facing" hint, so faces are never accidentally inside-out.
    /// </summary>
    public sealed class MeshBuilder
    {
        public readonly List<Vector3> Vertices = new List<Vector3>(1024);
        public readonly List<Vector3> Normals = new List<Vector3>(1024);
        public readonly List<Vector2> Uvs = new List<Vector2>(1024);
        public readonly List<int> Triangles = new List<int>(4096);

        public int Add(Vector3 p, Vector3 n, Vector2 uv)
        {
            Vertices.Add(p);
            Normals.Add(n.normalized);
            Uvs.Add(uv);
            return Vertices.Count - 1;
        }

        public int Add(Vector3 p, Vector3 n) => Add(p, n, new Vector2(p.x, p.z));

        /// <summary>Adds a triangle whose front face points along <paramref name="facing"/>.</summary>
        public void Tri(int a, int b, int c, Vector3 facing)
        {
            Vector3 pa = Vertices[a];
            Vector3 cross = Vector3.Cross(Vertices[b] - pa, Vertices[c] - pa);
            if (Vector3.Dot(cross, facing) < 0f)
            {
                int t = b;
                b = c;
                c = t;
            }
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        /// <summary>Quad a-b-c-d (in order around the perimeter).</summary>
        public void Quad(int a, int b, int c, int d, Vector3 facing)
        {
            Tri(a, b, c, facing);
            Tri(a, c, d, facing);
        }

        /// <summary>Flat-shaded triangle with its own vertices (faceted look for gems).</summary>
        public void FlatTri(Vector3 a, Vector3 b, Vector3 c, Vector3 outwardHint)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, outwardHint) < 0f) n = -n;
            int ia = Add(a, n);
            int ib = Add(b, n);
            int ic = Add(c, n);
            Tri(ia, ib, ic, n);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (Vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, Uvs);
            // White vertex colors so vertex-color shaders (Sprites/Default) render correctly.
            var colors = new Color32[Vertices.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = colors;
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }
    }

    /// <summary>
    /// Procedurally generated, original 3D models: hex nuts with threaded holes, threaded
    /// bolts with round bases, a jewelled crown, gems and a rounded board. Generated once
    /// and shared (all nuts use the same mesh), which keeps memory and draw setup cheap.
    /// </summary>
    public static class ProceduralMeshes
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        private static Mesh Cached(string key, System.Func<Mesh> create)
        {
            if (Cache.TryGetValue(key, out Mesh m) && m != null) return m;
            m = create();
            Cache[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ Nut
        public const float NutRadius = 0.5f;      // hex circumradius
        public const float NutHeight = 0.34f;
        public const float NutHoleRadius = 0.2f;

        public static Mesh Nut() => Cached("nut", () => BuildNut(NutRadius, NutHoleRadius, NutHeight, 0.055f, 4));

        private static Mesh BuildNut(float R, float r, float h, float bevel, int subdiv)
        {
            var mb = new MeshBuilder();
            int around = 6 * subdiv;
            float top = h * 0.5f;
            float bottom = -h * 0.5f;
            float innerBevel = bevel * 0.7f;

            var hex = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Deg2Rad * (60f * i + 30f);
                hex[i] = new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R);
            }

            // Points along the hex perimeter and the matching hole points.
            var outer = new Vector3[around + 1];
            var hole = new Vector3[around + 1];
            for (int j = 0; j <= around; j++)
            {
                int side = (j / subdiv) % 6;
                float t = (j % subdiv) / (float)subdiv;
                if (j == around) { side = 0; t = 0f; }
                Vector3 p = Vector3.Lerp(hex[side], hex[(side + 1) % 6], t);
                outer[j] = p;
                Vector3 dir = new Vector3(p.x, 0f, p.z).normalized;
                hole[j] = dir;
            }

            float inset = (R - bevel) / R;
            for (int pass = 0; pass < 2; pass++)
            {
                bool isTop = pass == 0;
                float sy = isTop ? 1f : -1f;
                float faceY = isTop ? top : bottom;
                Vector3 up = Vector3.up * sy;

                // Flat ring between beveled hex and chamfered hole.
                for (int j = 0; j < around; j++)
                {
                    Vector3 o0 = outer[j] * inset; o0.y = faceY;
                    Vector3 o1 = outer[j + 1] * inset; o1.y = faceY;
                    Vector3 i0 = hole[j] * (r + innerBevel); i0.y = faceY;
                    Vector3 i1 = hole[j + 1] * (r + innerBevel); i1.y = faceY;
                    int a = mb.Add(i0, up), b = mb.Add(i1, up), c = mb.Add(o1, up), d = mb.Add(o0, up);
                    mb.Quad(a, b, c, d, up);
                }

                // Outer bevel, flat per hex side.
                for (int s = 0; s < 6; s++)
                {
                    Vector3 sideNormal = ((hex[s] + hex[(s + 1) % 6]) * 0.5f).normalized;
                    Vector3 n = (sideNormal + up).normalized;
                    Vector3 a0 = hex[s] * inset; a0.y = faceY;
                    Vector3 a1 = hex[(s + 1) % 6] * inset; a1.y = faceY;
                    Vector3 b0 = hex[s]; b0.y = faceY - sy * bevel;
                    Vector3 b1 = hex[(s + 1) % 6]; b1.y = faceY - sy * bevel;
                    int ia = mb.Add(a0, n), ib = mb.Add(a1, n), ic = mb.Add(b1, n), id = mb.Add(b0, n);
                    mb.Quad(ia, ib, ic, id, n);
                }

                // Hole chamfer.
                for (int j = 0; j < around; j++)
                {
                    Vector3 n0 = (-hole[j] + up).normalized;
                    Vector3 n1 = (-hole[j + 1] + up).normalized;
                    Vector3 p0 = hole[j] * (r + innerBevel); p0.y = faceY;
                    Vector3 p1 = hole[j + 1] * (r + innerBevel); p1.y = faceY;
                    Vector3 q0 = hole[j] * r; q0.y = faceY - sy * innerBevel;
                    Vector3 q1 = hole[j + 1] * r; q1.y = faceY - sy * innerBevel;
                    int a = mb.Add(p0, n0), b = mb.Add(p1, n1), c = mb.Add(q1, n1), d = mb.Add(q0, n0);
                    mb.Quad(a, b, c, d, (n0 + n1) * 0.5f);
                }
            }

            // Flat hex side walls.
            for (int s = 0; s < 6; s++)
            {
                Vector3 n = ((hex[s] + hex[(s + 1) % 6]) * 0.5f).normalized;
                Vector3 a0 = hex[s]; a0.y = top - bevel;
                Vector3 a1 = hex[(s + 1) % 6]; a1.y = top - bevel;
                Vector3 b0 = hex[s]; b0.y = bottom + bevel;
                Vector3 b1 = hex[(s + 1) % 6]; b1.y = bottom + bevel;
                int ia = mb.Add(a0, n), ib = mb.Add(a1, n), ic = mb.Add(b1, n), id = mb.Add(b0, n);
                mb.Quad(ia, ib, ic, id, n);
            }

            // Threaded inner wall.
            const int rows = 10;
            const float threadDepth = 0.018f;
            const float pitch = 0.085f;
            float y0 = top - innerBevel;
            float y1 = bottom + innerBevel;
            var grid = new int[rows + 1, around + 1];
            for (int row = 0; row <= rows; row++)
            {
                float y = Mathf.Lerp(y0, y1, row / (float)rows);
                for (int j = 0; j <= around; j++)
                {
                    float theta = j / (float)around * Mathf.PI * 2f;
                    float phase = y / pitch - theta / (Mathf.PI * 2f);
                    float rr = r + threadDepth * (0.5f + 0.5f * Mathf.Cos(phase * Mathf.PI * 2f));
                    Vector3 dir = hole[j];
                    Vector3 p = dir * rr; p.y = y;
                    grid[row, j] = mb.Add(p, -dir);
                }
            }
            for (int row = 0; row < rows; row++)
                for (int j = 0; j < around; j++)
                {
                    Vector3 facing = -(hole[j] + hole[j + 1]) * 0.5f;
                    mb.Quad(grid[row, j], grid[row, j + 1], grid[row + 1, j + 1], grid[row + 1, j], facing);
                }

            return mb.Build("NutMesh");
        }

        // ------------------------------------------------------------------ Bolt
        public const float BoltShaftRadius = 0.16f;
        public const float BoltBaseRadius = 0.62f;
        public const float BoltBaseHeight = 0.16f;

        public static Mesh BoltShaft(float height) =>
            Cached("shaft" + height.ToString("F3"), () => BuildThreadedShaft(BoltShaftRadius, height, 0.03f, 0.11f));

        private static Mesh BuildThreadedShaft(float r0, float height, float amp, float pitch)
        {
            var mb = new MeshBuilder();
            const int around = 24;
            int rows = Mathf.Max(8, Mathf.CeilToInt(height / (pitch / 6f)));
            var grid = new int[rows + 1, around + 1];
            for (int row = 0; row <= rows; row++)
            {
                float y = height * row / rows;
                for (int j = 0; j <= around; j++)
                {
                    float theta = j / (float)around * Mathf.PI * 2f;
                    float phase = y / pitch - theta / (Mathf.PI * 2f);
                    float f = 0.5f + 0.5f * Mathf.Cos(phase * Mathf.PI * 2f);
                    float df = -Mathf.PI * Mathf.Sin(phase * Mathf.PI * 2f);
                    float r = r0 + amp * f;
                    var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    var tangent = new Vector3(-Mathf.Sin(theta), 0f, Mathf.Cos(theta));
                    float drdy = amp * df / pitch;
                    float drdTheta = amp * df * (-1f / (Mathf.PI * 2f));
                    Vector3 n = radial - Vector3.up * drdy - tangent * (drdTheta / r);
                    grid[row, j] = mb.Add(radial * r + Vector3.up * y, n, new Vector2(j / (float)around, y));
                }
            }
            for (int row = 0; row < rows; row++)
                for (int j = 0; j < around; j++)
                {
                    float theta = (j + 0.5f) / around * Mathf.PI * 2f;
                    var facing = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    mb.Quad(grid[row, j], grid[row, j + 1], grid[row + 1, j + 1], grid[row + 1, j], facing);
                }

            // Rounded dome cap.
            const int capRings = 5;
            float capR = r0 + amp * 0.5f;
            int prevStart = -1;
            for (int ring = 0; ring <= capRings; ring++)
            {
                float phi = ring / (float)capRings * Mathf.PI * 0.5f;
                float rr = Mathf.Cos(phi) * capR;
                float yy = height + Mathf.Sin(phi) * capR * 0.7f;
                int start = mb.Vertices.Count;
                for (int j = 0; j <= around; j++)
                {
                    float theta = j / (float)around * Mathf.PI * 2f;
                    var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    Vector3 n = radial * Mathf.Cos(phi) + Vector3.up * Mathf.Sin(phi);
                    mb.Add(radial * rr + Vector3.up * yy, n);
                }
                if (prevStart >= 0)
                {
                    for (int j = 0; j < around; j++)
                    {
                        float theta = (j + 0.5f) / around * Mathf.PI * 2f;
                        Vector3 facing = new Vector3(Mathf.Cos(theta), 1f, Mathf.Sin(theta));
                        mb.Quad(prevStart + j, prevStart + j + 1, start + j + 1, start + j, facing);
                    }
                }
                prevStart = start;
            }
            return mb.Build("BoltShaft");
        }

        /// <summary>Round pedestal the bolt stands on (rounded top edge).</summary>
        public static Mesh BoltBase() => Cached("boltBase", () => BuildRoundedDisc(BoltBaseRadius, BoltBaseHeight, 0.06f, 40));

        public static Mesh BuildRoundedDisc(float radius, float height, float round, int around)
        {
            var mb = new MeshBuilder();
            const int roundSteps = 4;
            // Profile from the top centre outward and down: (radius, y, normal)
            var profile = new List<(float r, float y, Vector2 n)>();
            profile.Add((0f, height, new Vector2(0f, 1f)));
            for (int i = 0; i <= roundSteps; i++)
            {
                float a = i / (float)roundSteps * Mathf.PI * 0.5f;
                float pr = radius - round + Mathf.Sin(a) * round;
                float py = height - round + Mathf.Cos(a) * round;
                profile.Add((pr, py, new Vector2(Mathf.Sin(a), Mathf.Cos(a))));
            }
            profile.Add((radius, 0f, new Vector2(1f, 0f)));
            profile.Add((radius, 0f, new Vector2(0f, -1f)));
            profile.Add((0f, 0f, new Vector2(0f, -1f)));

            var grid = new int[profile.Count, around + 1];
            for (int p = 0; p < profile.Count; p++)
            {
                for (int j = 0; j <= around; j++)
                {
                    float theta = j / (float)around * Mathf.PI * 2f;
                    var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    Vector3 pos = radial * profile[p].r + Vector3.up * profile[p].y;
                    Vector3 n = radial * profile[p].n.x + Vector3.up * profile[p].n.y;
                    grid[p, j] = mb.Add(pos, n);
                }
            }
            for (int p = 0; p < profile.Count - 1; p++)
            {
                // Skip the degenerate hard-edge seam rows that only duplicate positions.
                if (Mathf.Approximately(profile[p].r, profile[p + 1].r) && Mathf.Approximately(profile[p].y, profile[p + 1].y))
                    continue;
                for (int j = 0; j < around; j++)
                {
                    float theta = (j + 0.5f) / around * Mathf.PI * 2f;
                    var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                    Vector2 n2 = (profile[p].n + profile[p + 1].n) * 0.5f;
                    Vector3 facing = radial * n2.x + Vector3.up * n2.y;
                    mb.Quad(grid[p, j], grid[p, j + 1], grid[p + 1, j + 1], grid[p + 1, j], facing);
                }
            }
            return mb.Build("RoundedDisc");
        }

        // ------------------------------------------------------------------ Board
        /// <summary>Rounded rectangular platform centred at origin, top face at y = 0.</summary>
        public static Mesh RoundedBoard(float width, float depth, float cornerRadius, float thickness)
        {
            string key = $"board{width:F2}x{depth:F2}";
            return Cached(key, () => BuildRoundedBoard(width, depth, cornerRadius, thickness));
        }

        private static Mesh BuildRoundedBoard(float width, float depth, float cornerRadius, float thickness)
        {
            var mb = new MeshBuilder();
            const int cornerSteps = 10;
            float bevel = Mathf.Min(0.12f, cornerRadius * 0.4f);
            float hw = width * 0.5f - cornerRadius;
            float hd = depth * 0.5f - cornerRadius;
            var centers = new[] { new Vector2(hw, hd), new Vector2(-hw, hd), new Vector2(-hw, -hd), new Vector2(hw, -hd) };
            var outline = new List<Vector2>();
            var normals = new List<Vector2>();
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= cornerSteps; s++)
                {
                    float a = (c * 90f + s * 90f / cornerSteps) * Mathf.Deg2Rad;
                    var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    outline.Add(centers[c] + n * cornerRadius);
                    normals.Add(n);
                }
            }
            int count = outline.Count;

            // Top face (convex fan).
            int centre = mb.Add(Vector3.zero, Vector3.up);
            var topIdx = new int[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 p = outline[i] - normals[i] * bevel;
                topIdx[i] = mb.Add(new Vector3(p.x, 0f, p.y), Vector3.up);
            }
            for (int i = 0; i < count; i++)
                mb.Tri(centre, topIdx[i], topIdx[(i + 1) % count], Vector3.up);

            // Bevel (smooth), side wall and bottom.
            const int bevelSteps = 3;
            int[] prev = null;
            for (int s = 0; s <= bevelSteps + 1; s++)
            {
                var ring = new int[count];
                for (int i = 0; i < count; i++)
                {
                    Vector3 n3;
                    Vector3 p3;
                    Vector2 nn = normals[i];
                    if (s <= bevelSteps)
                    {
                        float a = s / (float)bevelSteps * Mathf.PI * 0.5f;
                        Vector2 p = outline[i] - nn * bevel + nn * (Mathf.Sin(a) * bevel);
                        float y = -bevel + Mathf.Cos(a) * bevel;
                        p3 = new Vector3(p.x, y, p.y);
                        n3 = new Vector3(nn.x * Mathf.Sin(a), Mathf.Cos(a), nn.y * Mathf.Sin(a));
                    }
                    else
                    {
                        p3 = new Vector3(outline[i].x, -thickness, outline[i].y);
                        n3 = new Vector3(nn.x, 0f, nn.y);
                    }
                    ring[i] = mb.Add(p3, n3);
                }
                if (prev != null)
                {
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 nn = (normals[i] + normals[(i + 1) % count]) * 0.5f;
                        mb.Quad(prev[i], prev[(i + 1) % count], ring[(i + 1) % count], ring[i], new Vector3(nn.x, 0.2f, nn.y));
                    }
                }
                prev = ring;
            }

            int bottomCentre = mb.Add(new Vector3(0f, -thickness, 0f), Vector3.down);
            var bottomIdx = new int[count];
            for (int i = 0; i < count; i++)
                bottomIdx[i] = mb.Add(new Vector3(outline[i].x, -thickness, outline[i].y), Vector3.down);
            for (int i = 0; i < count; i++)
                mb.Tri(bottomCentre, bottomIdx[i], bottomIdx[(i + 1) % count], Vector3.down);

            return mb.Build("RoundedBoard");
        }

        // ------------------------------------------------------------------ Crown
        public static Mesh CrownBand() => Cached("crownBand", BuildCrownBand);

        private static Mesh BuildCrownBand()
        {
            var mb = new MeshBuilder();
            const int around = 80;
            const int points = 5;
            const float baseR = 0.5f;
            const float flare = 0.12f;
            const float thick = 0.06f;
            const float bandH = 0.3f;
            const float spikeH = 0.34f;

            float TopY(float theta)
            {
                float f = theta / (Mathf.PI * 2f) * points;
                float tri = 1f - 2f * Mathf.Abs(f - Mathf.Floor(f) - 0.5f); // 0 at valley, 1 at peak
                return bandH + spikeH * Mathf.Pow(Mathf.Clamp01(tri), 1.6f);
            }

            float RadiusAt(float y, bool outer) => baseR + flare * y + (outer ? 0f : -thick);

            for (int wall = 0; wall < 2; wall++)
            {
                bool outer = wall == 0;
                const int rows = 6;
                var grid = new int[rows + 1, around + 1];
                for (int row = 0; row <= rows; row++)
                {
                    for (int j = 0; j <= around; j++)
                    {
                        float theta = j / (float)around * Mathf.PI * 2f;
                        float y = TopY(theta) * row / rows;
                        var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                        Vector3 n = outer ? (radial - Vector3.up * flare).normalized : -radial;
                        grid[row, j] = mb.Add(radial * RadiusAt(y, outer) + Vector3.up * y, n);
                    }
                }
                for (int row = 0; row < rows; row++)
                    for (int j = 0; j < around; j++)
                    {
                        float theta = (j + 0.5f) / around * Mathf.PI * 2f;
                        var radial = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));
                        mb.Quad(grid[row, j], grid[row, j + 1], grid[row + 1, j + 1], grid[row + 1, j], outer ? radial : -radial);
                    }
            }

            // Top rim and bottom rim.
            for (int rim = 0; rim < 2; rim++)
            {
                bool isTop = rim == 0;
                Vector3 n = isTop ? Vector3.up : Vector3.down;
                for (int j = 0; j < around; j++)
                {
                    float t0 = j / (float)around * Mathf.PI * 2f;
                    float t1 = (j + 1) / (float)around * Mathf.PI * 2f;
                    float y0 = isTop ? TopY(t0) : 0f;
                    float y1 = isTop ? TopY(t1) : 0f;
                    var r0 = new Vector3(Mathf.Cos(t0), 0f, Mathf.Sin(t0));
                    var r1 = new Vector3(Mathf.Cos(t1), 0f, Mathf.Sin(t1));
                    int a = mb.Add(r0 * RadiusAt(y0, true) + Vector3.up * y0, n);
                    int b = mb.Add(r1 * RadiusAt(y1, true) + Vector3.up * y1, n);
                    int c = mb.Add(r1 * RadiusAt(y1, false) + Vector3.up * y1, n);
                    int d = mb.Add(r0 * RadiusAt(y0, false) + Vector3.up * y0, n);
                    mb.Quad(a, b, c, d, n);
                }
            }
            return mb.Build("CrownBand");
        }

        /// <summary>Positions (local to the crown) of the spike tips, for placing gems.</summary>
        public static Vector3[] CrownSpikeTips()
        {
            var tips = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                float theta = (i + 0.5f) / 5f * Mathf.PI * 2f;
                float y = 0.3f + 0.34f;
                float r = 0.5f + 0.12f * y - 0.03f;
                tips[i] = new Vector3(Mathf.Cos(theta) * r, y + 0.04f, Mathf.Sin(theta) * r);
            }
            return tips;
        }

        /// <summary>Simple torus (used for crown rings and selection halos).</summary>
        public static Mesh TorusMesh(float major, float minor, int around = 48, int tube = 10)
        {
            string key = $"torus{major:F3}_{minor:F3}";
            return Cached(key, () =>
            {
                var mb = new MeshBuilder();
                var grid = new int[around + 1, tube + 1];
                for (int i = 0; i <= around; i++)
                {
                    float u = i / (float)around * Mathf.PI * 2f;
                    var radial = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                    for (int k = 0; k <= tube; k++)
                    {
                        float v = k / (float)tube * Mathf.PI * 2f;
                        Vector3 n = radial * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                        grid[i, k] = mb.Add(radial * major + n * minor, n);
                    }
                }
                for (int i = 0; i < around; i++)
                    for (int k = 0; k < tube; k++)
                    {
                        float u = (i + 0.5f) / around * Mathf.PI * 2f;
                        float v = (k + 0.5f) / tube * Mathf.PI * 2f;
                        var radial = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                        Vector3 facing = radial * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                        mb.Quad(grid[i, k], grid[i + 1, k], grid[i + 1, k + 1], grid[i, k + 1], facing);
                    }
                return mb.Build("Torus");
            });
        }

        /// <summary>Faceted gemstone (brilliant-cut style), pointing up the +Y axis.</summary>
        public static Mesh Gem() => Cached("gem", () =>
        {
            var mb = new MeshBuilder();
            const int sides = 8;
            const float r = 0.5f;
            const float crownY = 0.18f;
            const float tableR = 0.28f;
            const float tableY = 0.38f;
            const float pavilionY = -0.55f;
            var girdle = new Vector3[sides];
            var table = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float b = (i + 0.5f) / sides * Mathf.PI * 2f;
                girdle[i] = new Vector3(Mathf.Cos(a) * r, crownY * 0.3f, Mathf.Sin(a) * r);
                table[i] = new Vector3(Mathf.Cos(b) * tableR, tableY, Mathf.Sin(b) * tableR);
            }
            var top = new Vector3(0f, tableY, 0f);
            var tip = new Vector3(0f, pavilionY, 0f);
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                Vector3 mid = (girdle[i] + girdle[n]) * 0.5f;
                mb.FlatTri(top, table[i], table[n], Vector3.up);
                mb.FlatTri(girdle[i], girdle[n], table[i], mid + Vector3.up * 0.3f);
                mb.FlatTri(table[i], girdle[n], table[n], mid + Vector3.up * 0.5f);
                mb.FlatTri(girdle[i], tip, girdle[n], mid - Vector3.up * 0.4f);
            }
            return mb.Build("Gem");
        });

        // ------------------------------------------------------------------ Flat shapes
        /// <summary>Flat ring in the XZ plane facing up (selection / hint halos).</summary>
        public static Mesh Annulus(float inner, float outer, int around = 48)
        {
            string key = $"annulus{inner:F3}_{outer:F3}";
            return Cached(key, () =>
            {
                var mb = new MeshBuilder();
                for (int j = 0; j < around; j++)
                {
                    float t0 = j / (float)around * Mathf.PI * 2f;
                    float t1 = (j + 1) / (float)around * Mathf.PI * 2f;
                    var d0 = new Vector3(Mathf.Cos(t0), 0f, Mathf.Sin(t0));
                    var d1 = new Vector3(Mathf.Cos(t1), 0f, Mathf.Sin(t1));
                    int a = mb.Add(d0 * inner, Vector3.up, new Vector2(0f, 0f));
                    int b = mb.Add(d1 * inner, Vector3.up, new Vector2(0f, 1f));
                    int c = mb.Add(d1 * outer, Vector3.up, new Vector2(1f, 1f));
                    int d = mb.Add(d0 * outer, Vector3.up, new Vector2(1f, 0f));
                    mb.Quad(a, b, c, d, Vector3.up);
                }
                return mb.Build("Annulus");
            });
        }

        /// <summary>Unit quad in the XY plane facing -Z (towards a default camera).</summary>
        public static Mesh Quad() => Cached("quad", () =>
        {
            var mb = new MeshBuilder();
            int a = mb.Add(new Vector3(-0.5f, -0.5f, 0f), Vector3.back, new Vector2(0f, 0f));
            int b = mb.Add(new Vector3(-0.5f, 0.5f, 0f), Vector3.back, new Vector2(0f, 1f));
            int c = mb.Add(new Vector3(0.5f, 0.5f, 0f), Vector3.back, new Vector2(1f, 1f));
            int d = mb.Add(new Vector3(0.5f, -0.5f, 0f), Vector3.back, new Vector2(1f, 0f));
            mb.Quad(a, b, c, d, Vector3.back);
            return mb.Build("Quad");
        });
    }
}
