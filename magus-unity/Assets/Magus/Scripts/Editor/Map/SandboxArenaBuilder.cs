using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using magus.battle;

namespace magus.editor
{
    /// <summary>
    /// Magus > Map > Build Sandbox Arena: makes the combat sandbox's map in the toon look. A grass
    /// bowl with a flagstone plaza in the middle, a ring of rocks, pines on the hills, ruined
    /// pillars, Fragment crystals and grass tufts, all low-poly meshes generated here and drawn
    /// with Magus/Toon Lit. Writes meshes and materials under Art/Map/ and the prefab
    /// Addressables/Prefabs/Maps/map_arena_01. Seeded: the same arena every run.
    /// </summary>
    public static class SandboxArenaBuilder
    {
        private const string MapArt = "Assets/Magus/Art/Map/";
        private const string MeshFolder = MapArt + "Meshes/";
        private const string MaterialFolder = MapArt + "Materials/";
        private const string PrefabPath = "Assets/Magus/Addressables/Prefabs/Maps/map_arena_01.prefab";

        /// <summary>The walkable radius: invisible walls stand just past it.</summary>
        private const float ArenaRadius = 24f;
        private const float PlazaRadius = 10f;
        private const float GroundRadius = 46f;

        private static readonly Color Rock = new Color(0.56f, 0.6f, 0.72f);
        private static readonly Color Pine = new Color(0.25f, 0.56f, 0.36f);
        private static readonly Color PineDark = new Color(0.18f, 0.42f, 0.3f);
        private static readonly Color Trunk = new Color(0.48f, 0.32f, 0.21f);
        private static readonly Color Bush = new Color(0.36f, 0.66f, 0.34f);
        private static readonly Color Ruin = new Color(0.88f, 0.82f, 0.7f);
        private static readonly Color Crystal = new Color(0.6f, 0.96f, 1f);
        private static readonly Color Grass = new Color(0.47f, 0.76f, 0.36f);
        private static readonly Color Flower = new Color(1f, 0.85f, 0.4f);

        [MenuItem("Magus/Map/Build Sandbox Arena")]
        public static void Build()
        {
            ArtImport.EnsureFolder(MeshFolder);
            ArtImport.EnsureFolder(MaterialFolder);
            var rng = new System.Random(1234);

            var grassTex = ArtImport.Texture(MapArt + "ground_grass.png", repeat: true);
            var stoneTex = ArtImport.Texture(MapArt + "ground_stone.png", repeat: true);
            var groundMat = Toon("mat_ground", Color.white, grassTex, outline: 0f, vertexColor: 0f, shade: new Color(0.72f, 0.78f, 0.9f));
            groundMat.SetTextureScale("_BaseMap", Vector2.one / 6f);
            var plazaMat = Toon("mat_plaza", new Color(0.86f, 0.84f, 0.84f), stoneTex, outline: 0f, vertexColor: 0f, shade: new Color(0.74f, 0.76f, 0.9f));
            plazaMat.SetTextureScale("_BaseMap", Vector2.one / 4f);
            var propMat = Toon("mat_props", Color.white, null, outline: 2.5f, vertexColor: 1f, shade: new Color(0.6f, 0.64f, 0.86f));
            var tuftMat = Toon("mat_grass_tufts", Color.white, null, outline: 0f, vertexColor: 1f, shade: new Color(0.7f, 0.76f, 0.9f));
            var crystalMat = Toon("mat_crystal", Color.white, null, outline: 2.5f, vertexColor: 1f, shade: new Color(0.7f, 0.8f, 1f));
            crystalMat.SetColor("_EmissionColor", new Color(0.12f, 0.45f, 0.55f));
            crystalMat.SetFloat("_RimStrength", 0.5f);

            // Meshes.
            var ground = Save(GroundMesh(), "arena_ground");
            var plaza = Save(PlazaMesh(), "arena_plaza");
            var rim = Save(PlazaRimMesh(rng), "arena_plaza_rim");
            var tufts = Save(TuftMesh(rng), "arena_grass_tufts");
            var rocks = new Mesh[4];
            for (int i = 0; i < rocks.Length; i++)
            {
                var kit = new MeshKit();
                kit.Lump(Vector3.zero, new Vector3(1.2f, 0.8f + 0.15f * i, 1f), 0.22f, Rock, rng, flattenBottom: 0.35f);
                rocks[i] = Save(kit.ToMesh($"rock_{i}"), $"rock_{i}");
            }
            var pines = new Mesh[2];
            for (int i = 0; i < pines.Length; i++)
            {
                pines[i] = Save(PineMesh(rng, i), $"pine_{i}");
            }
            var bushKit = new MeshKit();
            bushKit.Lump(Vector3.up * 0.35f, new Vector3(0.9f, 0.6f, 0.8f), 0.18f, Bush, rng, flattenBottom: 0.5f);
            bushKit.Lump(new Vector3(0.6f, 0.25f, 0.2f), new Vector3(0.55f, 0.45f, 0.5f), 0.18f, Bush, rng, flattenBottom: 0.5f);
            var bush = Save(bushKit.ToMesh("bush"), "bush");
            var pillar = Save(PillarMesh(rng), "pillar");
            var pillarFallen = Save(FallenBlocksMesh(rng), "pillar_fallen");
            var crystal = Save(CrystalMesh(rng), "crystal_cluster");

            // The prefab.
            var root = new GameObject("map_arena_01");
            int mapLayer = LayerMask.NameToLayer("Map");
            var groundGo = Part(root, "Ground", ground, groundMat, mapLayer, castShadows: false);
            groundGo.AddComponent<MeshCollider>().sharedMesh = ground;
            Part(root, "Plaza", plaza, plazaMat, mapLayer, castShadows: false).transform.localPosition = Vector3.up * 0.03f;
            Part(root, "PlazaRim", rim, propMat, mapLayer);
            Part(root, "GrassTufts", tufts, tuftMat, mapLayer, castShadows: false);

            var props = new GameObject("Props").transform;
            props.SetParent(root.transform, false);

            // A ring of big rocks where the bowl starts to rise, pines on the hills behind it.
            for (int i = 0; i < 30; i++)
            {
                float angle = i / 30f * 360f + (float)rng.NextDouble() * 8f;
                float r = ArenaRadius + 2.5f + (float)rng.NextDouble() * 5f;
                float s = 1.6f + (float)rng.NextDouble() * 2.6f;
                Place(props, "Rock", rocks[rng.Next(rocks.Length)], propMat, angle, r, s, rng, mapLayer);
            }
            for (int i = 0; i < 46; i++)
            {
                float angle = (float)rng.NextDouble() * 360f;
                float r = ArenaRadius + 8f + (float)rng.NextDouble() * 12f;
                Place(props, "Pine", pines[rng.Next(pines.Length)], propMat, angle, r, 1.1f + (float)rng.NextDouble() * 0.9f, rng, mapLayer);
            }
            for (int i = 0; i < 18; i++)
            {
                float angle = (float)rng.NextDouble() * 360f;
                float r = ArenaRadius - 1f + (float)rng.NextDouble() * 4f;
                Place(props, "Bush", bush, propMat, angle, r, 0.8f + (float)rng.NextDouble() * 0.6f, rng, mapLayer);
            }
            // A few pebbles inside the arena, too small to trip over.
            for (int i = 0; i < 10; i++)
            {
                float angle = (float)rng.NextDouble() * 360f;
                float r = PlazaRadius + 3f + (float)rng.NextDouble() * 9f;
                Place(props, "Pebble", rocks[rng.Next(rocks.Length)], propMat, angle, r, 0.3f + (float)rng.NextDouble() * 0.25f, rng, mapLayer);
            }

            // Four ruined pillars around the plaza (cover from projectiles), a fallen one, two crystal clusters.
            for (int i = 0; i < 4; i++)
            {
                var go = Place(props, "Pillar", pillar, propMat, 45f + i * 90f, 15.5f, 1f, rng, mapLayer, randomYaw: true);
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = 0.6f;
                capsule.height = 3.6f;
                capsule.center = Vector3.up * 1.8f;
            }
            Place(props, "FallenPillar", pillarFallen, propMat, 200f, 18.5f, 1f, rng, mapLayer, randomYaw: true);
            Place(props, "Crystals", crystal, crystalMat, 120f, 21.5f, 1.2f, rng, mapLayer, randomYaw: true);
            Place(props, "Crystals", crystal, crystalMat, 320f, 21f, 1f, rng, mapLayer, randomYaw: true);

            // Invisible walls just outside the walkable radius.
            var walls = new GameObject("Walls").transform;
            walls.SetParent(root.transform, false);
            const int wallCount = 32;
            float wallLength = 2f * Mathf.PI * (ArenaRadius + 0.5f) / wallCount + 0.4f;
            for (int i = 0; i < wallCount; i++)
            {
                float a = i / (float)wallCount * 360f;
                var wall = new GameObject($"Wall{i}") { layer = mapLayer };
                wall.transform.SetParent(walls, false);
                wall.transform.localRotation = Quaternion.Euler(0f, a, 0f);
                wall.transform.localPosition = wall.transform.localRotation * new Vector3(0f, 2f, ArenaRadius + 1f);
                wall.AddComponent<BoxCollider>().size = new Vector3(wallLength, 4f, 1f);
            }

            var spawn = new GameObject("SpawnPoint");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.localPosition = new Vector3(0f, 0.1f, -5f);
            spawn.AddComponent<SpawnPoint>();

            ArtImport.EnsureFolder("Assets/Magus/Addressables/Prefabs/Maps/");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            magus.addressables.AddressableAutoSetting.ApplyAutoAddressing();
            Debug.Log($"[SandboxArenaBuilder] Built {PrefabPath}.");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        // ---- Materials and parts ----

        private static Material Toon(string name, Color color, Texture texture, float outline, float vertexColor, Color shade)
        {
            var material = ArtImport.ShaderMaterial(MaterialFolder + name + ".mat", "Magus/Toon Lit");
            material.SetColor("_BaseColor", color);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_OutlineWidth", outline);
            material.SetFloat("_VertexColorStrength", vertexColor);
            material.SetColor("_ShadeColor", shade);
            material.SetFloat("_AmbientStrength", 0.25f);
            material.SetFloat("_RimStrength", 0.2f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh Save(Mesh mesh, string name)
        {
            string path = MeshFolder + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                // Keep the asset (and its GUID) so references survive a rebuild.
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = name;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static GameObject Part(GameObject root, string name, Mesh mesh, Material material, int layer, bool castShadows = true)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private static GameObject Place(Transform parent, string name, Mesh mesh, Material material, float angle, float radius, float scale,
            System.Random rng, int layer, bool randomYaw = true)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            float a = angle * Mathf.Deg2Rad;
            float x = Mathf.Sin(a) * radius, z = Mathf.Cos(a) * radius;
            go.transform.localPosition = new Vector3(x, GroundHeight(x, z) - 0.05f, z);
            go.transform.localRotation = Quaternion.Euler(0f, randomYaw ? (float)rng.NextDouble() * 360f : angle, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // ---- Shapes ----

        /// <summary>Flat inside the arena, rising into soft hills past it.</summary>
        private static float GroundHeight(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ArenaRadius + 1f, GroundRadius - 4f, r));
            float hills = Mathf.PerlinNoise(x * 0.08f + 31f, z * 0.08f + 17f);
            return rise * (3f + 6f * hills);
        }

        private static Mesh GroundMesh()
        {
            const int rings = 46, segments = 120;
            var vertices = new List<Vector3> { new Vector3(0f, GroundHeight(0f, 0f), 0f) };
            var uvs = new List<Vector2> { Vector2.zero };
            var tris = new List<int>();
            for (int i = 1; i <= rings; i++)
            {
                float r = GroundRadius * i / rings;
                for (int s = 0; s < segments; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
                    vertices.Add(new Vector3(x, GroundHeight(x, z), z));
                    uvs.Add(new Vector2(x, z));
                }
            }
            for (int s = 0; s < segments; s++)
            {
                tris.AddRange(new[] { 0, 1 + s, 1 + (s + 1) % segments });
            }
            for (int i = 1; i < rings; i++)
            {
                int inner = 1 + (i - 1) * segments, outer = 1 + i * segments;
                for (int s = 0; s < segments; s++)
                {
                    int s1 = (s + 1) % segments;
                    tris.AddRange(new[] { inner + s, outer + s, outer + s1 });
                    tris.AddRange(new[] { inner + s, outer + s1, inner + s1 });
                }
            }
            var mesh = new Mesh { name = "arena_ground", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            FaceUp(mesh);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh PlazaMesh()
        {
            const int segments = 72;
            var vertices = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { Vector2.zero };
            var tris = new List<int>();
            for (int s = 0; s < segments; s++)
            {
                float a = s / (float)segments * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Sin(a) * PlazaRadius, 0f, Mathf.Cos(a) * PlazaRadius);
                vertices.Add(p);
                uvs.Add(new Vector2(p.x, p.z));
                tris.AddRange(new[] { 0, 1 + s, 1 + (s + 1) % segments });
            }
            var mesh = new Mesh { name = "arena_plaza" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            FaceUp(mesh);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Turns every triangle of a ground-like mesh to face up.</summary>
        private static void FaceUp(Mesh mesh)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                if (Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).y < 0f)
                {
                    (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                }
            }
            mesh.triangles = t;
        }

        private static Mesh PlazaRimMesh(System.Random rng)
        {
            var kit = new MeshKit();
            const int blocks = 36;
            for (int i = 0; i < blocks; i++)
            {
                float a = (i + 0.5f) / blocks * 360f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                float h = 0.22f + (float)rng.NextDouble() * 0.14f;
                var size = new Vector3(2f * Mathf.PI * (PlazaRadius + 0.4f) / blocks - 0.12f, h, 0.8f);
                kit.Box(dir * (PlazaRadius + 0.4f) + Vector3.down * 0.05f, size, a, Ruin * (0.95f + 0.08f * (float)rng.NextDouble()), rng, tilt: (float)(rng.NextDouble() * 2 - 1) * 2f);
            }
            return kit.ToMesh("arena_plaza_rim");
        }

        private static Mesh PineMesh(System.Random rng, int variant)
        {
            var kit = new MeshKit();
            kit.Frustum(Vector3.zero, 0.22f, 0.16f, 0.9f, 6, Trunk, rng);
            float y = 0.6f, r = 1.3f + 0.15f * variant;
            int tiers = 3 + variant;
            for (int i = 0; i < tiers; i++)
            {
                var color = Color.Lerp(PineDark, Pine, i / (float)(tiers - 1));
                float height = 1.5f - i * 0.12f;
                kit.Frustum(Vector3.up * y, r, 0f, height, 8, color, rng, twist: i * 0.5f, wobble: 0.08f);
                y += height * 0.55f;
                r *= 0.76f;
            }
            return kit.ToMesh("pine");
        }

        private static Mesh PillarMesh(System.Random rng)
        {
            var kit = new MeshKit();
            kit.Box(Vector3.zero, new Vector3(1.5f, 0.35f, 1.5f), 0f, Ruin * 0.92f, rng);
            kit.Frustum(Vector3.up * 0.35f, 0.55f, 0.5f, 2.6f, 8, Ruin, rng, wobble: 0.03f);
            // A broken drum on top, knocked askew.
            kit.Frustum(Vector3.up * 2.95f + new Vector3(0.06f, 0f, 0.03f), 0.5f, 0.42f, 0.55f, 8, Ruin * 0.97f, rng, twist: 0.3f, wobble: 0.08f);
            return kit.ToMesh("pillar");
        }

        private static Mesh FallenBlocksMesh(System.Random rng)
        {
            var kit = new MeshKit();
            kit.Box(Vector3.zero, new Vector3(1.1f, 0.9f, 2.4f), 12f, Ruin, rng, tilt: 6f);
            kit.Box(new Vector3(1.4f, 0f, 1.2f), new Vector3(0.9f, 0.7f, 0.9f), 40f, Ruin * 0.95f, rng, tilt: -8f);
            kit.Box(new Vector3(-1.2f, 0f, -0.9f), new Vector3(0.7f, 0.5f, 0.7f), 70f, Ruin * 0.9f, rng);
            return kit.ToMesh("pillar_fallen");
        }

        private static Mesh CrystalMesh(System.Random rng)
        {
            var kit = new MeshKit();
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + (float)rng.NextDouble();
                float d = i == 0 ? 0f : 0.45f + (float)rng.NextDouble() * 0.2f;
                var basePos = new Vector3(Mathf.Cos(a) * d, -0.1f, Mathf.Sin(a) * d);
                float h = i == 0 ? 2.4f : 1f + (float)rng.NextDouble() * 0.8f;
                float r = i == 0 ? 0.35f : 0.22f;
                // A hexagonal prism with a pointed top, leaning out from the middle.
                var lean = Quaternion.AngleAxis(i == 0 ? 0f : 18f, new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a)));
                var ring = new Vector3[6];
                var top = new Vector3[6];
                for (int k = 0; k < 6; k++)
                {
                    float b = k / 6f * Mathf.PI * 2f;
                    var o = new Vector3(Mathf.Cos(b) * r, 0f, Mathf.Sin(b) * r);
                    ring[k] = basePos + lean * o;
                    top[k] = basePos + lean * (o * 0.85f + Vector3.up * h * 0.75f);
                }
                var tip = basePos + lean * (Vector3.up * h);
                var inside = basePos + lean * (Vector3.up * h * 0.4f);
                for (int k = 0; k < 6; k++)
                {
                    int n = (k + 1) % 6;
                    kit.Quad(ring[k], ring[n], top[n], top[k], MeshKit.Shade(Crystal, Vector3.right, rng, 0.1f), inside);
                    kit.Tri(top[k], top[n], tip, MeshKit.Shade(Crystal, Vector3.up, rng, 0.05f), inside);
                }
            }
            return kit.ToMesh("crystal_cluster");
        }

        private static Mesh TuftMesh(System.Random rng)
        {
            var kit = new MeshKit();
            for (int i = 0; i < 700; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = PlazaRadius + 1.2f + (float)rng.NextDouble() * (ArenaRadius + 6f - PlazaRadius);
                float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
                var basePos = new Vector3(x, GroundHeight(x, z), z);
                bool flower = rng.NextDouble() < 0.06;
                var color = flower ? Flower : Grass * (0.85f + 0.3f * (float)rng.NextDouble());
                int blades = flower ? 1 : 3;
                for (int b = 0; b < blades; b++)
                {
                    float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * 0.07f;
                    var lean = new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw)) * 0.1f;
                    float h = flower ? 0.3f : 0.22f + (float)rng.NextDouble() * 0.2f;
                    var tip = basePos + Vector3.up * h + lean;
                    // Both sides, so blades show from any angle.
                    kit.Tri(basePos - side, basePos + side, tip, color, basePos + lean * 3f);
                    kit.Tri(basePos - side, basePos + side, tip, color * 0.9f, basePos - lean * 3f);
                }
            }
            return kit.ToMesh("arena_grass_tufts");
        }
    }
}
