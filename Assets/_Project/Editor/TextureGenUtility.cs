using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 7A Editor utility: configures downloaded CC0 Poly Haven PBR texture sets,
    /// packs URP Metallic/Smoothness maps (with wet floor puddles), synthesizes HazardStripe +
    /// stenciled bunker signage + grime decals, upgrades all URP materials, and applies crisp
    /// world-space box UVs across DeadSignal_Main.unity without touching colliders or NavMesh.
    /// </summary>
    public static class TextureGenUtility
    {
        private const string TexRoot = "Assets/_Project/Textures/Generated";
        private const string MatRoot = "Assets/_Project/Materials";
        private const string MeshRoot = "Assets/_Project/Textures/Generated/ScaledUVMeshes.asset";
        private const string ScenePath = "Assets/_Project/Scenes/DeadSignal_Main.unity";

        private struct SetConfig
        {
            public string Folder;
            public string MatName;
            public Color Tint;
            public float BaseMetallic;
            public float SmoothnessMult;
            public float BumpScale;
            public float OcclusionStrength;
            public bool InjectPuddles;
            public bool ForceSmoothFloor;
            public float MinSmooth;
            public float MaxSmooth;
        }

        [MenuItem("DeadSignal/Phase 7A/Build PBR Library & Apply to Scene")]
        public static string BuildAllAndApply()
        {
            var log = new List<string>();
            Directory.CreateDirectory(TexRoot + "/HazardStripe");
            Directory.CreateDirectory(TexRoot + "/Signage");
            Directory.CreateDirectory(TexRoot + "/Decals");

            // 1. Generate procedural HazardStripe PBR set (1024x1024 seamless)
            GenerateHazardStripeSet(1024);
            log.Add("Generated 1024x1024 seamless HazardStripe PBR set.");

            // 2. Generate 5 stenciled bunker signage PNGs + 2 soft alpha grime/oil decals
            GenerateSignage("sign_hub.png", "HUB-04", new Color(0.85f, 0.58f, 0.16f, 1f));
            GenerateSignage("sign_medbay.png", "MEDBAY", new Color(0.24f, 0.72f, 0.78f, 1f));
            GenerateSignage("sign_storage.png", "STORAGE", new Color(0.85f, 0.58f, 0.16f, 1f));
            GenerateSignage("sign_eastlab.png", "EAST LAB", new Color(0.82f, 0.24f, 0.20f, 1f));
            GenerateSignage("sign_airlock.png", "AIRLOCK", new Color(0.22f, 0.85f, 0.45f, 1f));
            GenerateOilSpillDecal("decal_oil_spill.png", 512);
            GenerateGrimeStreakDecal("decal_grime_streak.png", 512);
            log.Add("Generated 5 stenciled signage PNGs + 2 transparent grime/oil decals.");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 3. Configure import settings & pack URP Metallic/Smoothness maps for all sets
            var sets = new[]
            {
                new SetConfig {
                    Folder = "Concrete_Weathered", MatName = "Mat_Concrete_Dark",
                    Tint = new Color(0.56f, 0.58f, 0.60f, 1f), BaseMetallic = 0.0f,
                    SmoothnessMult = 0.75f, BumpScale = 1.35f, OcclusionStrength = 0.85f,
                    MinSmooth = 0.08f, MaxSmooth = 0.42f
                },
                new SetConfig {
                    Folder = "Floor_WetConcrete", MatName = "Mat_Floor_Damp",
                    Tint = new Color(0.58f, 0.60f, 0.62f, 1f), BaseMetallic = 0.02f,
                    SmoothnessMult = 1.0f, BumpScale = 1.15f, OcclusionStrength = 0.90f,
                    InjectPuddles = true, MinSmooth = 0.14f, MaxSmooth = 0.94f
                },
                new SetConfig {
                    Folder = "Ceiling_RibbedSteel", MatName = "Mat_Ceiling_Dark",
                    Tint = new Color(0.45f, 0.47f, 0.50f, 1f), BaseMetallic = 0.62f,
                    SmoothnessMult = 0.85f, BumpScale = 1.4f, OcclusionStrength = 0.90f,
                    MinSmooth = 0.15f, MaxSmooth = 0.55f
                },
                new SetConfig {
                    Folder = "RustedMetal", MatName = "Mat_RustedMetal",
                    Tint = new Color(0.68f, 0.60f, 0.55f, 1f), BaseMetallic = 0.55f,
                    SmoothnessMult = 0.8f, BumpScale = 1.45f, OcclusionStrength = 0.90f,
                    MinSmooth = 0.12f, MaxSmooth = 0.48f
                },
                new SetConfig {
                    Folder = "Grate_Industrial", MatName = "Mat_Grate_Industrial",
                    Tint = new Color(0.62f, 0.64f, 0.66f, 1f), BaseMetallic = 0.82f,
                    SmoothnessMult = 0.95f, BumpScale = 1.35f, OcclusionStrength = 0.90f,
                    MinSmooth = 0.25f, MaxSmooth = 0.68f
                },
                new SetConfig {
                    Folder = "Lab_Tile", MatName = "Mat_IndustrialTile",
                    Tint = new Color(0.56f, 0.60f, 0.58f, 1f), BaseMetallic = 0.04f,
                    SmoothnessMult = 1.0f, BumpScale = 1.1f, OcclusionStrength = 0.88f,
                    InjectPuddles = true, MinSmooth = 0.18f, MaxSmooth = 0.86f
                },
                new SetConfig {
                    Folder = "Locker_PaintedSteel", MatName = "Mat_LockerSteel",
                    Tint = new Color(0.65f, 0.72f, 0.70f, 1f), BaseMetallic = 0.68f,
                    SmoothnessMult = 0.95f, BumpScale = 1.25f, OcclusionStrength = 0.85f,
                    MinSmooth = 0.22f, MaxSmooth = 0.65f
                },
                new SetConfig {
                    Folder = "Stalker_BioMetal", MatName = "Mat_StalkerSilhouette",
                    Tint = new Color(0.18f, 0.17f, 0.19f, 1f), BaseMetallic = 0.45f,
                    SmoothnessMult = 1.0f, BumpScale = 1.65f, OcclusionStrength = 0.95f,
                    ForceSmoothFloor = true, MinSmooth = 0.58f, MaxSmooth = 0.88f
                }
            };

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return "ERROR: URP Lit shader not found.";

            int packedCount = 0;
            foreach (var cfg in sets)
            {
                string folderPath = $"{TexRoot}/{cfg.Folder}";
                ConfigureImportedMaps(folderPath);
                string maskPath = PackMetallicSmoothnessMap(folderPath, cfg);
                ConfigureLinearTexture(maskPath, true);
                packedCount++;

                // Load textures cleanly
                string albedoPath = cfg.InjectPuddles && File.Exists($"{folderPath}/albedo_wet.png")
                    ? $"{folderPath}/albedo_wet.png"
                    : FindExisting(folderPath, "albedo.jpg", "albedo.png");
                if (cfg.InjectPuddles) ConfigureSrgbTexture(albedoPath, true);

                string normalPath = FindExisting(folderPath, "normal.png", "normal.jpg");
                string aoPath = FindExisting(folderPath, "ao.jpg", "ao.png");

                ApplyUrpPbrMaterial(
                    $"{MatRoot}/{cfg.MatName}.mat",
                    lit,
                    albedoPath,
                    normalPath,
                    maskPath,
                    aoPath,
                    cfg.Tint,
                    cfg.BaseMetallic,
                    cfg.SmoothnessMult,
                    cfg.BumpScale,
                    cfg.OcclusionStrength);
            }

            // HazardStripe material
            string hazFolder = $"{TexRoot}/HazardStripe";
            ConfigureSrgbTexture($"{hazFolder}/albedo.png", true);
            ConfigureNormalTexture($"{hazFolder}/normal.png", true);
            ConfigureLinearTexture($"{hazFolder}/metallic_smooth.png", true);
            ApplyUrpPbrMaterial(
                $"{MatRoot}/Mat_HazardStripe.mat",
                lit,
                $"{hazFolder}/albedo.png",
                $"{hazFolder}/normal.png",
                $"{hazFolder}/metallic_smooth.png",
                null,
                Color.white,
                0.2f,
                1.0f,
                1.1f,
                0.0f);

            // Decal & signage materials (transparent / cutout URP Lit, collider-free!)
            BuildSignageMaterials(lit);
            BuildDecalMaterials(lit);
            log.Add($"Packed {packedCount} URP PBR Metallic/Smoothness maps + HazardStripe + signage + decal materials.");

            // Create clean alias materials requested in spec (referencing upgraded PBR textures)
            AssetDatabase.CopyAsset($"{MatRoot}/Mat_Concrete_Dark.mat", $"{MatRoot}/Mat_Concrete_Weathered.mat");
            AssetDatabase.CopyAsset($"{MatRoot}/Mat_Floor_Damp.mat", $"{MatRoot}/Mat_Floor_WetConcrete.mat");
            AssetDatabase.CopyAsset($"{MatRoot}/Mat_Ceiling_Dark.mat", $"{MatRoot}/Mat_Ceiling_RibbedSteel.mat");
            AssetDatabase.CopyAsset($"{MatRoot}/Mat_IndustrialTile.mat", $"{MatRoot}/Mat_Lab_Tile.mat");
            AssetDatabase.CopyAsset($"{MatRoot}/Mat_LockerSteel.mat", $"{MatRoot}/Mat_Locker_PaintedSteel.mat");
            AssetDatabase.CopyAsset($"{MatRoot}/Mat_StalkerSilhouette.mat", $"{MatRoot}/Mat_Stalker_BioMetal.mat");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4. Open scene, apply world-space box UVs to static architecture/props + place signage/decals
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int uvScaledCount = ApplyWorldSpaceBoxUVs();
            log.Add($"Applied unstretched world-scale box UVs to {uvScaledCount} static architectural/prop meshes.");

            PlaceSignageAndDecals();
            log.Add("Placed 5 stenciled bunker signs + oil/grime decals (collider-free, off Environment layer).");

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);

            return string.Join("\n", log);
        }

        private static void ApplyUrpPbrMaterial(
            string matPath, Shader lit, string albedoPath, string normalPath,
            string maskPath, string aoPath, Color tint, float baseMetallic,
            float smoothnessMult, float bumpScale, float occlusionStrength)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = lit;
            }

            Texture2D albedo = !string.IsNullOrEmpty(albedoPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath) : null;
            Texture2D normal = !string.IsNullOrEmpty(normalPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;
            Texture2D mask = !string.IsNullOrEmpty(maskPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath) : null;
            Texture2D ao = !string.IsNullOrEmpty(aoPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath) : null;

            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", tint);

            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (mask != null)
            {
                mat.SetTexture("_MetallicGlossMap", mask);
                mat.SetFloat("_Metallic", 1.0f);
                mat.SetFloat("_Smoothness", smoothnessMult);
                mat.SetFloat("_SmoothnessTextureChannel", 0f); // Metallic Alpha
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.SetFloat("_Metallic", baseMetallic);
                mat.SetFloat("_Smoothness", smoothnessMult * 0.45f);
            }

            if (ao != null && occlusionStrength > 0f)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", occlusionStrength);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }

            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.SetFloat("_SpecularHighlights", 1f);
            EditorUtility.SetDirty(mat);
        }

        private static string PackMetallicSmoothnessMap(string folderPath, SetConfig cfg)
        {
            string albedoSrc = FindExisting(folderPath, "albedo.jpg", "albedo.png");
            string roughSrc = FindExisting(folderPath, "rough.jpg", "rough.png");
            string metalSrc = FindExisting(folderPath, "metal.jpg", "metal.png");

            Texture2D roughTex = LoadReadable(roughSrc);
            int w = roughTex != null ? roughTex.width : 512;
            int h = roughTex != null ? roughTex.height : 512;
            // Cap packing at 1024 for speed & crispness
            if (w > 1024) w = 1024;
            if (h > 1024) h = 1024;

            Texture2D metalTex = LoadReadable(metalSrc);
            Texture2D albedoTex = cfg.InjectPuddles ? LoadReadable(albedoSrc) : null;

            Color[] outPixels = new Color[w * h];
            Color[] wetAlbedoPixels = cfg.InjectPuddles && albedoTex != null ? new Color[w * h] : null;

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;

                    float rVal = roughTex != null ? roughTex.GetPixelBilinear(u, v).r : 0.65f;
                    float smooth = Mathf.Clamp01(1f - rVal);
                    smooth = Mathf.Lerp(cfg.MinSmooth, cfg.MaxSmooth, smooth);
                    if (cfg.ForceSmoothFloor)
                    {
                        smooth = Mathf.Max(cfg.MinSmooth, smooth);
                    }

                    float mVal = metalTex != null ? metalTex.GetPixelBilinear(u, v).r : cfg.BaseMetallic;

                    if (cfg.InjectPuddles)
                    {
                        // Seamless periodic puddle mask using wrapped trig-modulated Perlin noise
                        float px = Mathf.Sin(u * Mathf.PI * 2f) * 1.15f + 4.3f;
                        float py = Mathf.Cos(u * Mathf.PI * 2f) * 1.15f + 7.1f;
                        float pz = Mathf.Sin(v * Mathf.PI * 2f) * 1.15f + 2.9f;
                        float pw = Mathf.Cos(v * Mathf.PI * 2f) * 1.15f + 9.4f;
                        float n1 = Mathf.PerlinNoise(px + pz * 0.5f, py + pw * 0.5f);
                        float n2 = Mathf.PerlinNoise(px * 2.1f - pw * 0.8f, py * 2.1f + pz * 0.8f);
                        float puddleNoise = n1 * 0.68f + n2 * 0.32f;
                        float puddle = Mathf.SmoothStep(0.50f, 0.66f, puddleNoise);

                        smooth = Mathf.Lerp(smooth * 0.62f, 0.94f, puddle);
                        if (wetAlbedoPixels != null)
                        {
                            Color baseCol = albedoTex.GetPixelBilinear(u, v);
                            float darken = Mathf.Lerp(1.0f, 0.42f, puddle);
                            wetAlbedoPixels[y * w + x] = new Color(baseCol.r * darken, baseCol.g * darken * 1.02f, baseCol.b * darken * 1.06f, 1f);
                        }
                    }

                    outPixels[y * w + x] = new Color(mVal, 0f, 0f, smooth);
                }
            }

            string outPath = $"{folderPath}/metallic_smooth.png";
            SavePng(outPath, w, h, outPixels);

            if (wetAlbedoPixels != null)
            {
                SavePng($"{folderPath}/albedo_wet.png", w, h, wetAlbedoPixels);
            }

            if (roughTex != null) UnityEngine.Object.DestroyImmediate(roughTex);
            if (metalTex != null) UnityEngine.Object.DestroyImmediate(metalTex);
            if (albedoTex != null) UnityEngine.Object.DestroyImmediate(albedoTex);

            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceSynchronousImport);
            if (wetAlbedoPixels != null)
            {
                AssetDatabase.ImportAsset($"{folderPath}/albedo_wet.png", ImportAssetOptions.ForceSynchronousImport);
            }
            return outPath;
        }

        private static Texture2D LoadReadable(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || !File.Exists(assetPath))
            {
                return null;
            }
            byte[] bytes = File.ReadAllBytes(assetPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!tex.LoadImage(bytes))
            {
                UnityEngine.Object.DestroyImmediate(tex);
                return null;
            }
            return tex;
        }

        private static void GenerateHazardStripeSet(int size)
        {
            Color[] albedo = new Color[size * size];
            float[] height = new float[size * size];
            Color[] mask = new Color[size * size];

            Color yellow = new Color(0.76f, 0.56f, 0.10f, 1f);
            Color black = new Color(0.08f, 0.085f, 0.09f, 1f);
            Color bareSteel = new Color(0.28f, 0.29f, 0.31f, 1f);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float stripePhase = (u + v) * 6.0f;
                    float stripe = Mathf.Repeat(stripePhase, 1.0f);
                    bool isYellow = stripe < 0.5f;

                    float n1 = Mathf.PerlinNoise(u * 14f + 2.3f, v * 14f + 6.7f);
                    float n2 = Mathf.PerlinNoise(u * 42f + 11.1f, v * 42f + 3.4f);
                    float wear = Mathf.SmoothStep(0.62f, 0.80f, n1 * 0.65f + n2 * 0.35f);
                    float grime = Mathf.PerlinNoise(u * 8f + 17f, v * 8f + 5f) * 0.32f;

                    Color baseC = isYellow ? yellow : black;
                    baseC = Color.Lerp(baseC, bareSteel, wear * 0.72f);
                    baseC *= (1f - grime);
                    baseC.a = 1f;

                    albedo[y * size + x] = baseC;
                    height[y * size + x] = (isYellow ? 0.55f : 0.50f) - wear * 0.28f + n2 * 0.08f;
                    float metallic = wear > 0.3f ? 0.75f : 0.12f;
                    float smooth = Mathf.Lerp(0.32f, 0.58f, wear);
                    mask[y * size + x] = new Color(metallic, 0f, 0f, smooth);
                }
            }

            Color[] normal = HeightToNormal(height, size, 3.2f);
            SavePng($"{TexRoot}/HazardStripe/albedo.png", size, size, albedo);
            SavePng($"{TexRoot}/HazardStripe/normal.png", size, size, normal);
            SavePng($"{TexRoot}/HazardStripe/metallic_smooth.png", size, size, mask);
        }

        private static void GenerateSignage(string fileName, string text, Color accent)
        {
            const int w = 512;
            const int h = 192;
            Color[] px = new Color[w * h];
            Color plate = new Color(0.09f, 0.10f, 0.115f, 1f);
            Color border = new Color(0.24f, 0.26f, 0.28f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float v = (float)y / h;
                    float grime = Mathf.PerlinNoise(u * 18f, v * 12f) * 0.25f;
                    Color c = plate * (1f - grime);

                    // Top/bottom accent bars
                    if (y < 14 || y >= h - 14) c = accent * (0.78f - grime * 0.5f);
                    // Outer metal frame
                    if (x < 6 || x >= w - 6 || y < 6 || y >= h - 6) c = border;

                    // Corner rivets
                    if (Dist(x, y, 22, 26) < 6f || Dist(x, y, w - 22, 26) < 6f ||
                        Dist(x, y, 22, h - 26) < 6f || Dist(x, y, w - 22, h - 26) < 6f)
                    {
                        c = new Color(0.38f, 0.40f, 0.42f, 1f);
                    }

                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }

            // Crisp distressed stencil bitmap letters centered
            DrawBitmapText(px, w, h, text, Color.Lerp(accent, Color.white, 0.62f), 9);

            // Subtle distress scratches over lettering
            for (int i = 0; i < px.Length; i++)
            {
                int x = i % w;
                int y = i / w;
                float n = Mathf.PerlinNoise(x * 0.08f + 5f, y * 0.08f + 9f);
                if (n > 0.78f) px[i] = Color.Lerp(px[i], plate, 0.45f);
            }

            SavePng($"{TexRoot}/Signage/{fileName}", w, h, px);
        }

        private static void GenerateOilSpillDecal(string fileName, int size)
        {
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size - 0.5f;
                    float dist = Mathf.Sqrt(u * u + v * v) * 2f;
                    float wobble = Mathf.PerlinNoise((u + 1f) * 4.5f, (v + 1f) * 4.5f) * 0.42f;
                    float alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.38f, 0.96f, dist + wobble - 0.2f));
                    px[y * size + x] = new Color(0.03f, 0.032f, 0.038f, alpha * 0.82f);
                }
            }
            SavePng($"{TexRoot}/Decals/{fileName}", size, size, px);
        }

        private static void GenerateGrimeStreakDecal(string fileName, int size)
        {
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size; // 1 = top, 0 = bottom
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float edgeFade = Mathf.SmoothStep(0f, 0.2f, u) * Mathf.SmoothStep(1f, 0.8f, u);
                    float streak = Mathf.PerlinNoise(u * 22f + 1.7f, v * 2.5f);
                    float drip = Mathf.Pow(v, 0.7f) * Mathf.SmoothStep(0.35f, 0.78f, streak) * edgeFade;
                    px[y * size + x] = new Color(0.11f, 0.075f, 0.048f, Mathf.Clamp01(drip * 0.85f));
                }
            }
            SavePng($"{TexRoot}/Decals/{fileName}", size, size, px);
        }

        private static void BuildSignageMaterials(Shader lit)
        {
            string[] names = { "sign_hub", "sign_medbay", "sign_storage", "sign_eastlab", "sign_airlock" };
            foreach (var n in names)
            {
                string path = $"{TexRoot}/Signage/{n}.png";
                ConfigureSrgbTexture(path, false);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                string matPath = $"{MatRoot}/Mat_{n}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(lit);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Metallic", 0.35f);
                mat.SetFloat("_Smoothness", 0.38f);
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.white * 0.35f);
                EditorUtility.SetDirty(mat);
            }
        }

        private static void BuildDecalMaterials(Shader lit)
        {
            CreateTransparentDecalMat(lit, "Mat_Decal_OilSpill", $"{TexRoot}/Decals/decal_oil_spill.png", 0.1f, 0.95f);
            CreateTransparentDecalMat(lit, "Mat_Decal_GrimeStreak", $"{TexRoot}/Decals/decal_grime_streak.png", 0.0f, 0.25f);
        }

        private static void CreateTransparentDecalMat(Shader lit, string matName, string texPath, float metallic, float smoothness)
        {
            ConfigureSrgbTexture(texPath, false);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            string matPath = $"{MatRoot}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
        }

        private static int ApplyWorldSpaceBoxUVs()
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MeshRoot) != null)
            {
                AssetDatabase.DeleteAsset(MeshRoot);
            }

            // Use a lightweight container ScriptableObject? Better: save meshes under a dedicated asset folder cleanly
            string dir = TexRoot + "/UVMeshes";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();

            Mesh cubeTemplate = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            int updated = 0;

            foreach (string rootName in new[] { "Level_Architecture", "Level_Props" })
            {
                GameObject root = GameObject.Find(rootName);
                if (root == null) continue;

                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || !mf.sharedMesh.name.Contains("Cube")) continue;

                    Vector3 s = mf.transform.lossyScale;
                    float tileMeters = rootName == "Level_Props" ? 2.0f
                        : (mf.name.StartsWith("Floor_") ? 3.2f
                        : (mf.name.StartsWith("Ceil_") ? 2.6f : 2.8f));

                    Mesh m = UnityEngine.Object.Instantiate(mf.sharedMesh);
                    m.name = $"UV_{mf.name}";
                    Vector3[] verts = m.vertices;
                    Vector3[] norms = m.normals;
                    Vector2[] uvs = new Vector2[verts.Length];

                    for (int i = 0; i < verts.Length; i++)
                    {
                        Vector3 n = norms[i];
                        Vector3 p = Vector3.Scale(verts[i], s);
                        if (Mathf.Abs(n.y) > 0.7f)
                        {
                            uvs[i] = new Vector2(p.x / tileMeters, p.z / tileMeters);
                        }
                        else if (Mathf.Abs(n.x) > 0.7f)
                        {
                            uvs[i] = new Vector2(p.z / tileMeters, p.y / tileMeters);
                        }
                        else
                        {
                            uvs[i] = new Vector2(p.x / tileMeters, p.y / tileMeters);
                        }
                    }
                    m.uv = uvs;
                    AssetDatabase.CreateAsset(m, $"{dir}/{mf.name}_{updated}.asset");
                    mf.sharedMesh = m;
                    updated++;
                }
            }

            AssetDatabase.SaveAssets();
            return updated;
        }

        private static void PlaceSignageAndDecals()
        {
            GameObject old = GameObject.Find("Level_SignageAndDecals");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            GameObject root = new GameObject("Level_SignageAndDecals");

            // 5 stenciled bunker signs mounted cleanly on doorway lintels (collider-free, off Environment layer!)
            CreateSignQuad("Sign_NorthCorridor_Storage", root.transform, new Vector3(0f, 2.86f, 5.98f), Quaternion.identity, LoadMat("Mat_sign_storage"));
            CreateSignQuad("Sign_WestCorridor_Medbay", root.transform, new Vector3(-5.98f, 2.86f, 0f), Quaternion.Euler(0f, -90f, 0f), LoadMat("Mat_sign_medbay"));
            CreateSignQuad("Sign_EastCorridor_EastLab", root.transform, new Vector3(5.98f, 2.86f, 0f), Quaternion.Euler(0f, 90f, 0f), LoadMat("Mat_sign_eastlab"));
            CreateSignQuad("Sign_SouthExit_Airlock", root.transform, new Vector3(0f, 2.86f, -5.98f), Quaternion.Euler(0f, 180f, 0f), LoadMat("Mat_sign_airlock"));
            CreateSignQuad("Sign_StorageReturn_Hub", root.transform, new Vector3(0f, 2.86f, 10.02f), Quaternion.Euler(0f, 180f, 0f), LoadMat("Mat_sign_hub"));

            // Floor oil spills & grime stains slightly lifted (Y = 0.006m) to avoid Z-fighting
            Material oilMat = LoadMat("Mat_Decal_OilSpill");
            Material grimeMat = LoadMat("Mat_Decal_GrimeStreak");

            CreateFloorDecal("Decal_Oil_HubCenter", root.transform, new Vector3(-1.2f, 0.006f, 1.4f), 2.8f, oilMat);
            CreateFloorDecal("Decal_Oil_NorthCorr", root.transform, new Vector3(0.2f, 0.006f, 7.6f), 2.1f, oilMat);
            CreateFloorDecal("Decal_Oil_MedbayCab", root.transform, new Vector3(-17.0f, 0.006f, -2.2f), 2.6f, oilMat);
            CreateFloorDecal("Decal_Oil_EastLab", root.transform, new Vector3(13.2f, 0.006f, 1.9f), 2.7f, oilMat);
            CreateFloorDecal("Decal_Oil_Storage", root.transform, new Vector3(-0.4f, 0.006f, 14.2f), 3.0f, oilMat);

            // Wall vertical rust/water grime streaks (offset 0.03m off wall to prevent Z-fighting)
            CreateWallDecal("Decal_Grime_HubN1", root.transform, new Vector3(-2.6f, 2.0f, 5.96f), Quaternion.identity, 2.2f, 3.0f, grimeMat);
            CreateWallDecal("Decal_Grime_HubN2", root.transform, new Vector3(3.1f, 2.0f, 5.96f), Quaternion.identity, 2.5f, 3.2f, grimeMat);
            CreateWallDecal("Decal_Grime_HubW", root.transform, new Vector3(-5.96f, 2.0f, -3.4f), Quaternion.Euler(0f, -90f, 0f), 2.4f, 3.0f, grimeMat);
            CreateWallDecal("Decal_Grime_HubE", root.transform, new Vector3(5.96f, 2.0f, 3.2f), Quaternion.Euler(0f, 90f, 0f), 2.6f, 3.1f, grimeMat);
        }

        private static void CreateSignQuad(string name, Transform parent, Vector3 pos, Quaternion rot, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.layer = 0; // Default (off Environment)
            q.transform.SetParent(parent, false);
            q.transform.SetPositionAndRotation(pos, rot);
            q.transform.localScale = new Vector3(1.45f, 0.54f, 1f);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            if (mat != null) q.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateFloorDecal(string name, Transform parent, Vector3 pos, float size, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.layer = 0;
            q.transform.SetParent(parent, false);
            q.transform.SetPositionAndRotation(pos, Quaternion.Euler(90f, UnityEngine.Random.Range(0f, 360f), 0f));
            q.transform.localScale = new Vector3(size, size, 1f);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            if (mat != null) q.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateWallDecal(string name, Transform parent, Vector3 pos, Quaternion rot, float w, float h, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.layer = 0;
            q.transform.SetParent(parent, false);
            q.transform.SetPositionAndRotation(pos, rot);
            q.transform.localScale = new Vector3(w, h, 1f);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            if (mat != null) q.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Color[] HeightToNormal(float[] h, int size, float strength)
        {
            Color[] n = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (h[y * size + xp] - h[y * size + xm]) * strength;
                    float dy = (h[yp * size + x] - h[ym * size + x]) * strength;
                    Vector3 v = new Vector3(-dx, -dy, 1f).normalized;
                    n[y * size + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1f);
                }
            }
            return n;
        }

        private static void ConfigureImportedMaps(string folderPath)
        {
            ConfigureSrgbTexture(FindExisting(folderPath, "albedo.jpg", "albedo.png"), true);
            ConfigureNormalTexture(FindExisting(folderPath, "normal.png", "normal.jpg"), true);
            ConfigureLinearTexture(FindExisting(folderPath, "rough.jpg", "rough.png"), true);
            ConfigureLinearTexture(FindExisting(folderPath, "ao.jpg", "ao.png"), true);
            ConfigureLinearTexture(FindExisting(folderPath, "metal.jpg", "metal.png"), true);
        }

        private static void ConfigureSrgbTexture(string path, bool repeat)
        {
            if (string.IsNullOrEmpty(path)) return;
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.anisoLevel = 8;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }

        private static void ConfigureNormalTexture(string path, bool repeat)
        {
            if (string.IsNullOrEmpty(path)) return;
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.NormalMap;
            imp.sRGBTexture = false;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.anisoLevel = 8;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }

        private static void ConfigureLinearTexture(string path, bool repeat)
        {
            if (string.IsNullOrEmpty(path)) return;
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = false;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }

        private static string FindExisting(string folder, string a, string b)
        {
            string pa = $"{folder}/{a}";
            if (File.Exists(pa)) return pa;
            string pb = $"{folder}/{b}";
            if (File.Exists(pb)) return pb;
            return null;
        }

        private static void SavePng(string assetPath, int w, int h, Color[] pixels)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Material LoadMat(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/{name}.mat");
        }

        private static float Dist(int x1, int y1, int x2, int y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static void DrawBitmapText(Color[] px, int w, int h, string text, Color color, int scale)
        {
            const int gw = 5;
            const int gh = 7;
            int totalW = text.Length * (gw + 1) * scale - scale;
            int startX = (w - totalW) / 2;
            int startY = (h - gh * scale) / 2;

            for (int i = 0; i < text.Length; i++)
            {
                string[] rows = GetGlyph(text[i]);
                if (rows == null) continue;
                int ox = startX + i * (gw + 1) * scale;
                for (int r = 0; r < gh; r++)
                {
                    for (int c = 0; c < gw; c++)
                    {
                        if (rows[r][c] != '#') continue;
                        for (int sy = 0; sy < scale; sy++)
                        {
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int tx = ox + c * scale + sx;
                                int ty = startY + (gh - 1 - r) * scale + sy;
                                if (tx >= 0 && tx < w && ty >= 0 && ty < h)
                                {
                                    px[ty * w + tx] = color;
                                }
                            }
                        }
                    }
                }
            }
        }

        private static string[] GetGlyph(char ch)
        {
            switch (char.ToUpperInvariant(ch))
            {
                case 'A': return new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'B': return new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." };
                case 'C': return new[] { ".####", "#....", "#....", "#....", "#....", "#....", ".####" };
                case 'D': return new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." };
                case 'E': return new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" };
                case 'G': return new[] { ".####", "#....", "#....", "#.###", "#...#", "#...#", ".###." };
                case 'H': return new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" };
                case 'I': return new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" };
                case 'K': return new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" };
                case 'L': return new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" };
                case 'M': return new[] { "#...#", "##.##", "#.#.#", "#...#", "#...#", "#...#", "#...#" };
                case 'O': return new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." };
                case 'R': return new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" };
                case 'S': return new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." };
                case 'T': return new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." };
                case 'U': return new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." };
                case 'Y': return new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." };
                case '0': return new[] { ".###.", "#..##", "#.#.#", "#.#.#", "##..#", "#...#", ".###." };
                case '4': return new[] { "#...#", "#...#", "#...#", "#####", "....#", "....#", "....#" };
                case '-': return new[] { ".....", ".....", ".....", ".###.", ".....", ".....", "....." };
                case ' ': return new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." };
                default: return null;
            }
        }
    }
}
