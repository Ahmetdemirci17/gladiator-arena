using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    public enum TorsoBuildType
    {
        Athletic,
        StoutBelly,
        Slim,
        HeroicBrute
    }

    /// <summary>
    /// Cached procedural stylized hand-painted 3D mesh generator for heroic muscular human anatomy,
    /// studded leather gear, layered tassets, Roman sandals, iron helmets with feathered crests,
    /// 8 hand-painted forged weapons, and sunlit Mediterranean Colosseum props.
    /// Uses smooth welded normals + baked vertex-color hand-painted musculature & metallic edge wear.
    /// </summary>
    public static class LowPolyMeshLibrary
    {
        private readonly struct LoftRing
        {
            public readonly float Y;
            public readonly float Rx;
            public readonly float Rz;
            public readonly float ZOffset;
            public readonly float XOffset;

            public LoftRing(float y, float rx, float rz, float zOffset = 0f, float xOffset = 0f)
            {
                Y = y;
                Rx = rx;
                Rz = rz;
                ZOffset = zOffset;
                XOffset = xOffset;
            }
        }

        private static readonly Dictionary<string, Mesh> s_Cache = new Dictionary<string, Mesh>();

        private static Mesh GetOrCreate(string key, System.Func<Mesh> builder)
        {
            if (s_Cache.TryGetValue(key, out Mesh existing) && existing != null)
                return existing;
            Mesh created = builder();
            created.name = $"LP_{key}";
            s_Cache[key] = created;
            return created;
        }

        private static Mesh BuildFlatMesh(string name, List<Vector3> verts, List<int> tris, List<Vector2> uvs = null)
        {
            int triVertCount = tris.Count;
            var flatVerts = new Vector3[triVertCount];
            var flatUvs = new Vector2[triVertCount];
            var flatCols = new Color[triVertCount];
            var flatTris = new int[triVertCount];
            Color white = ArenaPalette.ShadeTint(1f);

            for (int i = 0; i < triVertCount; i++)
            {
                int idx = tris[i];
                flatVerts[i] = verts[idx];
                flatUvs[i] = (uvs != null && idx < uvs.Count) ? uvs[idx] : new Vector2(0.5f, 0.5f);
                flatCols[i] = white;
                flatTris[i] = i;
            }

            var mesh = new Mesh { name = name };
            if (triVertCount > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = flatVerts;
            mesh.uv = flatUvs;
            mesh.colors = flatCols;
            mesh.triangles = flatTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildLoftedMesh(string name, LoftRing[] rings, int sides, bool capBottom = true, bool capTop = true, float angleOffsetRad = 0f, System.Func<int, float, float> radialMod = null)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int ringCount = rings.Length;
            for (int r = 0; r < ringCount; r++)
            {
                LoftRing ring = rings[r];
                float vCoord = ringCount > 1 ? (float)r / (ringCount - 1) : 0f;
                for (int s = 0; s < sides; s++)
                {
                    float frac = (float)s / sides;
                    float ang = frac * Mathf.PI * 2f + angleOffsetRad;
                    float mod = radialMod != null ? radialMod(r, frac) : 1f;
                    float x = Mathf.Cos(ang) * ring.Rx * mod + ring.XOffset;
                    float z = Mathf.Sin(ang) * ring.Rz * mod + ring.ZOffset;
                    verts.Add(new Vector3(x, ring.Y, z));
                    uvs.Add(new Vector2(frac, vCoord));
                }
            }

            // Outward CW side quads: b0 -> t0 -> t1, b0 -> t1 -> b1
            for (int r = 0; r < ringCount - 1; r++)
            {
                int row0 = r * sides;
                int row1 = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    int b0 = row0 + s;
                    int b1 = row0 + next;
                    int t0 = row1 + s;
                    int t1 = row1 + next;

                    tris.Add(b0); tris.Add(t0); tris.Add(t1);
                    tris.Add(b0); tris.Add(t1); tris.Add(b1);
                }
            }

            if (capBottom)
            {
                int centerIdx = verts.Count;
                LoftRing b = rings[0];
                verts.Add(new Vector3(b.XOffset, b.Y, b.ZOffset));
                uvs.Add(new Vector2(0.5f, 0f));
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    tris.Add(centerIdx); tris.Add(s); tris.Add(next);
                }
            }

            if (capTop)
            {
                int centerIdx = verts.Count;
                LoftRing t = rings[ringCount - 1];
                int topRow = (ringCount - 1) * sides;
                verts.Add(new Vector3(t.XOffset, t.Y, t.ZOffset));
                uvs.Add(new Vector2(0.5f, 1f));
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    tris.Add(centerIdx); tris.Add(topRow + next); tris.Add(topRow + s);
                }
            }

            return BuildFlatMesh(name, verts, tris, uvs);
        }

        private static Mesh BuildSmoothLoftedMesh(
            string name,
            LoftRing[] rings,
            int sides,
            bool capBottom = true,
            bool capTop = true,
            float angleOffsetRad = 0f,
            System.Func<int, float, float> radialMod = null,
            System.Func<int, float, Vector3, Color> vertexColor = null)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();

            int ringCount = rings.Length;
            for (int r = 0; r < ringCount; r++)
            {
                LoftRing ring = rings[r];
                float vCoord = ringCount > 1 ? (float)r / (ringCount - 1) : 0f;
                for (int s = 0; s < sides; s++)
                {
                    float frac = (float)s / sides;
                    float ang = frac * Mathf.PI * 2f + angleOffsetRad;
                    float mod = radialMod != null ? radialMod(r, frac) : 1f;
                    float x = Mathf.Cos(ang) * ring.Rx * mod + ring.XOffset;
                    float z = Mathf.Sin(ang) * ring.Rz * mod + ring.ZOffset;
                    var p = new Vector3(x, ring.Y, z);
                    verts.Add(p);
                    uvs.Add(new Vector2(frac, vCoord));
                    colors.Add(vertexColor != null ? vertexColor(r, frac, p) : ArenaPalette.ShadeTint(1f));
                }
            }

            // Smooth shared-vertex side quads: b0 -> t0 -> t1, b0 -> t1 -> b1
            for (int r = 0; r < ringCount - 1; r++)
            {
                int row0 = r * sides;
                int row1 = (r + 1) * sides;
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    int b0 = row0 + s;
                    int b1 = row0 + next;
                    int t0 = row1 + s;
                    int t1 = row1 + next;

                    tris.Add(b0); tris.Add(t0); tris.Add(t1);
                    tris.Add(b0); tris.Add(t1); tris.Add(b1);
                }
            }

            if (capBottom)
            {
                int centerIdx = verts.Count;
                LoftRing b = rings[0];
                var cp = new Vector3(b.XOffset, b.Y, b.ZOffset);
                verts.Add(cp);
                uvs.Add(new Vector2(0.5f, 0f));
                colors.Add(vertexColor != null ? vertexColor(0, 0f, cp) : ArenaPalette.ShadeTint(0.86f));
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    tris.Add(centerIdx); tris.Add(s); tris.Add(next);
                }
            }

            if (capTop)
            {
                int centerIdx = verts.Count;
                LoftRing t = rings[ringCount - 1];
                int topRow = (ringCount - 1) * sides;
                var cp = new Vector3(t.XOffset, t.Y, t.ZOffset);
                verts.Add(cp);
                uvs.Add(new Vector2(0.5f, 1f));
                colors.Add(vertexColor != null ? vertexColor(ringCount - 1, 0f, cp) : ArenaPalette.ShadeTint(1.0f));
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    tris.Add(centerIdx); tris.Add(topRow + next); tris.Add(topRow + s);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildColoredMesh(string name, List<Vector3> verts, List<int> tris, List<Color> cols, bool flatSplit = false)
        {
            var mesh = new Mesh { name = name };
            if (flatSplit)
            {
                int n = tris.Count;
                var fv = new Vector3[n];
                var fc = new Color[n];
                var fu = new Vector2[n];
                var ft = new int[n];
                for (int i = 0; i < n; i++)
                {
                    int idx = tris[i];
                    fv[i] = verts[idx];
                    fc[i] = idx < cols.Count ? cols[idx] : ArenaPalette.ShadeTint(1f);
                    fu[i] = new Vector2(0.5f, 0.5f);
                    ft[i] = i;
                }
                mesh.vertices = fv;
                mesh.colors = fc;
                mesh.uv = fu;
                mesh.triangles = ft;
            }
            else
            {
                var uvs = new Vector2[verts.Count];
                for (int i = 0; i < verts.Count; i++) uvs[i] = new Vector2(0.5f, 0.5f);
                mesh.SetVertices(verts);
                mesh.SetColors(cols);
                mesh.uv = uvs;
                mesh.SetTriangles(tris, 0);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTriColored(List<Vector3> verts, List<int> tris, List<Color> cols, Vector3 a, Color ca, Vector3 b, Color cb, Vector3 c, Color cc)
        {
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            cols.Add(ca); cols.Add(cb); cols.Add(cc);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
        }

        private static void AddQuadColored(List<Vector3> verts, List<int> tris, List<Color> cols, Vector3 a, Color ca, Vector3 b, Color cb, Vector3 c, Color cc, Vector3 d, Color cd)
        {
            AddTriColored(verts, tris, cols, a, ca, b, cb, c, cc);
            AddTriColored(verts, tris, cols, a, ca, c, cc, d, cd);
        }

        private static void AddBoxColored(List<Vector3> verts, List<int> tris, List<Color> cols, Vector3 center, Vector3 size, Color col, float tiltXDeg = 0f, float tiltZDeg = 0f, float tiltYDeg = 0f)
        {
            Quaternion rot = Quaternion.Euler(tiltXDeg, tiltYDeg, tiltZDeg);
            Vector3 h = size * 0.5f;
            int b = verts.Count;
            Vector3[] corners =
            {
                new Vector3(-h.x, -h.y, -h.z),
                new Vector3( h.x, -h.y, -h.z),
                new Vector3( h.x,  h.y, -h.z),
                new Vector3(-h.x,  h.y, -h.z),
                new Vector3(-h.x, -h.y,  h.z),
                new Vector3( h.x, -h.y,  h.z),
                new Vector3( h.x,  h.y,  h.z),
                new Vector3(-h.x,  h.y,  h.z)
            };
            for (int i = 0; i < 8; i++)
            {
                verts.Add(center + rot * corners[i]);
                cols.Add(col);
            }

            int[] boxTris =
            {
                0, 3, 2, 0, 2, 1,
                5, 6, 7, 5, 7, 4,
                4, 7, 3, 4, 3, 0,
                1, 2, 6, 1, 6, 5,
                3, 7, 6, 3, 6, 2,
                4, 0, 1, 4, 1, 5
            };
            for (int i = 0; i < boxTris.Length; i++)
                tris.Add(b + boxTris[i]);
        }

        private static void AddBoxPart(List<Vector3> verts, List<int> tris, Vector3 center, Vector3 size, float tiltXDeg = 0f, float tiltZDeg = 0f)
        {
            Quaternion rot = Quaternion.Euler(tiltXDeg, 0f, tiltZDeg);
            Vector3 h = size * 0.5f;
            int b = verts.Count;
            Vector3[] corners =
            {
                new Vector3(-h.x, -h.y, -h.z),
                new Vector3( h.x, -h.y, -h.z),
                new Vector3( h.x,  h.y, -h.z),
                new Vector3(-h.x,  h.y, -h.z),
                new Vector3(-h.x, -h.y,  h.z),
                new Vector3( h.x, -h.y,  h.z),
                new Vector3( h.x,  h.y,  h.z),
                new Vector3(-h.x,  h.y,  h.z)
            };
            for (int i = 0; i < 8; i++)
                verts.Add(center + rot * corners[i]);

            int[] boxTris =
            {
                0, 3, 2, 0, 2, 1, // -Z
                5, 6, 7, 5, 7, 4, // +Z
                4, 7, 3, 4, 3, 0, // -X
                1, 2, 6, 1, 6, 5, // +X
                3, 7, 6, 3, 6, 2, // +Y
                4, 0, 1, 4, 1, 5  // -Y
            };
            for (int i = 0; i < boxTris.Length; i++)
                tris.Add(b + boxTris[i]);
        }

        private static void AddTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddTri(verts, tris, a, b, c);
            AddTri(verts, tris, a, c, d);
        }

        // ==================== HEROIC HAND-PAINTED HUMAN ANATOMY ====================

        public static Mesh GetHumanTorso(TorsoBuildType build)
        {
            return GetOrCreate($"HumanTorso_v2_{build}", () =>
            {
                LoftRing[] rings = build switch
                {
                    TorsoBuildType.HeroicBrute => new[] // Reference Warcraft/gladiator muscular titan!
                    {
                        new LoftRing(-0.34f, 0.215f, 0.165f, 0.000f), // 0: Pelvis base
                        new LoftRing(-0.20f, 0.195f, 0.155f, 0.012f), // 1: Tapered waist / lower abs
                        new LoftRing(-0.06f, 0.225f, 0.178f, 0.022f), // 2: Mid 6-pack abs / obliques
                        new LoftRing( 0.08f, 0.275f, 0.205f, 0.026f), // 3: Lower pectoral shelf / ribs
                        new LoftRing( 0.22f, 0.345f, 0.235f, 0.036f), // 4: Massive sculpted pectorals & lats
                        new LoftRing( 0.34f, 0.365f, 0.210f, 0.015f), // 5: Broad heroic deltoid/collarbone shelf
                        new LoftRing( 0.43f, 0.245f, 0.160f, 0.002f), // 6: Sloping muscular trapezius bridge
                        new LoftRing( 0.50f, 0.135f, 0.130f, 0.008f), // 7: Thick warrior neck base
                        new LoftRing( 0.56f, 0.112f, 0.112f, 0.014f)  // 8: Upper neck socket
                    },
                    TorsoBuildType.StoutBelly => new[] // Heavy Norse strongman powerhouse (broad chest + thick strongman waist, not an egg!)
                    {
                        new LoftRing(-0.34f, 0.235f, 0.195f, 0.006f),
                        new LoftRing(-0.18f, 0.242f, 0.215f, 0.018f),
                        new LoftRing(-0.02f, 0.275f, 0.238f, 0.028f),
                        new LoftRing( 0.12f, 0.315f, 0.242f, 0.030f),
                        new LoftRing( 0.25f, 0.358f, 0.246f, 0.032f),
                        new LoftRing( 0.36f, 0.352f, 0.212f, 0.012f),
                        new LoftRing( 0.44f, 0.235f, 0.160f, 0.004f),
                        new LoftRing( 0.50f, 0.135f, 0.128f, 0.008f),
                        new LoftRing( 0.56f, 0.112f, 0.112f, 0.012f)
                    },
                    TorsoBuildType.Slim => new[]
                    {
                        new LoftRing(-0.32f, 0.185f, 0.140f, 0.000f),
                        new LoftRing(-0.17f, 0.150f, 0.120f, 0.008f),
                        new LoftRing(-0.02f, 0.170f, 0.132f, 0.014f),
                        new LoftRing( 0.12f, 0.205f, 0.150f, 0.022f),
                        new LoftRing( 0.24f, 0.238f, 0.165f, 0.024f),
                        new LoftRing( 0.35f, 0.235f, 0.138f, 0.005f),
                        new LoftRing( 0.42f, 0.135f, 0.105f, 0.004f),
                        new LoftRing( 0.48f, 0.088f, 0.088f, 0.008f),
                        new LoftRing( 0.54f, 0.080f, 0.080f, 0.010f)
                    },
                    _ => new[] // Heroic V-taper Athletic (Marcus / Nero / Vex / Koda)
                    {
                        new LoftRing(-0.33f, 0.200f, 0.150f, 0.000f),
                        new LoftRing(-0.18f, 0.180f, 0.140f, 0.010f),
                        new LoftRing(-0.03f, 0.205f, 0.158f, 0.018f),
                        new LoftRing( 0.10f, 0.245f, 0.178f, 0.024f),
                        new LoftRing( 0.24f, 0.295f, 0.200f, 0.030f),
                        new LoftRing( 0.35f, 0.298f, 0.172f, 0.010f),
                        new LoftRing( 0.43f, 0.185f, 0.132f, 0.004f),
                        new LoftRing( 0.49f, 0.105f, 0.102f, 0.008f),
                        new LoftRing( 0.55f, 0.095f, 0.095f, 0.012f)
                    }
                };

                bool muscular = build != TorsoBuildType.Slim;
                return BuildSmoothLoftedMesh($"Torso_{build}", rings, 16, capBottom: true, capTop: true, angleOffsetRad: 0f,
                    radialMod: (r, f) =>
                    {
                        float ang = f * Mathf.PI * 2f;
                        float sinA = Mathf.Sin(ang); // +1 front (+Z), -1 back (-Z)
                        float cosA = Mathf.Cos(ang); // +-1 sides (+-X)
                        float mod = 1f;
                        if (muscular)
                        {
                            // Sculpted twin pectorals with central sternum cleft on front chest (r == 4)
                            if (r == 4 && sinA > 0.25f)
                            {
                                float pecLobe = Mathf.Sin(Mathf.Clamp01(Mathf.Abs(cosA) * 1.6f) * Mathf.PI);
                                float cleft = Mathf.Exp(-cosA * cosA * 18f);
                                mod += 0.09f * pecLobe * sinA - 0.06f * cleft * sinA;
                            }
                            // Subtle sculpted abs & rib taper (r == 2, 3)
                            if ((r == 2 || r == 3) && sinA > 0.35f)
                            {
                                float abCenter = Mathf.Exp(-cosA * cosA * 22f);
                                mod -= 0.04f * abCenter * sinA;
                            }
                            // Back spine groove (-Z)
                            if (r >= 2 && r <= 5 && sinA < -0.55f)
                                mod -= 0.055f * Mathf.Exp(-cosA * cosA * 20f);
                        }
                        return mod;
                    },
                    vertexColor: (r, f, p) =>
                    {
                        float ang = f * Mathf.PI * 2f;
                        float sinA = Mathf.Sin(ang);
                        float cosA = Mathf.Cos(ang);
                        // Hand-painted Warcraft-style muscle highlights & warm crevice shadows
                        float shade = Mathf.Lerp(0.86f, 1.06f, (float)r / 8f);
                        float warm = 0.08f;
                        if (muscular && sinA > 0.2f)
                        {
                            // Highlight tops of pecs & traps; warm shadow under pecs (r==3), sternum cleft, & waist
                            float cleft = Mathf.Exp(-cosA * cosA * 18f) * sinA;
                            if (r == 4) { shade += 0.06f * sinA - 0.14f * cleft; warm += 0.25f * cleft; }
                            if (r == 3) { shade -= 0.12f * sinA; warm += 0.35f * sinA; }
                            if (r == 2) { shade -= 0.07f * cleft; warm += 0.22f * cleft; }
                            if (r == 1) { shade -= 0.10f; warm += 0.28f; }
                            if (r == 5 || r == 6) { shade += 0.05f; }
                        }
                        else if (sinA < -0.45f && r >= 2 && r <= 5)
                        {
                            float spine = Mathf.Exp(-cosA * cosA * 18f);
                            shade -= 0.13f * spine;
                            warm += 0.25f * spine;
                        }
                        if (r == 0) { shade -= 0.14f; warm += 0.20f; }
                        return ArenaPalette.ShadeTint(shade, warm);
                    });
            });
        }

        public static Mesh GetHumanHead()
        {
            return GetOrCreate("HumanHead_v2", () =>
            {
                // Smooth 14-sided sculpted stylized heroic head (chin -> strong jaw -> cheeks -> brow -> skull)
                var rings = new[]
                {
                    new LoftRing(-0.145f, 0.072f, 0.095f,  0.036f), // Strong sculpted chin
                    new LoftRing(-0.075f, 0.134f, 0.144f,  0.022f), // Defined jawline
                    new LoftRing( 0.015f, 0.160f, 0.168f,  0.014f), // Lower cheek
                    new LoftRing( 0.085f, 0.168f, 0.175f,  0.008f), // Cheekbone / eye socket
                    new LoftRing( 0.150f, 0.168f, 0.182f,  0.006f), // Brow ridge
                    new LoftRing( 0.235f, 0.148f, 0.164f, -0.008f), // Upper cranium
                    new LoftRing( 0.300f, 0.076f, 0.090f, -0.014f)  // Crown
                };
                return BuildSmoothLoftedMesh("HumanHead", rings, 14, capBottom: true, capTop: true, angleOffsetRad: 0f,
                    vertexColor: (r, f, p) =>
                    {
                        float sinA = Mathf.Sin(f * Mathf.PI * 2f);
                        float shade = Mathf.Lerp(0.88f, 1.04f, (float)r / 6f);
                        float warm = 0.06f;
                        if (r == 3 && sinA > 0.35f) { shade -= 0.05f; warm += 0.24f; } // Subtle painted eye-socket & cheek warmth
                        if (r == 0) { shade -= 0.10f; warm += 0.20f; } // Under-chin shadow
                        return ArenaPalette.ShadeTint(shade, warm);
                    });
            });
        }

        public static Mesh GetHumanNose()
        {
            return GetOrCreate("HumanNose_v2", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                Color hi = ArenaPalette.ShadeTint(1.04f, 0.12f);
                Color mid = ArenaPalette.ShadeTint(0.95f, 0.22f);
                Color sh = ArenaPalette.ShadeTint(0.84f, 0.30f);

                Vector3 top = new Vector3(0f, 0.055f, 0f);
                Vector3 tip = new Vector3(0f, -0.020f, 0.050f);
                Vector3 botL = new Vector3(-0.025f, -0.032f, 0.002f);
                Vector3 botR = new Vector3( 0.025f, -0.032f, 0.002f);
                Vector3 back = new Vector3(0f, 0.00f, -0.012f);

                AddTriColored(verts, tris, cols, top, hi, botL, mid, tip, hi);
                AddTriColored(verts, tris, cols, top, hi, tip, hi, botR, mid);
                AddTriColored(verts, tris, cols, tip, mid, botL, sh, botR, sh);
                AddTriColored(verts, tris, cols, top, mid, back, sh, botL, sh);
                AddTriColored(verts, tris, cols, top, mid, botR, sh, back, sh);
                return BuildColoredMesh("HumanNose", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetHumanEar()
        {
            return GetOrCreate("HumanEar_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.042f, 0.016f, 0.022f),
                    new LoftRing( 0.000f, 0.024f, 0.032f),
                    new LoftRing( 0.042f, 0.018f, 0.024f)
                };
                return BuildSmoothLoftedMesh("HumanEar", rings, 8, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(0.94f, 0.22f));
            });
        }

        public static Mesh GetUpperArm()
        {
            return GetOrCreate("UpperArm_v2", () =>
            {
                // Heroic broad rounded deltoid cap swelling smoothly into defined bicep/tricep down to elbow y = -0.26
                var rings = new[]
                {
                    new LoftRing(-0.275f, 0.072f, 0.074f,  0.016f), // Elbow joint
                    new LoftRing(-0.185f, 0.094f, 0.098f,  0.014f), // Lower bicep/tricep bulge
                    new LoftRing(-0.095f, 0.106f, 0.106f,  0.006f), // Mid bicep / deltoid base
                    new LoftRing(-0.015f, 0.122f, 0.118f,  0.000f), // Heroic deltoid peak
                    new LoftRing( 0.068f, 0.092f, 0.090f,  0.000f)  // Rounded shoulder cap
                };
                return BuildSmoothLoftedMesh("UpperArm", rings, 12, capBottom: true, capTop: true, angleOffsetRad: 0f,
                    vertexColor: (r, f, p) =>
                    {
                        float shade = r == 3 ? 1.06f : (r == 2 ? 0.94f : (r == 0 ? 0.88f : 0.98f));
                        float warm = (r == 2 || r == 0) ? 0.24f : 0.08f;
                        return ArenaPalette.ShadeTint(shade, warm);
                    });
            });
        }

        public static Mesh GetForearmAndHand(bool isLeft = false)
        {
            return GetOrCreate(isLeft ? "ForearmAndHand_v3_L" : "ForearmAndHand_v3_R", () =>
            {
                // Heroic Warcraft-style muscular forearm swelling toward bracer/wrist -> sculpted palm, curved fingers & thumb!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                var rings = new[]
                {
                    new LoftRing( 0.035f, 0.070f, 0.070f, -0.010f), // Elbow cap
                    new LoftRing(-0.035f, 0.088f, 0.090f,  0.042f), // Thick muscular forearm
                    new LoftRing(-0.095f, 0.076f, 0.078f,  0.108f), // Mid-forearm taper
                    new LoftRing(-0.132f, 0.062f, 0.066f,  0.155f), // Wrist
                    new LoftRing(-0.158f, 0.078f, 0.084f,  0.205f), // Broad heroic palm
                    new LoftRing(-0.188f, 0.064f, 0.068f,  0.245f)  // Sculpted curled fingers
                };
                Mesh armMesh = BuildSmoothLoftedMesh("tmpArm", rings, 12, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 3 ? 0.90f : (r == 1 ? 1.04f : 0.98f), r >= 4 ? 0.20f : 0.12f));

                verts.AddRange(armMesh.vertices);
                cols.AddRange(armMesh.colors);
                tris.AddRange(armMesh.triangles);

                // Add sculpted heroic thumb & knuckle ridge mirrored cleanly for Left vs Right fist!
                Color handHi = ArenaPalette.ShadeTint(1.02f, 0.16f);
                Color handSh = ArenaPalette.ShadeTint(0.88f, 0.24f);
                float thumbX = isLeft ? 0.045f : -0.045f;
                float thumbYaw = isLeft ? 16f : -16f;
                float thumbRoll = isLeft ? 18f : -18f;
                float knuckleX = isLeft ? -0.006f : 0.006f;
                AddBoxColored(verts, tris, cols, new Vector3(thumbX, -0.145f, 0.228f), new Vector3(0.052f, 0.045f, 0.078f), handHi, 18f, thumbYaw, thumbRoll);
                AddBoxColored(verts, tris, cols, new Vector3(knuckleX, -0.185f, 0.258f), new Vector3(0.115f, 0.048f, 0.058f), handSh, 28f, 0f, 0f);
                return BuildColoredMesh(isLeft ? "ForearmAndHand_L" : "ForearmAndHand_R", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetThigh()
        {
            return GetOrCreate("Thigh_v2", () =>
            {
                // Pivoted at hip (0,0,0), extends to knee at y = -0.37 with muscular quad flare!
                var rings = new[]
                {
                    new LoftRing(-0.39f, 0.082f, 0.084f,  0.012f), // Knee cap base
                    new LoftRing(-0.27f, 0.104f, 0.110f,  0.016f), // Sculpted quad bulge
                    new LoftRing(-0.12f, 0.126f, 0.128f,  0.008f), // Heavy upper thigh
                    new LoftRing( 0.04f, 0.108f, 0.112f,  0.000f)  // Hip socket cap
                };
                return BuildSmoothLoftedMesh("Thigh", rings, 12, capBottom: true, capTop: true, angleOffsetRad: 0f,
                    vertexColor: (r, f, p) => ArenaPalette.ShadeTint(r == 1 ? 1.05f : (r == 0 ? 0.90f : 0.97f), r == 0 ? 0.28f : 0.12f));
            });
        }

        public static Mesh GetCalf()
        {
            return GetOrCreate("Calf_v2", () =>
            {
                // Pivoted at KneePivot (0,0,0), extends to ankle y = -0.30 with muscular calf curve!
                var rings = new[]
                {
                    new LoftRing(-0.305f, 0.064f, 0.068f,  0.002f), // Ankle
                    new LoftRing(-0.200f, 0.094f, 0.100f, -0.014f), // Heroic gastrocnemius calf bulge
                    new LoftRing(-0.085f, 0.092f, 0.096f,  0.006f), // Upper shin
                    new LoftRing( 0.035f, 0.082f, 0.084f,  0.014f)  // Kneecap
                };
                return BuildSmoothLoftedMesh("Calf", rings, 12, capBottom: true, capTop: true, angleOffsetRad: 0f,
                    vertexColor: (r, f, p) => ArenaPalette.ShadeTint(r == 3 ? 1.05f : (r == 0 ? 0.88f : 0.98f), r == 3 ? 0.18f : 0.14f));
            });
        }

        public static Mesh GetBoot()
        {
            return GetSandalSoleAndStraps();
        }

        public static Mesh GetSandalSoleAndStraps()
        {
            return GetOrCreate("RomanSandalStraps_v2", () =>
            {
                // Thick curved Roman sandal sole sitting cleanly at bottom local Y = -0.055 (matches world Y = 0!)
                // Plus leather heel wrap, arch strap, and ankle collar!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                Color soleDark = ArenaPalette.ShadeTint(0.76f, 0.15f);
                Color strapMid = ArenaPalette.ShadeTint(1.00f, 0.10f);
                Color studHi = ArenaPalette.ShadeTint(1.18f, 0.02f);

                // Heavy sandal sole
                AddBoxColored(verts, tris, cols, new Vector3(0f, -0.038f, 0.045f), new Vector3(0.168f, 0.034f, 0.275f), soleDark);
                // Heel cup & ankle strap
                AddBoxColored(verts, tris, cols, new Vector3(0f,  0.010f, -0.075f), new Vector3(0.148f, 0.082f, 0.045f), strapMid);
                AddBoxColored(verts, tris, cols, new Vector3(0f,  0.058f, -0.008f), new Vector3(0.156f, 0.036f, 0.156f), strapMid);
                // Forefoot arch leather strap across bare toes + center T-strap!
                AddBoxColored(verts, tris, cols, new Vector3(0f,  0.006f, 0.082f), new Vector3(0.164f, 0.034f, 0.056f), strapMid, 12f);
                AddBoxColored(verts, tris, cols, new Vector3(0f,  0.022f, 0.042f), new Vector3(0.038f, 0.026f, 0.115f), studHi, 18f);
                return BuildColoredMesh("RomanSandalStraps", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetSandalFoot()
        {
            return GetOrCreate("RomanSandalFoot_v2", () =>
            {
                // Sculpted bare muscular foot & toes resting snugly inside the open Roman sandal!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                Color footHi = ArenaPalette.ShadeTint(1.02f, 0.14f);
                Color footToe = ArenaPalette.ShadeTint(0.95f, 0.22f);

                AddBoxColored(verts, tris, cols, new Vector3(0f,  0.005f, 0.025f), new Vector3(0.142f, 0.068f, 0.215f), footHi, 6f);
                AddBoxColored(verts, tris, cols, new Vector3(0f, -0.008f, 0.132f), new Vector3(0.146f, 0.044f, 0.072f), footToe, 10f);
                return BuildColoredMesh("RomanSandalFoot", verts, tris, cols, flatSplit: false);
            });
        }

        // ==================== HEROIC CLOTHING, HARNESSES, ARMOR & HEADGEAR ====================

        public static Mesh GetPleatedSkirt()
        {
            return GetOrCreate("PleatedSkirt_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.20f, 0.33f, 0.25f, 0.00f),
                    new LoftRing(-0.07f, 0.26f, 0.20f, 0.00f),
                    new LoftRing( 0.07f, 0.22f, 0.17f, 0.00f)
                };
                return BuildSmoothLoftedMesh("PleatedSkirt", rings, 16, capBottom: true, capTop: true, angleOffsetRad: 0f,
                    radialMod: (r, frac) =>
                    {
                        float pleat = Mathf.Cos(frac * Mathf.PI * 16f);
                        return 1f + (r == 0 ? 0.075f : (r == 1 ? 0.04f : 0.015f)) * pleat;
                    },
                    vertexColor: (r, frac, p) =>
                    {
                        float pleat = Mathf.Cos(frac * Mathf.PI * 16f);
                        float shade = (r == 0 ? 0.90f : 0.98f) + pleat * 0.08f;
                        return ArenaPalette.ShadeTint(shade, pleat < 0f ? 0.18f : 0.04f);
                    });
            });
        }

        public static Mesh GetBeltRing()
        {
            return GetOrCreate("BeltRing_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.058f, 0.232f, 0.178f, 0.004f),
                    new LoftRing(-0.025f, 0.246f, 0.192f, 0.004f),
                    new LoftRing( 0.025f, 0.246f, 0.192f, 0.004f),
                    new LoftRing( 0.058f, 0.230f, 0.176f, 0.004f)
                };
                return BuildSmoothLoftedMesh("BeltRing", rings, 16, capBottom: true, capTop: true, angleOffsetRad: 0f,
                    vertexColor: (r, f, p) => ArenaPalette.ShadeTint((r == 1 || r == 2) ? 1.04f : 0.80f, 0.12f));
            });
        }

        public static Mesh GetBeltStuds()
        {
            return GetOrCreate("BeltStuds_v2", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                Color hi = ArenaPalette.ShadeTint(1.12f, 0.02f);
                const int count = 10;
                for (int i = 0; i < count; i++)
                {
                    float ang = ((float)i / count) * Mathf.PI * 2f;
                    float x = Mathf.Cos(ang) * 0.248f;
                    float z = Mathf.Sin(ang) * 0.196f + 0.004f;
                    float yaw = -ang * Mathf.Rad2Deg + 90f;
                    AddBoxColored(verts, tris, cols, new Vector3(x, 0f, z), new Vector3(0.036f, 0.038f, 0.022f), hi, 0f, 0f, yaw);
                }
                return BuildColoredMesh("BeltStuds", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetGladiatorTassets()
        {
            return GetOrCreate("GladiatorTassets_v2", () =>
            {
                // Reference-accurate overlapping crimson pteruges (5 front leather/cloth strips + 5 rear strips, open muscular hips!)
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                float[] xOffsets = { -0.115f, -0.058f, 0f, 0.058f, 0.115f };
                float[] lengths  = {  0.220f,  0.275f, 0.315f, 0.275f, 0.220f };
                float[] zPush    = { -0.022f, -0.008f, 0.006f, -0.008f, -0.022f };

                for (int side = 0; side < 2; side++)
                {
                    float zSign = side == 0 ? 1f : -1f;
                    float baseZ = side == 0 ? 0.172f : -0.160f;
                    for (int i = 0; i < xOffsets.Length; i++)
                    {
                        float len = lengths[i];
                        float x = xOffsets[i];
                        float z = baseZ + zSign * zPush[i];
                        float s = side == 0 ? (i == 2 ? 1.06f : (i == 1 || i == 3 ? 0.96f : 0.86f)) : 0.84f;
                        Color topCol = ArenaPalette.ShadeTint(s * 0.92f, 0.14f);
                        Color tipCol = ArenaPalette.ShadeTint(s * 1.04f, 0.08f);

                        // Upper tasset panel + tapered lower flap
                        AddBoxColored(verts, tris, cols,
                            new Vector3(x, -len * 0.34f, z),
                            new Vector3(0.054f, len * 0.68f, 0.030f),
                            topCol, zSign * 5f, x * -28f, zSign * x * 95f);
                        AddBoxColored(verts, tris, cols,
                            new Vector3(x * 1.04f, -len * 0.78f, z + zSign * 0.012f),
                            new Vector3(0.044f, len * 0.38f, 0.024f),
                            tipCol, zSign * 10f, x * -34f, zSign * x * 95f);
                    }
                }

                // Modest sculpted dark leather breech/hip wrap underneath so there is zero gap between legs & waist
                var breechRings = new[]
                {
                    new LoftRing(-0.145f, 0.195f, 0.155f, 0.002f),
                    new LoftRing(-0.075f, 0.222f, 0.172f, 0.004f),
                    new LoftRing( 0.015f, 0.225f, 0.174f, 0.004f)
                };
                Mesh bMesh = BuildSmoothLoftedMesh("breech", breechRings, 14, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(0.68f, 0.22f));
                int vBase = verts.Count;
                verts.AddRange(bMesh.vertices);
                cols.AddRange(bMesh.colors);
                foreach (int t in bMesh.triangles) tris.Add(vBase + t);

                return BuildColoredMesh("GladiatorTassets", verts, tris, cols, flatSplit: false);
            });
        }

        private static void EvalHarnessPoint(TorsoBuildType build, float ang, out Vector3 center, out Vector3 radial, out Vector3 tang)
        {
            float c = Mathf.Cos(ang);
            float s = Mathf.Sin(ang);

            // Tapered X span (wider at left shoulder c>0, tighter at V-tapered right waist c<0!) + generous back clearance!
            float xTop = build == TorsoBuildType.HeroicBrute ? 0.315f : (build == TorsoBuildType.StoutBelly ? 0.320f : (build == TorsoBuildType.Slim ? 0.215f : 0.270f));
            float xBot = build == TorsoBuildType.HeroicBrute ? 0.208f : (build == TorsoBuildType.StoutBelly ? 0.255f : (build == TorsoBuildType.Slim ? 0.165f : 0.195f));
            float topFrac = c * 0.5f + 0.5f;
            float xSpan = Mathf.Lerp(xBot, xTop, topFrac);

            float frontChestZ = build == TorsoBuildType.HeroicBrute ? 0.312f : (build == TorsoBuildType.StoutBelly ? 0.314f : (build == TorsoBuildType.Slim ? 0.214f : 0.276f));
            float backChestZ  = build == TorsoBuildType.HeroicBrute ? 0.258f : (build == TorsoBuildType.StoutBelly ? 0.252f : (build == TorsoBuildType.Slim ? 0.172f : 0.212f));
            float frontWaistZ = build == TorsoBuildType.HeroicBrute ? 0.184f : (build == TorsoBuildType.StoutBelly ? 0.238f : (build == TorsoBuildType.Slim ? 0.138f : 0.165f));
            float backWaistZ  = build == TorsoBuildType.HeroicBrute ? 0.180f : (build == TorsoBuildType.StoutBelly ? 0.215f : (build == TorsoBuildType.Slim ? 0.132f : 0.158f));

            // Diagonal loop from left shoulder (-X, +Y) cleanly across pecs to right waist (+X, -Y)
            float x = -xSpan * c;
            float y =  0.245f * c + 0.088f;
            float yFrac = Mathf.Clamp01((y + 0.16f) / 0.48f);
            float depthZ = s >= 0f
                ? Mathf.Lerp(frontWaistZ, frontChestZ, yFrac)
                : Mathf.Lerp(backWaistZ, backChestZ, yFrac);
            float z = s * depthZ + 0.012f;

            center = new Vector3(x, y, z);
            radial = new Vector3(x / Mathf.Max(0.1f, xSpan), (y - 0.088f) * 0.28f, z / Mathf.Max(0.1f, depthZ)).normalized;
            tang = new Vector3(xSpan * s, -0.245f * s, Mathf.Cos(ang) * depthZ).normalized;
        }

        public static Mesh GetStuddedChestHarness(TorsoBuildType build = TorsoBuildType.Athletic)
        {
            return GetOrCreate($"StuddedChestHarness_v3_{build}", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                const int segs = 28;
                float bandHalfW = build == TorsoBuildType.HeroicBrute ? 0.046f : 0.038f;
                float thickness = 0.022f;

                var innerL = new Vector3[segs];
                var innerR = new Vector3[segs];
                var outerL = new Vector3[segs];
                var outerR = new Vector3[segs];

                for (int i = 0; i < segs; i++)
                {
                    float ang = ((float)i / segs) * Mathf.PI * 2f;
                    EvalHarnessPoint(build, ang, out Vector3 center, out Vector3 radial, out Vector3 tang);
                    Vector3 sideDir = Vector3.Cross(radial, tang).normalized;

                    innerL[i] = center - sideDir * bandHalfW - radial * 0.008f;
                    innerR[i] = center + sideDir * bandHalfW - radial * 0.008f;
                    outerL[i] = center - sideDir * bandHalfW + radial * thickness;
                    outerR[i] = center + sideDir * bandHalfW + radial * thickness;
                }

                Color cEdge = ArenaPalette.ShadeTint(0.82f, 0.16f);
                Color cMid = ArenaPalette.ShadeTint(1.04f, 0.08f);

                for (int i = 0; i < segs; i++)
                {
                    int next = (i + 1) % segs;
                    AddQuadColored(verts, tris, cols, outerL[i], cMid, outerR[i], cMid, outerR[next], cMid, outerL[next], cMid);
                    AddQuadColored(verts, tris, cols, innerR[i], cEdge, innerL[i], cEdge, innerL[next], cEdge, innerR[next], cEdge);
                    AddQuadColored(verts, tris, cols, innerL[i], cEdge, outerL[i], cMid, outerL[next], cMid, innerL[next], cEdge);
                    AddQuadColored(verts, tris, cols, outerR[i], cMid, innerR[i], cEdge, innerR[next], cEdge, outerR[next], cMid);
                }

                return BuildColoredMesh($"StuddedChestHarness_{build}", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetChestHarnessStuds(TorsoBuildType build = TorsoBuildType.Athletic)
        {
            return GetOrCreate($"ChestHarnessStuds_v3_{build}", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                Color studCol = ArenaPalette.ShadeTint(1.16f, -0.02f);

                float[] anglesDeg = { 28f, 62f, 96f, 130f, 218f, 254f, 290f, 326f };
                foreach (float deg in anglesDeg)
                {
                    float ang = deg * Mathf.Deg2Rad;
                    EvalHarnessPoint(build, ang, out Vector3 center, out Vector3 radial, out _);
                    AddBoxColored(verts, tris, cols, center + radial * 0.024f, new Vector3(0.030f, 0.030f, 0.022f), studCol, 0f, -42f, Mathf.Sin(ang) >= 0f ? 0f : 180f);
                }

                return BuildColoredMesh($"ChestHarnessStuds_{build}", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetLimbStrap(bool crossed)
        {
            return GetOrCreate(crossed ? "LimbStrapCrossed_v2" : "LimbStrapBand_v2", () =>
            {
                if (!crossed)
                {
                    var rings = new[]
                    {
                        new LoftRing(-0.034f, 0.106f, 0.108f),
                        new LoftRing(-0.014f, 0.116f, 0.118f),
                        new LoftRing( 0.014f, 0.116f, 0.118f),
                        new LoftRing( 0.034f, 0.106f, 0.108f)
                    };
                    return BuildSmoothLoftedMesh("LimbStrapBand", rings, 12, true, true, 0f, null,
                        (r, f, p) => ArenaPalette.ShadeTint((r == 1 || r == 2) ? 1.05f : 0.80f, 0.14f));
                }
                else
                {
                    // Crossed Roman X-wrap leather straps (for muscular forearms & calves, matching reference!)
                    var verts = new List<Vector3>();
                    var tris = new List<int>();
                    var cols = new List<Color>();
                    Color cBright = ArenaPalette.ShadeTint(1.04f, 0.10f);
                    Color cDark = ArenaPalette.ShadeTint(0.80f, 0.16f);

                    foreach (float tilt in new[] { 24f, -24f })
                    {
                        Quaternion rot = Quaternion.Euler(tilt, 0f, tilt * 0.45f);
                        const int segs = 12;
                        float rIn = 0.094f;
                        float rOut = 0.114f;
                        float hHalf = 0.022f;
                        var bIn = new Vector3[segs];
                        var tIn = new Vector3[segs];
                        var bOut = new Vector3[segs];
                        var tOut = new Vector3[segs];
                        for (int i = 0; i < segs; i++)
                        {
                            float a = ((float)i / segs) * Mathf.PI * 2f;
                            float cx = Mathf.Cos(a);
                            float cz = Mathf.Sin(a);
                            bIn[i]  = rot * new Vector3(cx * rIn,  -hHalf, cz * rIn);
                            tIn[i]  = rot * new Vector3(cx * rIn,   hHalf, cz * rIn);
                            bOut[i] = rot * new Vector3(cx * rOut, -hHalf, cz * rOut);
                            tOut[i] = rot * new Vector3(cx * rOut,  hHalf, cz * rOut);
                        }
                        for (int i = 0; i < segs; i++)
                        {
                            int n = (i + 1) % segs;
                            AddQuadColored(verts, tris, cols, bOut[i], cDark, tOut[i], cBright, tOut[n], cBright, bOut[n], cDark);
                            AddQuadColored(verts, tris, cols, tOut[i], cBright, tIn[i], cDark, tIn[n], cDark, tOut[n], cBright);
                            AddQuadColored(verts, tris, cols, bIn[i], cDark, bOut[i], cDark, bOut[n], cDark, bIn[n], cDark);
                        }
                    }
                    return BuildColoredMesh("LimbStrapCrossed", verts, tris, cols, flatSplit: false);
                }
            });
        }

        public static Mesh GetChestSash()
        {
            return GetStuddedChestHarness();
        }

        public static Mesh GetCurvedCape()
        {
            return GetOrCreate("CurvedCape_v3", () =>
            {
                // Pivots at shoulder back (0,0,0), subdivided 8x6 draped cloak for crisp traveling cloth ripples!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                const int colsX = 8;
                const int rowsY = 6;
                var back = new Vector3[rowsY + 1, colsX + 1];
                var front = new Vector3[rowsY + 1, colsX + 1];
                var vCol = new Color[rowsY + 1, colsX + 1];

                for (int r = 0; r <= rowsY; r++)
                {
                    float t = (float)r / rowsY;
                    float y = -t * 0.84f;
                    float halfW = Mathf.Lerp(0.20f, 0.39f, t);
                    float baseZ = Mathf.Lerp(0.01f, -0.11f, t);
                    for (int c = 0; c <= colsX; c++)
                    {
                        float u = ((float)c / colsX) * 2f - 1f; // -1..1
                        float fold = Mathf.Cos(u * Mathf.PI * 2.0f) * 0.024f * t;
                        float x = u * halfW;
                        float z = baseZ - Mathf.Abs(u) * 0.026f + fold;
                        back[r, c]  = new Vector3(x, y, z);
                        front[r, c] = new Vector3(x, y, z + 0.024f);
                        float shade = Mathf.Lerp(1.04f, 0.80f, t) + (fold > 0f ? 0.06f : -0.05f);
                        vCol[r, c] = ArenaPalette.ShadeTint(shade, t * 0.16f);
                    }
                }

                for (int r = 0; r < rowsY; r++)
                {
                    for (int c = 0; c < colsX; c++)
                    {
                        AddQuadColored(verts, tris, cols,
                            back[r, c], vCol[r, c], back[r, c + 1], vCol[r, c + 1],
                            back[r + 1, c + 1], vCol[r + 1, c + 1], back[r + 1, c], vCol[r + 1, c]);
                        AddQuadColored(verts, tris, cols,
                            front[r, c + 1], vCol[r, c + 1], front[r, c], vCol[r, c],
                            front[r + 1, c], vCol[r + 1, c], front[r + 1, c + 1], vCol[r + 1, c + 1]);
                    }
                }
                return BuildColoredMesh("CurvedCape", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetLoinCloth()
        {
            return GetOrCreate("LoinCloth_v3", () =>
            {
                // Subdivided 5x3 tapered front cloth tabard so strides & wind produce smooth bottom-edge ripple!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                const int rows = 5;
                const int colsX = 3;
                var front = new Vector3[rows + 1, colsX + 1];
                var back = new Vector3[rows + 1, colsX + 1];
                var col = new Color[rows + 1, colsX + 1];

                for (int r = 0; r <= rows; r++)
                {
                    float t = (float)r / rows;
                    float y = -t * 0.32f;
                    float halfW = Mathf.Lerp(0.115f, 0.072f, t);
                    float zCenter = 0.012f + t * 0.022f;
                    for (int c = 0; c <= colsX; c++)
                    {
                        float u = ((float)c / colsX) * 2f - 1f;
                        float x = u * halfW;
                        front[r, c] = new Vector3(x, y, zCenter + 0.016f);
                        back[r, c]  = new Vector3(x, y, zCenter - 0.014f);
                        col[r, c] = ArenaPalette.ShadeTint(Mathf.Lerp(0.90f, 1.06f, t), 0.10f);
                    }
                }

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < colsX; c++)
                    {
                        AddQuadColored(verts, tris, cols,
                            front[r, c], col[r, c], front[r, c + 1], col[r, c + 1],
                            front[r + 1, c + 1], col[r + 1, c + 1], front[r + 1, c], col[r + 1, c]);
                        AddQuadColored(verts, tris, cols,
                            back[r, c + 1], col[r, c + 1], back[r, c], col[r, c],
                            back[r + 1, c], col[r + 1, c], back[r + 1, c + 1], col[r + 1, c + 1]);
                    }
                }

                return BuildColoredMesh("LoinCloth", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetSculptedPauldron(bool furMantle)
        {
            return GetOrCreate(furMantle ? "FurPauldron_v2" : "MetalPauldron_v2", () =>
            {
                if (furMantle)
                {
                    var rings = new[]
                    {
                        new LoftRing(-0.09f, 0.21f, 0.22f),
                        new LoftRing(-0.01f, 0.19f, 0.20f),
                        new LoftRing( 0.06f, 0.15f, 0.16f),
                        new LoftRing( 0.11f, 0.09f, 0.10f)
                    };
                    return BuildSmoothLoftedMesh("FurPauldron", rings, 14, true, true, 0f,
                        (r, f) => r == 0 ? (1f + 0.14f * Mathf.Sin(f * Mathf.PI * 14f)) : 1f,
                        (r, f, p) => ArenaPalette.ShadeTint(r == 0 ? 0.78f : (r >= 2 ? 1.08f : 0.94f), 0.16f));
                }
                else
                {
                    // Tighter reference-accurate beveled steel gladiator shoulder pauldron hugging the deltoid cap!
                    var rings = new[]
                    {
                        new LoftRing(-0.088f, 0.180f, 0.192f, 0.00f, -0.014f), // Lower bevel rim
                        new LoftRing(-0.062f, 0.198f, 0.210f, 0.00f, -0.018f), // Thick raised gleaming rim!
                        new LoftRing(-0.012f, 0.172f, 0.182f, 0.00f, -0.008f), // Recessed forged iron dome wall
                        new LoftRing( 0.052f, 0.138f, 0.148f, 0.00f,  0.006f), // Upper curve
                        new LoftRing( 0.098f, 0.082f, 0.090f, 0.00f,  0.018f)  // Inner collar cap
                    };
                    return BuildSmoothLoftedMesh("MetalPauldron", rings, 14, true, true, 0f,
                        (r, f) =>
                        {
                            float cos = Mathf.Cos(f * Mathf.PI * 2f);
                            return cos < 0f ? 1f + (-cos) * 0.10f : 0.94f;
                        },
                        (r, f, p) =>
                        {
                            float shade = r == 1 ? 1.20f : (r == 2 ? 0.72f : (r == 3 ? 0.94f : (r == 4 ? 1.14f : 0.68f)));
                            return ArenaPalette.ShadeTint(shade, -0.04f);
                        });
                }
            });
        }

        public static Mesh GetRomanHelmet()
        {
            return GetOrCreate("RomanHelmet_v3", () =>
            {
                // Reference-accurate open-face gladiator helm: raised brow opening so eyes & brows are 100% visible!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                var domeRings = new[]
                {
                    new LoftRing(0.128f, 0.174f, 0.194f, -0.014f), // Raised cleanly above eyes & eyebrows!
                    new LoftRing(0.185f, 0.178f, 0.198f, -0.012f),
                    new LoftRing(0.242f, 0.156f, 0.174f, -0.012f),
                    new LoftRing(0.292f, 0.108f, 0.122f, -0.014f),
                    new LoftRing(0.324f, 0.048f, 0.058f, -0.016f)
                };
                Mesh dMesh = BuildSmoothLoftedMesh("tmpHelm", domeRings, 16, true, true, 0f,
                    (r, f) =>
                    {
                        float sin = Mathf.Sin(f * Mathf.PI * 2f); // +1 front, -1 back
                        if (r == 0 && sin < -0.45f) return 1.07f;
                        return 1f;
                    },
                    (r, f, p) =>
                    {
                        float shade = r == 0 ? 1.12f : (r == 2 || r == 3 ? 1.06f : (r == 4 ? 1.16f : 0.86f));
                        return ArenaPalette.ShadeTint(shade, -0.04f);
                    });
                verts.AddRange(dMesh.vertices);
                cols.AddRange(dMesh.colors);
                foreach (int t in dMesh.triangles) tris.Add(t);

                Color rimBright = ArenaPalette.ShadeTint(1.16f, -0.03f);
                Color cheekMid  = ArenaPalette.ShadeTint(0.86f, -0.04f);
                Color backDark  = ArenaPalette.ShadeTint(0.74f, -0.02f);

                // Sleek V-peaked nasal brow rim sitting cleanly ABOVE the eyes (y=0.138..0.152)!
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.132f, 0.186f), new Vector3(0.038f, 0.046f, 0.028f), rimBright, 14f, 0f);
                AddBoxColored(verts, tris, cols, new Vector3(-0.088f, 0.146f, 0.166f), new Vector3(0.14f, 0.028f, 0.038f), rimBright, -6f, 14f, -24f);
                AddBoxColored(verts, tris, cols, new Vector3( 0.088f, 0.146f, 0.166f), new Vector3(0.14f, 0.028f, 0.038f), rimBright, -6f, -14f, 24f);

                // Contoured cheekplates hugging sides of face cleanly while leaving entire front face open!
                AddBoxColored(verts, tris, cols, new Vector3(-0.154f, 0.042f, 0.032f), new Vector3(0.038f, 0.165f, 0.105f), cheekMid, 6f, 12f, -14f);
                AddBoxColored(verts, tris, cols, new Vector3( 0.154f, 0.042f, 0.032f), new Vector3(0.038f, 0.165f, 0.105f), cheekMid, 6f, -12f, 14f);

                // Curved rear neck guard
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.035f, -0.172f), new Vector3(0.255f, 0.165f, 0.046f), backDark, -16f, 0f);

                return BuildColoredMesh("RomanHelmet", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetRomanCrest()
        {
            return GetOrCreate("RomanCrest_v2", () =>
            {
                // Reference-accurate fanned crown of 7 individually sculpted crimson feathers!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                Color baseCol = ArenaPalette.ShadeTint(0.72f, 0.16f);
                Color midCol  = ArenaPalette.ShadeTint(0.98f, 0.08f);
                Color tipCol  = ArenaPalette.ShadeTint(1.16f, 0.02f);

                // Central spine base bracket
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.015f, -0.02f), new Vector3(0.042f, 0.042f, 0.24f), baseCol);

                // 7 sculpted fanned feathers sweeping front-to-back with slight alternating side splay!
                const int featherCount = 7;
                for (int i = 0; i < featherCount; i++)
                {
                    float frac = (float)i / (featherCount - 1); // 0 front -> 1 back
                    float zBase = Mathf.Lerp(0.085f, -0.145f, frac);
                    float pitchDeg = Mathf.Lerp(26f, -44f, frac);
                    float height = Mathf.Lerp(0.185f, 0.225f, Mathf.Sin(frac * Mathf.PI)) + 0.045f;
                    float splayZ = (i % 2 == 0 ? 1f : -1f) * (i == 3 ? 0f : 6.5f);

                    Quaternion rot = Quaternion.Euler(pitchDeg, 0f, splayZ);
                    Vector3 origin = new Vector3(0f, 0.025f, zBase);

                    Vector3 p0L = origin + rot * new Vector3(-0.014f, 0.00f,  0.022f);
                    Vector3 p0R = origin + rot * new Vector3( 0.014f, 0.00f,  0.022f);
                    Vector3 p0B = origin + rot * new Vector3( 0.000f, 0.00f, -0.022f);

                    Vector3 p1L = origin + rot * new Vector3(-0.024f, height * 0.56f,  0.028f);
                    Vector3 p1R = origin + rot * new Vector3( 0.024f, height * 0.56f,  0.028f);
                    Vector3 p1B = origin + rot * new Vector3( 0.000f, height * 0.56f, -0.032f);

                    Vector3 tip = origin + rot * new Vector3( 0.000f, height, -0.018f);

                    // Lower half of feather quill
                    AddQuadColored(verts, tris, cols, p0L, baseCol, p1L, midCol, p1R, midCol, p0R, baseCol);
                    AddQuadColored(verts, tris, cols, p0R, baseCol, p1R, midCol, p1B, midCol, p0B, baseCol);
                    AddQuadColored(verts, tris, cols, p0B, baseCol, p1B, midCol, p1L, midCol, p0L, baseCol);
                    // Pointed feather tip
                    AddTriColored(verts, tris, cols, p1L, midCol, tip, tipCol, p1R, midCol);
                    AddTriColored(verts, tris, cols, p1R, midCol, tip, tipCol, p1B, midCol);
                    AddTriColored(verts, tris, cols, p1B, midCol, tip, tipCol, p1L, midCol);
                }

                return BuildColoredMesh("RomanCrest", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetHairCap(bool spiky = false)
        {
            return GetOrCreate(spiky ? "SpikyHairCap_v2" : "SmoothHairCap_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(0.06f, 0.175f, 0.195f, -0.014f),
                    new LoftRing(0.16f, 0.176f, 0.194f, -0.014f),
                    new LoftRing(0.26f, 0.140f, 0.158f, -0.014f),
                    new LoftRing(0.32f, 0.070f, 0.086f, -0.016f)
                };
                return BuildSmoothLoftedMesh("HairCap", rings, spiky ? 12 : 14, true, true, 0f,
                    spiky ? (r, f) => (r >= 2 && Mathf.RoundToInt(f * 12) % 2 == 0) ? 1.24f : 1.0f : null,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 0 ? 0.80f : (r >= 2 ? 1.08f : 0.96f), 0.10f));
            });
        }

        public static Mesh GetBraidedPigtail()
        {
            return GetOrCreate("BraidedPigtail_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.28f, 0.022f, 0.022f, -0.04f),
                    new LoftRing(-0.20f, 0.060f, 0.060f, -0.03f),
                    new LoftRing(-0.11f, 0.072f, 0.072f, -0.02f),
                    new LoftRing(-0.02f, 0.058f, 0.058f,  0.00f),
                    new LoftRing( 0.03f, 0.044f, 0.044f,  0.00f)
                };
                return BuildSmoothLoftedMesh("BraidedPigtail", rings, 10, true, true, 0f,
                    (r, f) => 1f + 0.08f * Mathf.Sin(r * 2.4f + f * Mathf.PI * 4f),
                    (r, f, p) => ArenaPalette.ShadeTint(r == 0 ? 0.82f : 1.02f, 0.12f));
            });
        }

        public static Mesh GetCurvedHorn()
        {
            return GetOrCreate("CurvedHorn_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(0.00f, 0.046f, 0.046f, 0f, 0.00f),
                    new LoftRing(0.07f, 0.038f, 0.038f, 0f, 0.02f),
                    new LoftRing(0.13f, 0.024f, 0.024f, 0f, 0.06f),
                    new LoftRing(0.18f, 0.006f, 0.006f, 0f, 0.10f)
                };
                return BuildSmoothLoftedMesh("CurvedHorn", rings, 10, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(Mathf.Lerp(0.76f, 1.12f, r / 3f), 0.14f));
            });
        }

        public static Mesh GetLaurelCrown()
        {
            return GetOrCreate("LaurelCrown_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.02f, 0.184f, 0.200f),
                    new LoftRing( 0.025f, 0.192f, 0.208f),
                    new LoftRing( 0.045f, 0.172f, 0.188f)
                };
                return BuildSmoothLoftedMesh("LaurelCrown", rings, 16, true, true, 0f,
                    (r, f) => r == 1 && (Mathf.RoundToInt(f * 16) % 2 == 0) ? 1.12f : 1f,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 1 ? 1.12f : 0.90f, 0.04f));
            });
        }

        public static Mesh GetDesertTurban()
        {
            return GetOrCreate("DesertTurban_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(0.09f, 0.192f, 0.212f, -0.01f),
                    new LoftRing(0.16f, 0.226f, 0.246f, -0.01f),
                    new LoftRing(0.24f, 0.208f, 0.226f, -0.01f),
                    new LoftRing(0.32f, 0.138f, 0.152f, -0.015f),
                    new LoftRing(0.37f, 0.058f, 0.068f, -0.015f)
                };
                return BuildSmoothLoftedMesh("DesertTurban", rings, 14, true, true, 0f,
                    (r, f) => 1f + 0.035f * Mathf.Sin(f * Mathf.PI * 6f + r * 1.4f),
                    (r, f, p) => ArenaPalette.ShadeTint(r == 1 || r == 2 ? 1.04f : 0.90f, 0.12f));
            });
        }

        public static Mesh GetSculptedBeard(bool forked)
        {
            return GetOrCreate(forked ? "ForkedBeard_v2" : "FullBeard_v2", () =>
            {
                if (!forked)
                {
                    var rings = new[]
                    {
                        new LoftRing(-0.22f, 0.052f, 0.052f,  0.01f),
                        new LoftRing(-0.14f, 0.104f, 0.088f,  0.01f),
                        new LoftRing(-0.05f, 0.132f, 0.098f,  0.00f),
                        new LoftRing( 0.02f, 0.120f, 0.080f, -0.01f)
                    };
                    return BuildSmoothLoftedMesh("FullBeard", rings, 12, true, true, 0f, null,
                        (r, f, p) => ArenaPalette.ShadeTint(Mathf.Lerp(0.80f, 1.04f, r / 3f), 0.14f));
                }
                else
                {
                    var rings = new[]
                    {
                        new LoftRing(-0.22f, 0.095f, 0.068f,  0.015f),
                        new LoftRing(-0.14f, 0.122f, 0.088f,  0.010f),
                        new LoftRing(-0.05f, 0.136f, 0.100f,  0.002f),
                        new LoftRing( 0.02f, 0.124f, 0.084f, -0.010f)
                    };
                    return BuildSmoothLoftedMesh("ForkedBeard", rings, 12, true, true, 0f,
                        (r, f) => r <= 1 ? Mathf.Lerp(1.14f, 0.34f, Mathf.Abs(Mathf.Sin(f * Mathf.PI * 2f))) : 1.0f,
                        (r, f, p) => ArenaPalette.ShadeTint(Mathf.Lerp(0.80f, 1.04f, r / 3f), 0.14f));
                }
            });
        }

        public static Mesh GetScarfTail()
        {
            return GetOrCreate("ScarfTail_v3", () =>
            {
                // Twin subdivided flowing cloth ribbons (left + right tails) for authentic breeze & sprint flutter!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                for (int side = 0; side < 2; side++)
                {
                    float sign = side == 0 ? -1f : 1f;
                    float length = side == 0 ? 0.34f : 0.28f;
                    float baseHalfW = side == 0 ? 0.044f : 0.040f;
                    const int rows = 5;
                    var fL = new Vector3[rows + 1];
                    var fR = new Vector3[rows + 1];
                    var bL = new Vector3[rows + 1];
                    var bR = new Vector3[rows + 1];
                    var rc = new Color[rows + 1];

                    for (int r = 0; r <= rows; r++)
                    {
                        float t = (float)r / rows;
                        float cx = sign * Mathf.Lerp(0.035f, 0.085f, t);
                        float y = -t * length;
                        float z = -0.015f - t * (side == 0 ? 0.065f : 0.085f);
                        float hw = baseHalfW * Mathf.Lerp(1.0f, 0.72f, t);
                        fL[r] = new Vector3(cx - hw, y, z + 0.012f);
                        fR[r] = new Vector3(cx + hw, y, z + 0.012f);
                        bL[r] = new Vector3(cx - hw, y, z - 0.012f);
                        bR[r] = new Vector3(cx + hw, y, z - 0.012f);
                        rc[r] = ArenaPalette.ShadeTint(Mathf.Lerp(0.86f, 1.06f, t), side == 0 ? 0.08f : 0.14f);
                    }

                    for (int r = 0; r < rows; r++)
                    {
                        AddQuadColored(verts, tris, cols, bL[r], rc[r], bR[r], rc[r], bR[r + 1], rc[r + 1], bL[r + 1], rc[r + 1]);
                        AddQuadColored(verts, tris, cols, fR[r], rc[r], fL[r], rc[r], fL[r + 1], rc[r + 1], fR[r + 1], rc[r + 1]);
                    }
                }
                return BuildColoredMesh("ScarfTail", verts, tris, cols, flatSplit: false);
            });
        }

        // ==================== HAND-PAINTED FORGED WEAPONS (EXACT LOCAL CUTTING AXES!) ====================

        public static Mesh GetGladiusBlade()
        {
            return GetOrCreate("GladiusBlade_v2", () =>
            {
                // Beveled 4-sided diamond sword blade from y = 0.14 to y = 0.99; sharp edges strictly along ±X_local!
                var rings = new[]
                {
                    new LoftRing(0.14f, 0.058f, 0.022f),
                    new LoftRing(0.68f, 0.052f, 0.019f),
                    new LoftRing(0.85f, 0.062f, 0.020f),
                    new LoftRing(0.99f, 0.004f, 0.004f)
                };
                return BuildSmoothLoftedMesh("GladiusBlade", rings, 4, true, true, 0f, null,
                    (r, f, p) =>
                    {
                        // Cutting edges at cos(ang)=±1 (s=0,2 -> bright silver 1.18); fuller spine at sin(ang)=±1 (s=1,3 -> forged darker 0.64)
                        float edgeFactor = Mathf.Abs(Mathf.Cos(f * Mathf.PI * 2f));
                        return ArenaPalette.ShadeTint(Mathf.Lerp(0.64f, 1.18f, edgeFactor), -0.05f);
                    });
            });
        }

        public static Mesh GetCurvedScutumShield()
        {
            return GetOrCreate("CurvedScutumShield_v2", () =>
            {
                // Smooth cylindrical arc Roman Scutum shield with painted edge bevel shading
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                const int segs = 12;
                float halfW = 0.34f;
                float halfH = 0.44f;
                float radiusCurve = 0.65f;
                float thick = 0.048f;

                var front = new Vector3[segs + 1, 2];
                var back = new Vector3[segs + 1, 2];
                var colF = new Color[segs + 1];
                var colB = ArenaPalette.ShadeTint(0.76f, 0.12f);

                for (int i = 0; i <= segs; i++)
                {
                    float frac = ((float)i / segs - 0.5f) * 2f;
                    float ang = frac * 0.54f;
                    float x = Mathf.Sin(ang) * radiusCurve * (halfW / 0.34f);
                    float zFront = 0.14f + (Mathf.Cos(ang) - 1f) * 0.25f;
                    float yScale = 1f - Mathf.Abs(frac) * 0.08f;
                    front[i, 0] = new Vector3(x, -halfH * yScale, zFront);
                    front[i, 1] = new Vector3(x,  halfH * yScale, zFront);
                    back[i, 0]  = new Vector3(x, -halfH * yScale, zFront - thick);
                    back[i, 1]  = new Vector3(x,  halfH * yScale, zFront - thick);
                    colF[i] = ArenaPalette.ShadeTint(Mathf.Lerp(1.06f, 0.86f, Mathf.Abs(frac)), 0.06f);
                }

                for (int i = 0; i < segs; i++)
                {
                    AddQuadColored(verts, tris, cols, front[i, 0], colF[i], front[i, 1], colF[i], front[i + 1, 1], colF[i + 1], front[i + 1, 0], colF[i + 1]);
                    AddQuadColored(verts, tris, cols, back[i + 1, 0], colB, back[i + 1, 1], colB, back[i, 1], colB, back[i, 0], colB);
                    AddQuadColored(verts, tris, cols, back[i, 1], colB, front[i, 1], colF[i], front[i + 1, 1], colF[i + 1], back[i + 1, 1], colB);
                    AddQuadColored(verts, tris, cols, front[i, 0], colF[i], back[i, 0], colB, back[i + 1, 0], colB, front[i + 1, 0], colF[i + 1]);
                }
                AddQuadColored(verts, tris, cols, back[0, 0], colB, front[0, 0], colF[0], front[0, 1], colF[0], back[0, 1], colB);
                AddQuadColored(verts, tris, cols, front[segs, 0], colF[segs], back[segs, 0], colB, back[segs, 1], colB, front[segs, 1], colF[segs]);
                return BuildColoredMesh("CurvedScutumShield", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetDomedBuckler()
        {
            return GetOrCreate("DomedBuckler_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.02f, 0.23f, 0.23f),
                    new LoftRing( 0.03f, 0.25f, 0.25f),
                    new LoftRing( 0.08f, 0.14f, 0.14f),
                    new LoftRing( 0.11f, 0.05f, 0.05f)
                };
                return BuildSmoothLoftedMesh("DomedBuckler", rings, 16, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 1 ? 1.10f : (r == 0 ? 0.80f : 0.98f), 0.05f));
            });
        }

        public static Mesh GetWarHammerHead()
        {
            return GetOrCreate("WarHammerHead_v2", () =>
            {
                // Beveled forged iron warhammer head; striking faces strictly at y=±0.35 (which becomes ±Z_local after (90,0,0) mount!)
                var rings = new[]
                {
                    new LoftRing(-0.35f, 0.17f, 0.17f),
                    new LoftRing(-0.27f, 0.235f, 0.235f),
                    new LoftRing(-0.14f, 0.205f, 0.205f),
                    new LoftRing( 0.00f, 0.220f, 0.220f),
                    new LoftRing( 0.14f, 0.205f, 0.205f),
                    new LoftRing( 0.27f, 0.235f, 0.235f),
                    new LoftRing( 0.35f, 0.17f, 0.17f)
                };
                return BuildSmoothLoftedMesh("WarHammerHead", rings, 12, true, true, 0f, null,
                    (r, f, p) =>
                    {
                        // Gleaming battered steel striking rims at ends, darker forged iron center!
                        float shade = (r == 0 || r == 6) ? 1.16f : ((r == 1 || r == 5) ? 1.04f : 0.62f);
                        return ArenaPalette.ShadeTint(shade, -0.04f);
                    });
            });
        }

        public static Mesh GetDoubleAxeHead()
        {
            return GetOrCreate("DoubleAxeHead_v2", () =>
            {
                // Reference-accurate forged dark-iron & gleaming silver double-headed battle axe!
                // Sharp crescent cutting edges strictly along ±X_local!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                Color socketDark = ArenaPalette.ShadeTint(0.46f, -0.03f);
                Color cheekDark  = ArenaPalette.ShadeTint(0.58f, -0.04f);
                Color bevelMid   = ArenaPalette.ShadeTint(0.92f, -0.04f);
                Color edgeBright = ArenaPalette.ShadeTint(1.22f, -0.06f);

                // Central forged dark-iron eye collar around haft
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.01f, 0f), new Vector3(0.14f, 0.27f, 0.105f), socketDark);

                // Curved twin crescent axe blades (4 vertical segments along each curved crescent!)
                foreach (float sign in new[] { -1f, 1f })
                {
                    // 5 profile stations from bottom horn to top horn: inner cheek -> bevel shoulder -> gleaming razor edge
                    float[] yIn  = { -0.10f, -0.055f, 0.00f,  0.065f, 0.12f };
                    float[] yMid = { -0.22f, -0.125f, 0.00f,  0.135f, 0.24f };
                    float[] yOut = { -0.28f, -0.155f, 0.00f,  0.165f, 0.30f };
                    float[] xMid = {  0.29f,  0.320f, 0.34f,  0.320f, 0.29f };
                    float[] xOut = {  0.38f,  0.425f, 0.44f,  0.425f, 0.38f };
                    float[] zIn  = {  0.036f, 0.044f, 0.046f, 0.044f, 0.036f };
                    float[] zMid = {  0.018f, 0.022f, 0.024f, 0.022f, 0.018f };

                    var inF = new Vector3[5];
                    var inB = new Vector3[5];
                    var mdF = new Vector3[5];
                    var mdB = new Vector3[5];
                    var ed  = new Vector3[5];

                    for (int i = 0; i < 5; i++)
                    {
                        inF[i] = new Vector3(sign * 0.068f, yIn[i],   zIn[i]);
                        inB[i] = new Vector3(sign * 0.068f, yIn[i],  -zIn[i]);
                        mdF[i] = new Vector3(sign * xMid[i], yMid[i], zMid[i]);
                        mdB[i] = new Vector3(sign * xMid[i], yMid[i],-zMid[i]);
                        ed[i]  = new Vector3(sign * xOut[i], yOut[i], 0f);
                    }

                    for (int i = 0; i < 4; i++)
                    {
                        if (sign > 0f)
                        {
                            // Front face (+Z)
                            AddQuadColored(verts, tris, cols, inF[i], cheekDark, inF[i + 1], cheekDark, mdF[i + 1], bevelMid, mdF[i], bevelMid);
                            AddQuadColored(verts, tris, cols, mdF[i], bevelMid, mdF[i + 1], bevelMid, ed[i + 1], edgeBright, ed[i], edgeBright);
                            // Back face (-Z)
                            AddQuadColored(verts, tris, cols, inB[i + 1], cheekDark, inB[i], cheekDark, mdB[i], bevelMid, mdB[i + 1], bevelMid);
                            AddQuadColored(verts, tris, cols, mdB[i + 1], bevelMid, mdB[i], bevelMid, ed[i], edgeBright, ed[i + 1], edgeBright);
                        }
                        else
                        {
                            AddQuadColored(verts, tris, cols, inF[i + 1], cheekDark, inF[i], cheekDark, mdF[i], bevelMid, mdF[i + 1], bevelMid);
                            AddQuadColored(verts, tris, cols, mdF[i + 1], bevelMid, mdF[i], bevelMid, ed[i], edgeBright, ed[i + 1], edgeBright);
                            AddQuadColored(verts, tris, cols, inB[i], cheekDark, inB[i + 1], cheekDark, mdB[i + 1], bevelMid, mdB[i], bevelMid);
                            AddQuadColored(verts, tris, cols, mdB[i], bevelMid, mdB[i + 1], bevelMid, ed[i + 1], edgeBright, ed[i], edgeBright);
                        }
                    }

                    // Close top & bottom scalloped blade ridges cleanly
                    if (sign > 0f)
                    {
                        AddQuadColored(verts, tris, cols, inB[4], socketDark, inF[4], socketDark, mdF[4], bevelMid, mdB[4], bevelMid);
                        AddTriColored(verts, tris, cols, mdB[4], bevelMid, mdF[4], bevelMid, ed[4], edgeBright);
                        AddQuadColored(verts, tris, cols, inF[0], socketDark, inB[0], socketDark, mdB[0], bevelMid, mdF[0], bevelMid);
                        AddTriColored(verts, tris, cols, mdF[0], bevelMid, mdB[0], bevelMid, ed[0], edgeBright);
                    }
                    else
                    {
                        AddQuadColored(verts, tris, cols, inF[4], socketDark, inB[4], socketDark, mdB[4], bevelMid, mdF[4], bevelMid);
                        AddTriColored(verts, tris, cols, mdF[4], bevelMid, mdB[4], bevelMid, ed[4], edgeBright);
                        AddQuadColored(verts, tris, cols, inB[0], socketDark, inF[0], socketDark, mdF[0], bevelMid, mdB[0], bevelMid);
                        AddTriColored(verts, tris, cols, mdB[0], bevelMid, mdF[0], bevelMid, ed[0], edgeBright);
                    }
                }

                return BuildColoredMesh("DoubleAxeHead", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetCurvedScimitarBlade()
        {
            return GetOrCreate("CurvedScimitarBlade_v2", () =>
            {
                // Single-edged curved desert sabre; sharp outer belly strictly along +Z_local!
                var rings = new[]
                {
                    new LoftRing(0.13f, 0.022f, 0.056f, 0.00f),
                    new LoftRing(0.36f, 0.020f, 0.062f, 0.02f),
                    new LoftRing(0.60f, 0.018f, 0.070f, 0.07f),
                    new LoftRing(0.84f, 0.014f, 0.064f, 0.16f),
                    new LoftRing(1.04f, 0.004f, 0.012f, 0.27f)
                };
                return BuildSmoothLoftedMesh("CurvedScimitarBlade", rings, 4, true, true, 0f, null,
                    (r, f, p) =>
                    {
                        // +Z_local is sin(ang) = +1 (gleaming sharpened edge), -Z_local is dark forged spine!
                        float sin = Mathf.Sin(f * Mathf.PI * 2f);
                        return ArenaPalette.ShadeTint(Mathf.Lerp(0.58f, 1.20f, sin * 0.5f + 0.5f), -0.05f);
                    });
            });
        }

        public static Mesh GetFacetedOrb()
        {
            return GetOrCreate("FacetedOrb_v2", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.50f, 0.08f, 0.08f),
                    new LoftRing(-0.34f, 0.38f, 0.38f),
                    new LoftRing(-0.14f, 0.49f, 0.49f),
                    new LoftRing( 0.14f, 0.49f, 0.49f),
                    new LoftRing( 0.34f, 0.38f, 0.38f),
                    new LoftRing( 0.50f, 0.08f, 0.08f)
                };
                return BuildSmoothLoftedMesh("FacetedOrb", rings, 12, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(Mathf.Lerp(0.86f, 1.08f, r / 5f), 0.04f));
            });
        }

        public static Mesh GetFacetedShaft(int sides = 6)
        {
            int smoothSides = sides <= 4 ? sides : Mathf.Max(sides, 10);
            return GetOrCreate($"FacetedShaft_v2_{smoothSides}", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.50f, 0.48f, 0.48f),
                    new LoftRing( 0.00f, 0.52f, 0.52f),
                    new LoftRing( 0.50f, 0.48f, 0.48f)
                };
                return BuildSmoothLoftedMesh($"Shaft_{smoothSides}", rings, smoothSides, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 1 ? 1.04f : 0.88f, 0.08f));
            });
        }

        // ==================== ENVIRONMENT LOW-POLY PROPS ====================

        public static Mesh GetFlutedColumn()
        {
            return GetOrCreate("FlutedColumn", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.50f, 0.68f, 0.68f), // Base plinth
                    new LoftRing(-0.42f, 0.58f, 0.58f),
                    new LoftRing(-0.36f, 0.48f, 0.48f), // Shaft lower
                    new LoftRing( 0.36f, 0.41f, 0.41f), // Subtle Doric taper
                    new LoftRing( 0.43f, 0.58f, 0.58f), // Capital flare
                    new LoftRing( 0.50f, 0.66f, 0.66f)  // Abacus top
                };
                return BuildLoftedMesh("FlutedColumn", rings, 10, true, true, 0f,
                    (r, f) => (r == 2 || r == 3) && (Mathf.RoundToInt(f * 10) % 2 == 0) ? 1.07f : 1f);
            });
        }

        public static Mesh GetWoodenBarrel()
        {
            return GetOrCreate("WoodenBarrel_v2", () =>
            {
                // Sculpted 16-sided oak-stave Roman supply barrel with carved vertical stave grooves & recessed top/bottom lids
                var rings = new[]
                {
                    new LoftRing(-0.50f, 0.37f, 0.37f),
                    new LoftRing(-0.46f, 0.41f, 0.41f),
                    new LoftRing(-0.26f, 0.49f, 0.49f),
                    new LoftRing( 0.00f, 0.53f, 0.53f),
                    new LoftRing( 0.26f, 0.49f, 0.49f),
                    new LoftRing( 0.46f, 0.41f, 0.41f),
                    new LoftRing( 0.50f, 0.37f, 0.37f)
                };
                return BuildSmoothLoftedMesh("WoodenBarrel", rings, 16, true, true, 0f,
                    (r, f) =>
                    {
                        // Subtle vertical oak stave flutes around circumference
                        float stave = Mathf.Abs(Mathf.Sin(f * Mathf.PI * 16f));
                        return (r >= 1 && r <= 5) ? (0.975f + 0.032f * stave) : 1f;
                    },
                    (r, f, p) =>
                    {
                        float stave = Mathf.Abs(Mathf.Sin(f * Mathf.PI * 16f));
                        float vertical = (r == 0 || r == 6) ? 0.78f : (r == 3 ? 1.06f : 0.94f);
                        float shade = vertical * (0.86f + 0.16f * stave);
                        return ArenaPalette.ShadeTint(shade, 0.14f);
                    });
            });
        }

        public static Mesh GetBarrelIronHoops()
        {
            return GetOrCreate("BarrelIronHoops_v2", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                float[] ys = { -0.34f, -0.14f, 0.14f, 0.34f };
                float[] rads = { 0.475f, 0.525f, 0.525f, 0.475f };
                for (int b = 0; b < ys.Length; b++)
                {
                    float y = ys[b];
                    float rad = rads[b];
                    var rings = new[]
                    {
                        new LoftRing(y - 0.028f, rad - 0.006f, rad - 0.006f),
                        new LoftRing(y - 0.012f, rad + 0.012f, rad + 0.012f),
                        new LoftRing(y + 0.012f, rad + 0.012f, rad + 0.012f),
                        new LoftRing(y + 0.028f, rad - 0.006f, rad - 0.006f)
                    };
                    Mesh hm = BuildSmoothLoftedMesh("hoop", rings, 16, false, false, 0f, null,
                        (r, f, p) => ArenaPalette.ShadeTint((r == 1 || r == 2) ? 1.08f : 0.72f, -0.04f));
                    int vBase = verts.Count;
                    verts.AddRange(hm.vertices);
                    cols.AddRange(hm.colors);
                    foreach (int t in hm.triangles) tris.Add(vBase + t);
                }
                return BuildColoredMesh("BarrelIronHoops", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetSpectatorTorso()
        {
            return GetOrCreate("SpectatorTorso_v2", () =>
            {
                // Sculpted seated Roman citizen draped toga/tunic torso with shoulder folds
                var rings = new[]
                {
                    new LoftRing(-0.28f, 0.22f, 0.18f),
                    new LoftRing(-0.10f, 0.21f, 0.17f),
                    new LoftRing( 0.10f, 0.24f, 0.18f),
                    new LoftRing( 0.24f, 0.25f, 0.16f),
                    new LoftRing( 0.32f, 0.14f, 0.12f),
                    new LoftRing( 0.37f, 0.09f, 0.09f)
                };
                return BuildSmoothLoftedMesh("SpectatorTorso", rings, 12, true, true, 0f,
                    (r, f) => 1f + 0.04f * Mathf.Sin(f * Mathf.PI * 6f + r * 0.8f),
                    (r, f, p) => ArenaPalette.ShadeTint(r == 0 ? 0.82f : (r >= 3 ? 1.06f : 0.96f), 0.10f));
            });
        }

        public static Mesh GetSpectatorArm()
        {
            return GetOrCreate("SpectatorArm_v2", () =>
            {
                // Pivoted at shoulder (0,0,0), extends down/forward for cheering arm pumps
                var rings = new[]
                {
                    new LoftRing(-0.34f, 0.045f, 0.048f, 0.04f),
                    new LoftRing(-0.20f, 0.056f, 0.058f, 0.02f),
                    new LoftRing(-0.06f, 0.068f, 0.068f, 0.00f),
                    new LoftRing( 0.04f, 0.062f, 0.062f, 0.00f)
                };
                return BuildSmoothLoftedMesh("SpectatorArm", rings, 8, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 0 ? 0.96f : 1.02f, 0.14f));
            });
        }

        public static Mesh GetSwallowtailBanner()
        {
            return GetOrCreate("SwallowtailBanner_v2", () =>
            {
                // Draped Roman banner with angled swallowtail V-cut hem (pivoted at top bar y=0, hangs to y=-2.35)
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                Color topC = ArenaPalette.ShadeTint(1.06f, 0.06f);
                Color midC = ArenaPalette.ShadeTint(0.95f, 0.10f);
                Color botC = ArenaPalette.ShadeTint(0.84f, 0.14f);

                Vector3 tL = new Vector3(-0.62f, 0.00f, 0f);
                Vector3 tM = new Vector3( 0.00f, 0.00f, 0.04f);
                Vector3 tR = new Vector3( 0.62f, 0.00f, 0f);
                Vector3 mL = new Vector3(-0.60f, -1.65f, 0.03f);
                Vector3 mM = new Vector3( 0.00f, -1.65f, 0.07f);
                Vector3 mR = new Vector3( 0.60f, -1.65f, 0.03f);
                Vector3 bL = new Vector3(-0.58f, -2.35f, 0.02f);
                Vector3 bM = new Vector3( 0.00f, -1.92f, 0.05f); // Swallowtail V-notch!
                Vector3 bR = new Vector3( 0.58f, -2.35f, 0.02f);
                Vector3 bk = new Vector3(0f, 0f, -0.04f);

                // Front faces
                AddQuadColored(verts, tris, cols, tL, topC, tM, topC, mM, midC, mL, midC);
                AddQuadColored(verts, tris, cols, tM, topC, tR, topC, mR, midC, mM, midC);
                AddTriColored(verts, tris, cols, mL, midC, mM, midC, bL, botC);
                AddTriColored(verts, tris, cols, mM, midC, bM, botC, bL, botC);
                AddTriColored(verts, tris, cols, mM, midC, mR, midC, bR, botC);
                AddTriColored(verts, tris, cols, mM, midC, bR, botC, bM, botC);
                // Back faces
                AddQuadColored(verts, tris, cols, tM + bk, topC, tL + bk, topC, mL + bk, midC, mM + bk, midC);
                AddQuadColored(verts, tris, cols, tR + bk, topC, tM + bk, topC, mM + bk, midC, mR + bk, midC);
                AddTriColored(verts, tris, cols, mM + bk, midC, mL + bk, midC, bL + bk, botC);
                AddTriColored(verts, tris, cols, bM + bk, botC, mM + bk, midC, bL + bk, botC);
                AddTriColored(verts, tris, cols, mR + bk, midC, mM + bk, midC, bR + bk, botC);
                AddTriColored(verts, tris, cols, bR + bk, botC, mM + bk, midC, bM + bk, botC);

                return BuildColoredMesh("SwallowtailBanner", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetRomanArchAlcove()
        {
            return GetOrCreate("RomanArchAlcove_v2", () =>
            {
                // Sculpted stone arch surround with side piers & curved voussoir arch head (width 2.4, height 3.0)
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();
                Color pierC = ArenaPalette.ShadeTint(0.96f, 0.08f);
                Color keyC  = ArenaPalette.ShadeTint(1.08f, 0.04f);

                // Left & Right carved piers
                AddBoxColored(verts, tris, cols, new Vector3(-1.05f, 1.05f, 0f), new Vector3(0.36f, 2.10f, 0.42f), pierC);
                AddBoxColored(verts, tris, cols, new Vector3( 1.05f, 1.05f, 0f), new Vector3(0.36f, 2.10f, 0.42f), pierC);
                // Curved arch segments across top
                const int segs = 7;
                for (int i = 0; i < segs; i++)
                {
                    float frac = ((float)i + 0.5f) / segs;
                    float ang = Mathf.Lerp(Mathf.PI, 0f, frac);
                    float x = Mathf.Cos(ang) * 1.02f;
                    float y = 2.02f + Mathf.Sin(ang) * 0.92f;
                    float rotZ = (ang - Mathf.PI * 0.5f) * Mathf.Rad2Deg;
                    bool isKey = i == segs / 2;
                    AddBoxColored(verts, tris, cols, new Vector3(x, y, isKey ? 0.04f : 0f),
                        new Vector3(isKey ? 0.44f : 0.48f, isKey ? 0.46f : 0.34f, isKey ? 0.50f : 0.42f),
                        isKey ? keyC : pierC, 0f, rotZ);
                }
                return BuildColoredMesh("RomanArchAlcove", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetCrystalFlame()
        {
            return GetOrCreate("CrystalFlame", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cRings = new[]
                {
                    new LoftRing(-0.30f, 0.25f, 0.25f),
                    new LoftRing( 0.00f, 0.42f, 0.42f),
                    new LoftRing( 0.58f, 0.06f, 0.06f)
                };
                Mesh m1 = BuildLoftedMesh("f1", cRings, 5, true, true);
                verts.AddRange(m1.vertices);
                foreach (int t in m1.triangles) tris.Add(t);
                return BuildFlatMesh("CrystalFlame", verts, tris);
            });
        }

        public static Mesh GetLowPolyRock(int variant)
        {
            return GetOrCreate($"LowPolyRock_{variant}", () =>
            {
                float seed = variant * 1.73f + 0.5f;
                var rings = new[]
                {
                    new LoftRing(-0.25f, 0.52f, 0.46f),
                    new LoftRing( 0.06f, 0.58f, 0.50f, 0.04f, -0.03f),
                    new LoftRing( 0.34f, 0.38f, 0.34f, 0.06f,  0.04f),
                    new LoftRing( 0.52f, 0.14f, 0.12f, 0.02f,  0.02f)
                };
                return BuildLoftedMesh($"Rock_{variant}", rings, 7, true, true, seed * 0.4f,
                    (r, f) => 0.85f + 0.30f * Mathf.PerlinNoise(f * 3.1f + seed, r * 1.7f + seed));
            });
        }

        /// <summary>
        /// Faceted, needle-sharp 4-sided fluted forged-steel spear spike for arena floor traps.
        /// </summary>
        public static Mesh GetSharpFloorSpike()
        {
            return GetOrCreate("SharpFloorSpike", () => BuildFourSidedSpearSpike("SharpFloorSpike", 0.00f, 0.075f, 0.14f, 0.068f, 1.05f, includeCollar: true));
        }

        /// <summary>
        /// Razor-sharp top tip sheath (top 0.24m) for blood-stained forged trap spear tips.
        /// </summary>
        public static Mesh GetSharpSpikeTip()
        {
            return GetOrCreate("SharpSpikeTip", () => BuildFourSidedSpearSpike("SharpSpikeTip", 0.82f, 0.021f, 0.82f, 0.021f, 1.06f, includeCollar: false));
        }

        private static Mesh BuildFourSidedSpearSpike(
            string name, float baseY, float baseRadius, float collarY, float collarRadius, float apexY, bool includeCollar)
        {
            var verts = new List<Vector3>(16);
            var tris = new List<int>(48);

            // Diamond/square cross-section rotated 45 deg so sharp ridges catch grazing arena light
            Vector3[] basePts = new Vector3[4];
            Vector3[] colPts = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                basePts[i] = new Vector3(c * baseRadius, baseY, s * baseRadius);
                colPts[i] = new Vector3(c * collarRadius, collarY, s * collarRadius);
            }

            Vector3 apex = new Vector3(0f, apexY, 0f);
            verts.AddRange(basePts);     // 0..3
            if (includeCollar)
                verts.AddRange(colPts);  // 4..7
            int apexIdx = verts.Count;
            verts.Add(apex);

            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                if (includeCollar)
                {
                    int b0 = i;
                    int b1 = next;
                    int c0 = 4 + i;
                    int c1 = 4 + next;

                    // Lower forged collar quad (outward CCW/CW in Unity LH: Cross(e1, e2) points out)
                    tris.Add(b0); tris.Add(c0); tris.Add(b1);
                    tris.Add(c0); tris.Add(c1); tris.Add(b1);

                    // Upper razor-tapered spear blade face to needle apex
                    tris.Add(c0); tris.Add(apexIdx); tris.Add(c1);
                }
                else
                {
                    tris.Add(i); tris.Add(apexIdx); tris.Add(next);
                }
            }

            return BuildFlatMesh(name, verts, tris);
        }

        // ==================== SAMURAI KENJI & TRAPPER RONAN PROCEDURAL MESHES ====================

        public static Mesh GetSamuraiKabuto()
        {
            return GetOrCreate("SamuraiKabuto_v1", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                // Sleek ridged lacquer dome (machi raised cleanly above eyes y=0.132)
                var domeRings = new[]
                {
                    new LoftRing(0.132f, 0.178f, 0.198f, -0.014f),
                    new LoftRing(0.190f, 0.180f, 0.200f, -0.012f),
                    new LoftRing(0.252f, 0.150f, 0.168f, -0.012f),
                    new LoftRing(0.305f, 0.095f, 0.108f, -0.014f),
                    new LoftRing(0.334f, 0.036f, 0.042f, -0.016f)
                };
                Mesh dMesh = BuildSmoothLoftedMesh("tmpKabutoDome", domeRings, 16, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 0 ? 1.12f : (r >= 3 ? 1.16f : 0.88f), -0.03f));
                verts.AddRange(dMesh.vertices);
                cols.AddRange(dMesh.colors);
                foreach (int t in dMesh.triangles) tris.Add(t);

                Color plateDark = ArenaPalette.ShadeTint(0.72f, -0.03f);
                Color plateMid  = ArenaPalette.ShadeTint(0.95f, -0.02f);
                Color visorCol  = ArenaPalette.ShadeTint(1.12f, -0.02f);

                // Front mabizashi visor peaking cleanly above eyebrows
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.134f, 0.202f), new Vector3(0.235f, 0.026f, 0.072f), visorCol, 18f, 0f, 0f);

                // 3 stepped flared shikoro neck-guard lames wrapping sides & back
                for (int tier = 0; tier < 3; tier++)
                {
                    float y = 0.115f - tier * 0.048f;
                    float spread = 1.0f + tier * 0.09f;
                    Color tc = tier == 2 ? plateDark : plateMid;
                    AddBoxColored(verts, tris, cols, new Vector3(0f, y, -0.190f * spread), new Vector3(0.32f * spread, 0.042f, 0.044f), tc, -22f, 0f, 0f);
                    AddBoxColored(verts, tris, cols, new Vector3(-0.175f * spread, y + 0.008f, -0.06f), new Vector3(0.044f, 0.044f, 0.22f * spread), tc, -8f, -20f, 16f);
                    AddBoxColored(verts, tris, cols, new Vector3( 0.175f * spread, y + 0.008f, -0.06f), new Vector3(0.044f, 0.044f, 0.22f * spread), tc, -8f,  20f, -16f);
                }

                return BuildColoredMesh("SamuraiKabuto", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetSamuraiKuwagata()
        {
            return GetOrCreate("SamuraiKuwagata_v1", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                Color baseGold = ArenaPalette.ShadeTint(0.96f, 0.04f);
                Color tipGold  = ArenaPalette.ShadeTint(1.22f, 0.02f);

                // Central maedate crest boss medallion
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.195f, 0.195f), new Vector3(0.068f, 0.068f, 0.032f), tipGold, -8f, 45f, 0f);

                // Twin sweeping golden V-crescent horns (3 tapered beveled segments each)
                foreach (float sign in new[] { -1f, 1f })
                {
                    AddBoxColored(verts, tris, cols, new Vector3(sign * 0.065f, 0.235f, 0.198f), new Vector3(0.032f, 0.115f, 0.018f), baseGold, -12f, -sign * 42f, 0f);
                    AddBoxColored(verts, tris, cols, new Vector3(sign * 0.135f, 0.315f, 0.205f), new Vector3(0.026f, 0.115f, 0.016f), tipGold, -10f, -sign * 26f, 0f);
                    AddBoxColored(verts, tris, cols, new Vector3(sign * 0.178f, 0.405f, 0.212f), new Vector3(0.014f, 0.105f, 0.012f), tipGold, -8f, -sign * 10f, 0f);
                }

                return BuildColoredMesh("SamuraiKuwagata", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetKatanaBlade()
        {
            return GetOrCreate("KatanaBlade_v1", () =>
            {
                // Graceful curved single-edged katana blade; cutting edge (+Z_local) gleams silver, spine (-Z_local) dark forged!
                var rings = new[]
                {
                    new LoftRing(0.145f, 0.013f, 0.034f,  0.000f),
                    new LoftRing(0.320f, 0.012f, 0.033f, -0.005f),
                    new LoftRing(0.520f, 0.011f, 0.031f, -0.016f),
                    new LoftRing(0.720f, 0.010f, 0.029f, -0.032f),
                    new LoftRing(0.920f, 0.009f, 0.026f, -0.052f),
                    new LoftRing(1.120f, 0.008f, 0.023f, -0.074f),
                    new LoftRing(1.260f, 0.006f, 0.017f, -0.088f),
                    new LoftRing(1.345f, 0.003f, 0.005f, -0.098f)
                };
                return BuildSmoothLoftedMesh("KatanaBlade", rings, 4, true, true, 0f, null,
                    (r, f, p) =>
                    {
                        float sin = Mathf.Sin(f * Mathf.PI * 2f); // +1 on +Z cutting edge, -1 on -Z mune spine
                        return ArenaPalette.ShadeTint(Mathf.Lerp(0.52f, 1.24f, sin * 0.5f + 0.5f), -0.05f);
                    });
            });
        }

        public static Mesh GetKatanaTsuba()
        {
            return GetOrCreate("KatanaTsuba_v1", () =>
            {
                var rings = new[]
                {
                    new LoftRing(-0.011f, 0.088f, 0.088f),
                    new LoftRing( 0.000f, 0.094f, 0.094f),
                    new LoftRing( 0.011f, 0.088f, 0.088f)
                };
                return BuildSmoothLoftedMesh("KatanaTsuba", rings, 16, true, true, 0f, null,
                    (r, f, p) => ArenaPalette.ShadeTint(r == 1 ? 1.18f : 0.88f, 0.04f));
            });
        }

        public static Mesh GetHunterHood()
        {
            return GetOrCreate("HunterHood_v1", () =>
            {
                var rings = new[]
                {
                    new LoftRing(0.055f, 0.195f, 0.215f, -0.028f),
                    new LoftRing(0.145f, 0.205f, 0.228f, -0.032f),
                    new LoftRing(0.245f, 0.175f, 0.205f, -0.042f),
                    new LoftRing(0.320f, 0.105f, 0.155f, -0.068f),
                    new LoftRing(0.352f, 0.036f, 0.068f, -0.140f)
                };
                return BuildSmoothLoftedMesh("HunterHood", rings, 16, true, true, 0f,
                    (r, f) =>
                    {
                        float sin = Mathf.Sin(f * Mathf.PI * 2f); // +1 front face, -1 back tail
                        if (r <= 1 && sin > 0.35f) return 0.78f; // Open face window for eyes/brows!
                        if (r >= 2 && sin < -0.45f) return 1.18f; // Peaked hood tail sweeping backward
                        return 1f;
                    },
                    (r, f, p) => ArenaPalette.ShadeTint(Mathf.Lerp(0.78f, 1.12f, r / 4f), 0.05f));
            });
        }

        public static Mesh GetHookSickleBlade()
        {
            return GetOrCreate("HookSickleBlade_v1", () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                Color socketDark = ArenaPalette.ShadeTint(0.50f, -0.03f);
                Color outerSpine = ArenaPalette.ShadeTint(0.62f, -0.04f);
                Color edgeBright = ArenaPalette.ShadeTint(1.22f, -0.06f);

                // Iron socket sleeve on top of ash-wood haft
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.50f, 0f), new Vector3(0.072f, 0.14f, 0.082f), socketDark);
                // Rear forged spike counterweight (-Z)
                AddBoxColored(verts, tris, cols, new Vector3(0f, 0.52f, -0.10f), new Vector3(0.026f, 0.032f, 0.16f), edgeBright, 10f, 0f, 0f);

                // Curved hooking sickle arc sweeping up then curling forward (+Z) and downward into a barbed tip!
                Vector3[] spinePts =
                {
                    new Vector3(0f, 0.56f, 0.03f),
                    new Vector3(0f, 0.74f, 0.10f),
                    new Vector3(0f, 0.90f, 0.24f),
                    new Vector3(0f, 0.91f, 0.39f),
                    new Vector3(0f, 0.76f, 0.43f),
                    new Vector3(0f, 0.62f, 0.32f)
                };
                Vector3[] edgePts =
                {
                    new Vector3(0f, 0.52f, 0.08f),
                    new Vector3(0f, 0.68f, 0.17f),
                    new Vector3(0f, 0.80f, 0.27f),
                    new Vector3(0f, 0.80f, 0.34f),
                    new Vector3(0f, 0.72f, 0.35f),
                    new Vector3(0f, 0.62f, 0.32f)
                };
                float[] halfThick = { 0.018f, 0.016f, 0.014f, 0.012f, 0.008f, 0.002f };

                for (int i = 0; i < spinePts.Length - 1; i++)
                {
                    Vector3 s0L = spinePts[i] + new Vector3(-halfThick[i], 0f, 0f);
                    Vector3 s0R = spinePts[i] + new Vector3( halfThick[i], 0f, 0f);
                    Vector3 s1L = spinePts[i + 1] + new Vector3(-halfThick[i + 1], 0f, 0f);
                    Vector3 s1R = spinePts[i + 1] + new Vector3( halfThick[i + 1], 0f, 0f);

                    Vector3 e0 = edgePts[i];
                    Vector3 e1 = edgePts[i + 1];

                    // Left & Right beveled faces
                    AddQuadColored(verts, tris, cols, s0L, outerSpine, s1L, outerSpine, e1, edgeBright, e0, edgeBright);
                    AddQuadColored(verts, tris, cols, e0, edgeBright, e1, edgeBright, s1R, outerSpine, s0R, outerSpine);
                    // Outer dark spine ridge
                    AddQuadColored(verts, tris, cols, s0R, outerSpine, s1R, outerSpine, s1L, outerSpine, s0L, outerSpine);
                }

                return BuildColoredMesh("HookSickleBlade", verts, tris, cols, flatSplit: false);
            });
        }

        public static Mesh GetBearTrapJaw()
        {
            return GetOrCreate("BearTrapJaw_v1", () =>
            {
                // Half-arch bear trap jaw in +X half-plane spanning Z = -0.38..+0.38; clone & rotate 180Y for opposite jaw!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                Color jawIron  = ArenaPalette.ShadeTint(0.58f, -0.02f);
                Color toothCol = ArenaPalette.ShadeTint(1.22f, -0.05f);

                const int segs = 8;
                float r = 0.38f;
                Vector3 prevCenter = Vector3.zero;
                for (int i = 0; i <= segs; i++)
                {
                    float frac = (float)i / segs;
                    float ang = Mathf.Lerp(-Mathf.PI * 0.48f, Mathf.PI * 0.48f, frac);
                    Vector3 pt = new Vector3(Mathf.Cos(ang) * r, 0.028f, Mathf.Sin(ang) * r);
                    if (i > 0)
                    {
                        Vector3 mid = (prevCenter + pt) * 0.5f;
                        float yaw = Mathf.Atan2(pt.x - prevCenter.x, pt.z - prevCenter.z) * Mathf.Rad2Deg;
                        float segLen = Vector3.Distance(prevCenter, pt) + 0.02f;
                        AddBoxColored(verts, tris, cols, mid, new Vector3(0.055f, 0.042f, segLen), jawIron, 0f, 0f, yaw);

                        // Sharp upward/inward serrated teeth on inner jaw segments
                        if (i >= 2 && i <= segs - 1)
                        {
                            Vector3 basePt = mid + new Vector3(0f, 0.015f, 0f);
                            Vector3 inDir = new Vector3(-mid.x, 0.55f, -mid.z).normalized;
                            Vector3 tip = basePt + inDir * 0.115f;
                            Vector3 tL = basePt + new Vector3(0f, 0f, -0.024f);
                            Vector3 tR = basePt + new Vector3(0f, 0f,  0.024f);
                            Vector3 tO = basePt + new Vector3(mid.x > 0 ? 0.024f : -0.024f, 0f, 0f);
                            AddTriColored(verts, tris, cols, tL, jawIron, tip, toothCol, tR, jawIron);
                            AddTriColored(verts, tris, cols, tR, jawIron, tip, toothCol, tO, jawIron);
                            AddTriColored(verts, tris, cols, tO, jawIron, tip, toothCol, tL, jawIron);
                        }
                    }
                    prevCenter = pt;
                }

                return BuildColoredMesh("BearTrapJaw", verts, tris, cols, flatSplit: false);
            });
        }

        // ==================== IRON-BANDED SPIKED WAR CLUB (REFERENCE PHOTO) ====================

        public static Mesh GetSpikedWarClubWood()
        {
            return GetOrCreate("SpikedWarClubWood_v1", () =>
            {
                // Tapered oak shaft gripping cleanly up to y=0.45 then swelling into a massive rounded hardwood club dome at y=1.30!
                var rings = new[]
                {
                    new LoftRing(-0.20f, 0.036f, 0.036f),
                    new LoftRing( 0.05f, 0.040f, 0.040f),
                    new LoftRing( 0.34f, 0.045f, 0.045f),
                    new LoftRing( 0.54f, 0.088f, 0.088f),
                    new LoftRing( 0.72f, 0.132f, 0.132f),
                    new LoftRing( 0.90f, 0.168f, 0.168f),
                    new LoftRing( 1.08f, 0.192f, 0.192f),
                    new LoftRing( 1.21f, 0.162f, 0.162f),
                    new LoftRing( 1.29f, 0.095f, 0.095f),
                    new LoftRing( 1.32f, 0.025f, 0.025f)
                };
                return BuildSmoothLoftedMesh("SpikedWarClubWood", rings, 14, true, true, 0f, null,
                    (r, f, p) =>
                    {
                        float grain = 0.94f + 0.08f * Mathf.Sin(f * Mathf.PI * 10f);
                        float crownWarm = r >= 5 ? 1.08f : 0.96f;
                        return ArenaPalette.ShadeTint(grain * crownWarm, r >= 5 ? 0.03f : 0.06f);
                    });
            });
        }

        public static Mesh GetSpikedWarClubIron()
        {
            return GetOrCreate("SpikedWarClubIron_v1", () =>
            {
                // Forged dark-iron cage straps, horizontal riveted hoops, conical spikes & base pommel cap!
                var verts = new List<Vector3>();
                var tris = new List<int>();
                var cols = new List<Color>();

                Color ironBand = ArenaPalette.ShadeTint(0.56f, -0.02f);
                Color spikeBase = ArenaPalette.ShadeTint(0.68f, -0.03f);
                Color spikeTip = ArenaPalette.ShadeTint(1.18f, -0.05f);

                // 3 thick horizontal forged iron hoops hugging the swelling club head
                (float y, float r, float halfH)[] hoops =
                {
                    (0.56f, 0.104f, 0.026f),
                    (0.84f, 0.164f, 0.028f),
                    (1.10f, 0.200f, 0.030f)
                };
                const int segs = 14;
                for (int h = 0; h < hoops.Length; h++)
                {
                    float yc = hoops[h].y;
                    float rad = hoops[h].r;
                    float hh = hoops[h].halfH;
                    float segLen = (2f * Mathf.PI * rad / segs) + 0.012f;
                    for (int s = 0; s < segs; s++)
                    {
                        float ang = (s + 0.5f) / segs * Mathf.PI * 2f;
                        Vector3 pos = new Vector3(Mathf.Sin(ang) * rad, yc, Mathf.Cos(ang) * rad);
                        float yaw = Mathf.Atan2(pos.x, pos.z) * Mathf.Rad2Deg;
                        AddBoxColored(verts, tris, cols, pos, new Vector3(segLen, hh * 2f, 0.028f), ironBand, 0f, 0f, yaw);
                    }
                }

                // 4 arched vertical iron cage straps wrapping from lower collar up & over the dome apex!
                float[] archY = { 0.54f, 0.72f, 0.90f, 1.08f, 1.22f, 1.31f, 1.335f };
                float[] archR = { 0.102f, 0.144f, 0.180f, 0.202f, 0.172f, 0.098f, 0.008f };
                for (int strap = 0; strap < 4; strap++)
                {
                    float a = strap * Mathf.PI * 0.5f;
                    float sa = Mathf.Sin(a);
                    float ca = Mathf.Cos(a);
                    for (int k = 0; k < archY.Length - 1; k++)
                    {
                        Vector3 p0 = new Vector3(sa * archR[k], archY[k], ca * archR[k]);
                        Vector3 p1 = new Vector3(sa * archR[k + 1], archY[k + 1], ca * archR[k + 1]);
                        Vector3 mid = (p0 + p1) * 0.5f;
                        Vector3 segDir = p1 - p0;
                        float len = segDir.magnitude + 0.014f;
                        Quaternion segRot = Quaternion.FromToRotation(Vector3.up, segDir.normalized);
                        Vector3 tangent = Vector3.Cross(segDir.normalized, new Vector3(sa, 0f, ca)).normalized;
                        if (tangent.sqrMagnitude < 0.01f) tangent = Vector3.right;

                        Vector3 hw = tangent * 0.022f;
                        Vector3 ht = new Vector3(sa * 0.012f, 0.012f, ca * 0.012f);
                        Vector3 up = segRot * Vector3.up * (len * 0.5f);

                        Vector3 a0 = mid - up - hw + ht;
                        Vector3 a1 = mid - up + hw + ht;
                        Vector3 b0 = mid + up - hw + ht;
                        Vector3 b1 = mid + up + hw + ht;
                        AddQuadColored(verts, tris, cols, a0, ironBand, b0, ironBand, b1, ironBand, a1, ironBand);
                    }
                }

                // Helper local function to stamp a 4-sided forged pyramidal spike
                void AddSpike(Vector3 baseCenter, Vector3 dir, float baseR, float length)
                {
                    Vector3 n = dir.normalized;
                    Vector3 ortho1 = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.forward : Vector3.up).normalized * baseR;
                    Vector3 ortho2 = Vector3.Cross(n, ortho1).normalized * baseR;
                    Vector3 v0 = baseCenter + ortho1;
                    Vector3 v1 = baseCenter + ortho2;
                    Vector3 v2 = baseCenter - ortho1;
                    Vector3 v3 = baseCenter - ortho2;
                    Vector3 apex = baseCenter + n * length;
                    AddTriColored(verts, tris, cols, v0, spikeBase, apex, spikeTip, v1, spikeBase);
                    AddTriColored(verts, tris, cols, v1, spikeBase, apex, spikeTip, v2, spikeBase);
                    AddTriColored(verts, tris, cols, v2, spikeBase, apex, spikeTip, v3, spikeBase);
                    AddTriColored(verts, tris, cols, v3, spikeBase, apex, spikeTip, v0, spikeBase);
                }

                // Radial spikes on mid band (6) & upper crown band (6)
                for (int i = 0; i < 6; i++)
                {
                    float aMid = i / 6f * Mathf.PI * 2f;
                    Vector3 dMid = new Vector3(Mathf.Sin(aMid), 0.12f, Mathf.Cos(aMid)).normalized;
                    AddSpike(new Vector3(Mathf.Sin(aMid) * 0.165f, 0.84f, Mathf.Cos(aMid) * 0.165f), dMid, 0.025f, 0.095f);

                    float aTop = (i + 0.5f) / 6f * Mathf.PI * 2f;
                    Vector3 dTop = new Vector3(Mathf.Sin(aTop), 0.24f, Mathf.Cos(aTop)).normalized;
                    AddSpike(new Vector3(Mathf.Sin(aTop) * 0.198f, 1.11f, Mathf.Cos(aTop) * 0.198f), dTop, 0.028f, 0.118f);
                }

                // Lower collar downward barbs (4) + crowning dome spikes (3) + pommel end cap & studs
                for (int i = 0; i < 4; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 0.5f;
                    AddSpike(new Vector3(Mathf.Sin(a) * 0.100f, 0.55f, Mathf.Cos(a) * 0.100f), new Vector3(Mathf.Sin(a), -0.45f, Mathf.Cos(a)), 0.020f, 0.072f);
                    AddSpike(new Vector3(Mathf.Sin(a) * 0.042f, -0.19f, Mathf.Cos(a) * 0.042f), new Vector3(Mathf.Sin(a), -0.55f, Mathf.Cos(a)), 0.013f, 0.042f);
                }
                AddSpike(new Vector3(0f, 1.32f, 0f), Vector3.up, 0.032f, 0.130f);
                AddSpike(new Vector3(-0.085f, 1.27f, 0.04f), new Vector3(-0.48f, 0.86f, 0.20f), 0.024f, 0.098f);
                AddSpike(new Vector3( 0.085f, 1.27f, -0.04f), new Vector3(0.48f, 0.86f, -0.20f), 0.024f, 0.098f);

                // Spiked base pommel collar
                AddBoxColored(verts, tris, cols, new Vector3(0f, -0.20f, 0f), new Vector3(0.088f, 0.055f, 0.088f), ironBand);
                AddSpike(new Vector3(0f, -0.22f, 0f), Vector3.down, 0.022f, 0.055f);

                return BuildColoredMesh("SpikedWarClubIron", verts, tris, cols, flatSplit: false);
            });
        }
    }
}