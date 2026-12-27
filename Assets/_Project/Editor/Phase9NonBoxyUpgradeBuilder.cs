using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 9 Smart AI + True Non-Boxy AAA Visuals ($0.00 CC0 Poly Haven FBX + SSAO + Parallax + Decals + Greebling).
    /// Zero colliders added to decorative meshes; zero objects placed on Environment layer (8).
    /// </summary>
    public static class Phase9NonBoxyUpgradeBuilder
    {
        private const string Cc0Root = "Assets/_Project/Imports/PolyHaven_CC0";
        private const string MatOutDir = "Assets/_Project/Materials/PolyHaven_CC0";
        private const string DecalDir = "Assets/_Project/Textures/Generated/Decals";

        private static Material _matRustDrip;
        private static Material _matScuffDirt;
        private static Material _matGrime;
        private static Material _matOil;
        private static Material _matDarkSteel;
        private static Material _matRust;
        private static Material _matBrass;
        private static Material _matFireRed;
        private static Material _matHazard;
        private static Material _matRubber;
        private static Material _matSheet;
        private static Mesh _meshTubeArc;
        private static Mesh _meshTubeShort;
        private static Mesh _meshCone;

        private static int _cc0Instances;
        private static int _decalsAdded;
        private static int _greeblesAdded;

        [MenuItem("DeadSignal/Phase 9 - Non-Boxy CC0 + SSAO + Decals")]
        public static string BuildAll()
        {
            _cc0Instances = 0;
            _decalsAdded = 0;
            _greeblesAdded = 0;

            EnsureDir(MatOutDir);
            EnsureDir(DecalDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            LoadSharedAssets();
            string ssaoStatus = BoostURPSSAO();
            bool parallaxOk = EnableWetFloorParallax();
            string probeStatus = RefreshBoxProjectedProbes();
            SharpenDoorwayRimAndBeams();

            // Clear any previous Phase 9 container cleanly for idempotent rebuilds
            GameObject oldRoot = GameObject.Find("Level_Phase9_HeroProps");
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);
            GameObject p9Root = new GameObject("Level_Phase9_HeroProps");
            p9Root.layer = 0;

            BuildAndPlaceCC0Props(p9Root.transform);
            UpgradeFireExtinguishers();
            UpgradeHubHazardConeAndGurneys();
            AddGreeblingAndCables(p9Root.transform);
            AddGrimeAndRustDecals();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            return $"PHASE9_OK ssao={ssaoStatus} parallax={parallaxOk} probes={probeStatus} cc0Instances={_cc0Instances} decals={_decalsAdded} greebles={_greeblesAdded}";
        }

        // ------------------------------------------------------------------
        // 1. Boost URP ScreenSpaceAmbientOcclusion on PC_Renderer.asset
        // ------------------------------------------------------------------
        private static string BoostURPSSAO()
        {
            string path = "Assets/Settings/PC_Renderer.asset";
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object o in all)
            {
                if (o == null || o.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                SerializedObject so = new SerializedObject(o);
                SerializedProperty active = so.FindProperty("m_Active");
                if (active != null) active.boolValue = true;
                SerializedProperty s = so.FindProperty("m_Settings");
                if (s != null)
                {
                    SetFloat(s, "Intensity", 1.15f);
                    SetFloat(s, "DirectLightingStrength", 0.55f);
                    SetFloat(s, "Radius", 0.45f);
                    SetInt(s, "NormalSamples", 1); // Medium
                    SetInt(s, "Samples", 2);       // High (smooth cavity contact shadows)
                    SetInt(s, "BlurQuality", 1);   // Medium bilateral blur
                    SetFloat(s, "Falloff", 85f);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(o);
                AssetDatabase.SaveAssets();
                return "Active(Int=1.15,Rad=0.45,Direct=0.55)";
            }
            return "MISSING";
        }

        // ------------------------------------------------------------------
        // 2. Parallax / Height Relief on Mat_Floor_WetConcrete
        // ------------------------------------------------------------------
        private static bool EnableWetFloorParallax()
        {
            string hPath = "Assets/_Project/Textures/Generated/Floor_WetConcrete/height.png";
            if (!File.Exists(hPath)) return false;
            AssetDatabase.ImportAsset(hPath, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(hPath) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = false;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.maxTextureSize = 1024;
                imp.SaveAndReimport();
            }
            Texture2D hTex = AssetDatabase.LoadAssetAtPath<Texture2D>(hPath);
            Material floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Floor_WetConcrete.mat");
            if (floorMat == null || hTex == null) return false;

            floorMat.SetTexture("_ParallaxMap", hTex);
            floorMat.SetFloat("_Parallax", 0.028f);
            floorMat.SetFloat("_BumpScale", 1.45f);
            floorMat.SetFloat("_OcclusionStrength", 1.0f);
            floorMat.EnableKeyword("_PARALLAXMAP");
            EditorUtility.SetDirty(floorMat);

            // Also strengthen bump/relief on concrete walls slightly
            Material wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Concrete_Weathered.mat");
            if (wallMat != null && wallMat.HasProperty("_BumpScale"))
            {
                wallMat.SetFloat("_BumpScale", 1.38f);
                EditorUtility.SetDirty(wallMat);
            }
            return true;
        }

        // ------------------------------------------------------------------
        // 3. Box-Projected ReflectionProbes + Rim Lighting & Beam Depth
        // ------------------------------------------------------------------
        private static string RefreshBoxProjectedProbes()
        {
            ReflectionProbe[] probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
            int bp = 0;
            foreach (ReflectionProbe p in probes)
            {
                p.mode = ReflectionProbeMode.Realtime;
                p.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                p.boxProjection = true;
                p.resolution = 256;
                p.intensity = 1.55f;
                p.hdr = true;
                p.RenderProbe();
                EditorUtility.SetDirty(p);
                bp++;
            }
            return $"{bp}/{probes.Length}_BoxProj";
        }

        private static void SharpenDoorwayRimAndBeams()
        {
            // Subtle warm rim boost framing Hub->Storage and Hub->Medbay sightlines
            TuneLight("Light_NorthCorridor", new Color(1.00f, 0.60f, 0.22f), 11.8f, 11.8f);
            TuneLight("Light_WestCorridor_Door", new Color(0.98f, 0.56f, 0.22f), 10.6f, 11.0f);
            TuneLight("Light_EastCorridor_Keycard", new Color(1.00f, 0.18f, 0.16f), 10.8f, 10.5f);
            TuneLight("Light_PowerPanel_Amber", new Color(1.00f, 0.55f, 0.20f), 10.5f, 9.8f);

            // Slightly enrich crossed Gaussian volumetric beams around doorways
            BumpShaftAlpha("Mat_Shaft_Cool", 0.068f);
            BumpShaftAlpha("Mat_Shaft_Warm", 0.085f);
            BumpShaftAlpha("Mat_Shaft_Cyan", 0.078f);
            BumpShaftAlpha("Mat_Shaft_Green", 0.092f);
        }

        private static void TuneLight(string name, Color col, float intensity, float range)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            Light l = go.GetComponent<Light>();
            if (l == null) return;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            EditorUtility.SetDirty(l);
        }

        private static void BumpShaftAlpha(string name, float alpha)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/Hero/{name}.mat");
            if (m == null || !m.HasProperty("_BaseColor")) return;
            Color c = m.GetColor("_BaseColor");
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------
        // 4. Import & Wire CC0 Poly Haven FBX Props (Replace Boxy Primitives!)
        // ------------------------------------------------------------------
        private static void BuildAndPlaceCC0Props(Transform root)
        {
            GameObject barrel = LoadAndWireCC0("barrel_03", "barrel_03_1k.fbx", 0.90f, 0.45f);
            GameObject crate = LoadAndWireCC0("old_military_crate", "old_military_crate_1k.fbx", 0.12f, 0.30f);
            GameObject jerry = LoadAndWireCC0("metal_jerrycan", "metal_jerrycan_1k.fbx", 0.80f, 0.46f);
            GameObject cart = LoadAndWireCC0("tool_cart", "tool_cart_1k.fbx", 0.78f, 0.48f);
            GameObject box = LoadAndWireCC0("cardboard_box_01", "cardboard_box_01_1k.fbx", 0.0f, 0.18f);
            GameObject lamp = LoadAndWireCC0("caged_hanging_light", "caged_hanging_light_1k.fbx", 0.75f, 0.42f);
            GameObject scope = LoadAndWireCC0("industrial_microscope", "industrial_microscope_1k.fbx", 0.70f, 0.52f);

            // Hide boxy replaced primitives safely (keeps scene hierarchy clean & reversible)
            HideObj("Dressing_HubProps/Drum_Hub_SE1");
            HideObj("Dressing_HubProps/Drum_Hub_SE2");
            HideObj("Dressing_HubProps/Crate_Hub_SW1");
            HideObj("Dressing_HubProps/Crate_Hub_SW2");
            HideObj("Dressing_MedbayProps/Medbay_InstrumentCart");
            HideObj("Dressing_MedbayProps/Medbay_BioDrum");

            // --- MAIN HUB (true metric uniform multipliers preserving native FBX scale!) ---
            PlaceCC0("barrel_03", barrel, root, "Hub_Barrel_SE1", new Vector3(5.18f, 0f, -5.05f), 28f, 1.0f);
            PlaceCC0("barrel_03", barrel, root, "Hub_Barrel_SE2", new Vector3(4.42f, 0f, -5.22f), 142f, 0.94f);
            PlaceCC0("old_military_crate", crate, root, "Hub_Crate_SW1", new Vector3(-4.95f, 0f, -4.95f), 11f, 1.15f);
            PlaceCC0("old_military_crate", crate, root, "Hub_Crate_SW2", new Vector3(-4.92f, 0.30f, -4.92f), -14f, 0.95f);
            PlaceCC0("cardboard_box_01", box, root, "Hub_Box_SW", new Vector3(-3.95f, 0f, -5.28f), 34f, 1.10f);
            PlaceCC0("cardboard_box_01", box, root, "Hub_Box_NE", new Vector3(5.12f, 0f, 3.65f), -22f, 1.0f);
            PlaceCC0("metal_jerrycan", jerry, root, "Hub_Jerrycan_Panel", new Vector3(3.75f, 0f, -5.42f), -32f, 1.05f);
            PlaceCC0("metal_jerrycan", jerry, root, "Hub_Jerrycan_W", new Vector3(-5.42f, 0f, 2.85f), 74f, 0.96f);
            PlaceCC0("caged_hanging_light", lamp, root, "Hub_CagedLamp_Accent", new Vector3(-2.6f, 3.55f, 0.0f), 0f, 0.72f, true);

            // --- WEST MEDBAY ---
            PlaceCC0("tool_cart", cart, root, "Medbay_ToolCart", new Vector3(-11.45f, 0f, -4.15f), 14f, 0.92f);
            PlaceCC0("barrel_03", barrel, root, "Medbay_Barrel", new Vector3(-18.18f, 0f, -4.18f), 63f, 0.94f);
            PlaceCC0("cardboard_box_01", box, root, "Medbay_Box_N", new Vector3(-17.85f, 0f, 4.18f), -19f, 1.05f);
            PlaceCC0("metal_jerrycan", jerry, root, "Medbay_Jerrycan_Cab", new Vector3(-17.65f, 0f, -3.45f), 118f, 1.0f);

            // --- NORTH STORAGE ---
            PlaceCC0("barrel_03", barrel, root, "Storage_Barrel_1", new Vector3(5.12f, 0f, 17.65f), 41f, 0.98f);
            PlaceCC0("barrel_03", barrel, root, "Storage_Barrel_2", new Vector3(4.35f, 0f, 17.95f), 186f, 0.93f);
            PlaceCC0("old_military_crate", crate, root, "Storage_Crate_E", new Vector3(5.05f, 0f, 11.20f), -9f, 1.05f);
            PlaceCC0("cardboard_box_01", box, root, "Storage_Box_NW", new Vector3(-5.18f, 0f, 17.75f), 27f, 1.15f);
            PlaceCC0("metal_jerrycan", jerry, root, "Storage_Jerrycan_Bench", new Vector3(-5.25f, 0f, 14.30f), 55f, 1.0f);

            // --- EAST LAB ---
            GameObject table = GameObject.Find("Table_EastLab_Center");
            float tableTopY = 0.90f;
            if (table != null)
            {
                Renderer tr = table.GetComponent<Renderer>();
                if (tr != null) tableTopY = tr.bounds.max.y;
            }
            PlaceCC0("industrial_microscope", scope, root, "EastLab_Microscope", new Vector3(13.85f, tableTopY, 0.15f), -118f, 1.10f);
            PlaceCC0("old_military_crate", crate, root, "EastLab_Crate_SW", new Vector3(11.15f, 0f, -4.15f), 8f, 1.05f);
            PlaceCC0("barrel_03", barrel, root, "EastLab_Barrel_NW", new Vector3(11.05f, 0f, 4.05f), 95f, 0.95f);
            PlaceCC0("metal_jerrycan", jerry, root, "EastLab_Jerrycan_Con", new Vector3(16.25f, 0f, -4.25f), -42f, 1.0f);
            PlaceCC0("cardboard_box_01", box, root, "EastLab_Box_SE", new Vector3(18.05f, 0f, -4.15f), 18f, 1.05f);
        }

        private static GameObject LoadAndWireCC0(string folderId, string fbxFile, float defaultMetallic, float defaultSmoothness)
        {
            string fbxPath = $"{Cc0Root}/{folderId}/{fbxFile}";
            if (!File.Exists(fbxPath)) return null;

            // Ensure model importer is clean & generates zero colliders
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi != null)
            {
                bool dirty = false;
                if (mi.addCollider) { mi.addCollider = false; dirty = true; }
                if (mi.importCameras) { mi.importCameras = false; dirty = true; }
                if (mi.importLights) { mi.importLights = false; dirty = true; }
                if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    dirty = true;
                }
                if (dirty) mi.SaveAndReimport();
            }

            // Build dedicated URP Lit material wired to Poly Haven diff + normal + metallic/smooth
            string texDir = $"{Cc0Root}/{folderId}/textures";
            Texture2D diff = ImportTex(FindFirstFile(texDir, "_diff_"), true, false);
            Texture2D norm = ImportTex(FindFirstFile(texDir, "_nor_"), false, true);
            Texture2D metal = ImportTex(FindFirstFile(texDir, "_metal_"), false, false);
            Texture2D rough = ImportTex(FindFirstFile(texDir, "_rough_"), false, false);
            Texture2D emis = ImportTex(FindFirstFile(texDir, "_emissive_"), true, false);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            string matPath = $"{MatOutDir}/Mat_CC0_{folderId}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = lit;

            mat.SetColor("_BaseColor", new Color(0.88f, 0.88f, 0.90f, 1f));
            if (diff != null) mat.SetTexture("_BaseMap", diff);
            if (norm != null)
            {
                mat.SetTexture("_BumpMap", norm);
                mat.SetFloat("_BumpScale", 1.15f);
                mat.EnableKeyword("_NORMALMAP");
            }
            // Convert rough/metal sensibly without blowing up EXR readbacks
            mat.SetFloat("_Metallic", metal != null ? defaultMetallic : 0.0f);
            mat.SetFloat("_Smoothness", defaultSmoothness);
            if (emis != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", emis);
                mat.SetColor("_EmissionColor", new Color(1.0f, 0.72f, 0.36f) * 2.1f);
            }
            EditorUtility.SetDirty(mat);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab != null)
            {
                _cc0MatCache[folderId] = mat;
            }
            return prefab;
        }

        private static readonly Dictionary<string, Material> _cc0MatCache = new Dictionary<string, Material>();

        private static void PlaceCC0(string folderId, GameObject asset, Transform parent, string name, Vector3 groundPos, float yawDeg, float uniformScale, bool hangFromCeiling = false)
        {
            if (asset == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = name;
            // Preserve native FBX cm-to-meter scale AND Blender Z-up root rotation (e.g. -90, 0, 0)!
            Vector3 nativeScale = inst.transform.localScale;
            Quaternion nativeRot = inst.transform.localRotation;
            inst.transform.SetParent(parent, true);
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f) * nativeRot;
            inst.transform.localScale = nativeScale * uniformScale;

            // On old_military_crate, hide variant "_b" (open crate) so each instance is one crisp closed crate
            if (folderId == "old_military_crate")
            {
                foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
                {
                    if (t != inst.transform && t.name.EndsWith("_b")) t.gameObject.SetActive(false);
                }
            }

            // Strip any accidental colliders & force layer Default (0)
            foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
            Material mat = _cc0MatCache.ContainsKey(folderId) ? _cc0MatCache[folderId] : null;
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 0;
                MeshRenderer mr = t.GetComponent<MeshRenderer>();
                if (mr != null && mat != null)
                {
                    Material[] mats = new Material[mr.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    mr.sharedMaterials = mats;
                }
            }

            // Snap bottom (or top for ceiling lamp) cleanly using exact world renderer bounds!
            Bounds b = default;
            bool hasBounds = false;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (!hasBounds) { b = r.bounds; hasBounds = true; }
                else b.Encapsulate(r.bounds);
            }
            if (hasBounds)
            {
                float liftY = hangFromCeiling ? (groundPos.y - b.max.y) : (groundPos.y - b.min.y);
                inst.transform.position = new Vector3(groundPos.x, inst.transform.position.y + liftY, groundPos.z);
            }
            else
            {
                inst.transform.position = groundPos;
            }
            _cc0Instances++;
        }

        // ------------------------------------------------------------------
        // 5. Upgrade Boxy Primitive Props (Extinguishers, HazardCone, Gurneys)
        // ------------------------------------------------------------------
        private static void UpgradeFireExtinguishers()
        {
            string[] exts = { "Ext_Hub_W", "Ext_NorthCorr", "Ext_Medbay", "Ext_EastLab" };
            foreach (string name in exts)
            {
                GameObject go = GameObject.Find($"Dressing_CorridorDetails/{name}");
                if (go == null) continue;
                for (int i = go.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(go.transform.GetChild(i).gameObject);

                // Multi-part rounded fire extinguisher with dome, brass valve, hose, gauge & wall bracket
                Cyl("TankBody", go.transform, new Vector3(0f, 0f, 0f), new Vector3(0.16f, 0.24f, 0.16f), Quaternion.identity, _matFireRed);
                Sphere("TankDome", go.transform, new Vector3(0f, 0.23f, 0f), new Vector3(0.16f, 0.12f, 0.16f), _matFireRed);
                Cyl("TankFoot", go.transform, new Vector3(0f, -0.24f, 0f), new Vector3(0.168f, 0.025f, 0.168f), Quaternion.identity, _matDarkSteel);
                Cyl("ValveNeck", go.transform, new Vector3(0f, 0.31f, 0f), new Vector3(0.055f, 0.035f, 0.055f), Quaternion.identity, _matBrass);
                Box("TriggerLever", go.transform, new Vector3(0.03f, 0.35f, 0f), new Vector3(0.11f, 0.018f, 0.028f), Quaternion.Euler(0f, 0f, -14f), _matDarkSteel);
                Box("CarryHandle", go.transform, new Vector3(-0.04f, 0.33f, 0f), new Vector3(0.09f, 0.016f, 0.028f), Quaternion.identity, _matDarkSteel);
                MeshPart("Hose", go.transform, _meshTubeShort, new Vector3(0.05f, 0.27f, 0.04f), Vector3.one * 0.72f, Quaternion.Euler(0f, -65f, 12f), _matRubber);
                Box("StrapTop", go.transform, new Vector3(0f, 0.10f, -0.02f), new Vector3(0.18f, 0.025f, 0.17f), Quaternion.identity, _matDarkSteel);
                Box("StrapBot", go.transform, new Vector3(0f, -0.10f, -0.02f), new Vector3(0.18f, 0.025f, 0.17f), Quaternion.identity, _matDarkSteel);
                Box("HazardLabel", go.transform, new Vector3(0f, 0.04f, 0.082f), new Vector3(0.08f, 0.14f, 0.008f), Quaternion.identity, _matHazard);
                _greeblesAdded += 10;
            }
        }

        private static void UpgradeHubHazardConeAndGurneys()
        {
            // Upgrade tipped hazard cone into tapered conical silhouette + beveled square rubber base
            GameObject cone = GameObject.Find("Dressing_HubProps/HazardCone_Tipped");
            if (cone != null)
            {
                MeshRenderer mr = cone.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
                for (int i = cone.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(cone.transform.GetChild(i).gameObject);
                cone.transform.localScale = Vector3.one;
                cone.transform.position = new Vector3(-2.10f, 0.14f, 1.95f);
                cone.transform.rotation = Quaternion.Euler(78f, 34f, 12f);

                Box("BaseRubber", cone.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.32f, 0.035f, 0.32f), Quaternion.identity, _matRubber);
                MeshPart("ConeBody", cone.transform, _meshCone, new Vector3(0f, 0.24f, 0f), new Vector3(0.105f, 0.42f, 0.105f), Quaternion.identity, _matHazard);
                _greeblesAdded += 2;
            }

            // Slight organic asymmetry & curved tubular push-handles on Medbay gurneys
            string[] gurneys = { "Dressing_MedbayProps/Gurney_Detail_1", "Dressing_MedbayProps/Gurney_Detail_2" };
            float[] yaws = { 2.8f, -3.4f };
            for (int i = 0; i < gurneys.Length; i++)
            {
                GameObject g = GameObject.Find(gurneys[i]);
                if (g == null) continue;
                g.transform.localRotation = Quaternion.Euler(0f, yaws[i], 0f);
                Transform old = g.transform.Find("Gurney_Greebles");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                GameObject gg = new GameObject("Gurney_Greebles");
                gg.layer = 0;
                gg.transform.SetParent(g.transform, false);

                // Tubular rounded push-rails & bolted corner casters + crumpled sheet lip
                Cyl("RailEnd_1", gg.transform, new Vector3(-0.98f, 0.88f, 0f), new Vector3(0.038f, 0.42f, 0.038f), Quaternion.Euler(90f, 0f, 0f), _matDarkSteel);
                Cyl("RailPostL_1", gg.transform, new Vector3(-0.98f, 0.78f, -0.38f), new Vector3(0.036f, 0.12f, 0.036f), Quaternion.identity, _matDarkSteel);
                Cyl("RailPostR_1", gg.transform, new Vector3(-0.98f, 0.78f, 0.38f), new Vector3(0.036f, 0.12f, 0.036f), Quaternion.identity, _matDarkSteel);
                Cyl("RailEnd_2", gg.transform, new Vector3(0.98f, 0.84f, 0f), new Vector3(0.038f, 0.42f, 0.038f), Quaternion.Euler(90f, 0f, 0f), _matDarkSteel);
                Sphere("PillowSoft", gg.transform, new Vector3(-0.62f, 0.77f, 0f), new Vector3(0.36f, 0.13f, 0.54f), _matSheet);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        Cyl($"Wheel_{sx}_{sz}", gg.transform, new Vector3(sx * 0.80f, 0.06f, sz * 0.36f), new Vector3(0.11f, 0.03f, 0.11f), Quaternion.Euler(0f, 0f, 90f), _matRubber);
                _greeblesAdded += 9;
            }
        }

        // ------------------------------------------------------------------
        // 6. Extra Greebling: Hanging Cables, Conduit Clamps, Hazard Tape
        // ------------------------------------------------------------------
        private static void AddGreeblingAndCables(Transform root)
        {
            GameObject grp = new GameObject("Greebles_And_Cables");
            grp.layer = 0;
            grp.transform.SetParent(root, false);

            // Overhead sagging hydraulic cables framing doorway sightlines
            MeshPart("Cable_HubN1", grp.transform, _meshTubeArc, new Vector3(-1.15f, 3.38f, 5.75f), new Vector3(1.4f, 1.0f, 1.2f), Quaternion.Euler(0f, 90f, 0f), _matRubber);
            MeshPart("Cable_HubN2", grp.transform, _meshTubeArc, new Vector3(1.25f, 3.30f, 5.82f), new Vector3(1.2f, 1.3f, 1.1f), Quaternion.Euler(0f, -82f, 0f), _matRubber);
            MeshPart("Cable_NorthCorr", grp.transform, _meshTubeArc, new Vector3(-1.35f, 3.22f, 8.3f), new Vector3(1.0f, 0.9f, 1.4f), Quaternion.Euler(0f, 0f, 0f), _matRubber);
            MeshPart("Cable_MedbayCab", grp.transform, _meshTubeArc, new Vector3(-18.55f, 3.20f, -2.1f), new Vector3(1.4f, 1.5f, 1.2f), Quaternion.Euler(0f, 12f, 0f), _matRubber);
            MeshPart("Cable_EastPod1", grp.transform, _meshTubeArc, new Vector3(17.15f, 3.12f, -2.45f), new Vector3(1.5f, 1.9f, 1.5f), Quaternion.Euler(0f, 138f, 0f), _matRubber);
            MeshPart("Cable_EastPod2", grp.transform, _meshTubeArc, new Vector3(16.85f, 2.95f, -3.20f), new Vector3(1.8f, 1.7f, 1.8f), Quaternion.Euler(0f, 108f, 0f), _matRubber);
            _greeblesAdded += 6;

            // Conduit clamps hugging PowerPanel vertical pipes
            for (int c = 0; c < 3; c++)
            {
                float cy = 2.05f + c * 0.48f;
                Box($"Clamp_PPL_{c}", grp.transform, new Vector3(2.50f, cy, -5.86f), new Vector3(0.15f, 0.045f, 0.14f), Quaternion.identity, _matDarkSteel);
                Box($"Clamp_PPR_{c}", grp.transform, new Vector3(3.10f, cy, -5.86f), new Vector3(0.15f, 0.045f, 0.14f), Quaternion.identity, _matDarkSteel);
                _greeblesAdded += 2;
            }

            // Hazard tape floor framing strips around PowerPanel & CrowbarCabinet & East Lab Pod
            Box("Tape_PanelFront", grp.transform, new Vector3(2.80f, 0.008f, -5.05f), new Vector3(1.55f, 0.008f, 0.09f), Quaternion.Euler(0f, 1.2f, 0f), _matHazard);
            Box("Tape_MedbayCab", grp.transform, new Vector3(-17.85f, 0.008f, -2.50f), new Vector3(0.09f, 0.008f, 1.48f), Quaternion.Euler(0f, -1.5f, 0f), _matHazard);
            Box("Tape_EastLabPod", grp.transform, new Vector3(16.75f, 0.008f, -2.50f), new Vector3(0.09f, 0.008f, 2.05f), Quaternion.Euler(0f, 2.0f, 0f), _matHazard);
            _greeblesAdded += 3;

            // Bolted wall brackets / junction box trim near Storage doorway
            Box("Plate_Hub_NL", grp.transform, new Vector3(-1.32f, 1.45f, 5.95f), new Vector3(0.28f, 0.42f, 0.05f), Quaternion.identity, _matRust);
            Box("Plate_Hub_NR", grp.transform, new Vector3(1.32f, 0.85f, 5.95f), new Vector3(0.24f, 0.24f, 0.05f), Quaternion.identity, _matDarkSteel);
            _greeblesAdded += 2;
        }

        // ------------------------------------------------------------------
        // 7. Alpha-Blended Rust Drips, Scuffs, Oil & Water-Leak Decals
        // ------------------------------------------------------------------
        private static void AddGrimeAndRustDecals()
        {
            GameObject decRoot = GameObject.Find("Level_SignageAndDecals");
            if (decRoot == null) { decRoot = new GameObject("Level_SignageAndDecals"); decRoot.layer = 0; }
            Transform old = decRoot.transform.Find("Decals_Phase9");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject grp = new GameObject("Decals_Phase9");
            grp.layer = 0;
            grp.transform.SetParent(decRoot.transform, false);

            // Wall rust-drip & water-leak streaks offset cleanly 0.04m from inner wall surfaces (no Z-fighting!)
            Decal("D_Rust_PanelL", grp.transform, new Vector3(2.15f, 1.75f, -5.95f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.1f, 2.6f, 1f), _matRustDrip);
            Decal("D_Rust_PanelR", grp.transform, new Vector3(3.45f, 1.55f, -5.95f), Quaternion.Euler(0f, 180f, 0f), new Vector3(0.95f, 2.2f, 1f), _matRustDrip);
            Decal("D_Rust_HubExitL", grp.transform, new Vector3(-1.45f, 1.60f, -5.95f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.2f, 2.5f, 1f), _matGrime);
            Decal("D_Rust_HubNL", grp.transform, new Vector3(-2.15f, 1.85f, 5.95f), Quaternion.identity, new Vector3(1.4f, 2.8f, 1f), _matRustDrip);
            Decal("D_Rust_HubNR", grp.transform, new Vector3(2.15f, 1.70f, 5.95f), Quaternion.identity, new Vector3(1.3f, 2.4f, 1f), _matGrime);
            Decal("D_Rust_NCorrW", grp.transform, new Vector3(-1.45f, 1.50f, 7.60f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.8f, 2.6f, 1f), _matRustDrip);
            Decal("D_Rust_NCorrE", grp.transform, new Vector3(1.45f, 1.40f, 8.20f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.7f, 2.4f, 1f), _matGrime);
            Decal("D_Rust_MedCab", grp.transform, new Vector3(-18.95f, 1.45f, -1.65f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.6f, 2.7f, 1f), _matRustDrip);
            Decal("D_Rust_MedW", grp.transform, new Vector3(-18.95f, 1.65f, 1.25f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.8f, 2.6f, 1f), _matGrime);
            Decal("D_Rust_EastPod", grp.transform, new Vector3(18.95f, 1.75f, -2.10f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.9f, 2.8f, 1f), _matRustDrip);
            Decal("D_Rust_EastCon", grp.transform, new Vector3(14.50f, 1.50f, -4.95f), Quaternion.Euler(0f, 180f, 0f), new Vector3(2.2f, 2.5f, 1f), _matGrime);
            Decal("D_Rust_StorN", grp.transform, new Vector3(0.0f, 1.65f, 18.95f), Quaternion.identity, new Vector3(2.4f, 2.6f, 1f), _matGrime);

            // Floor scuffs, oil leaks, and boot grime along thresholds, lockers, Panel & Cabinet (Y = 0.014m)
            Decal("D_Floor_Panel", grp.transform, new Vector3(2.75f, 0.014f, -4.75f), Quaternion.Euler(90f, 14f, 0f), new Vector3(2.2f, 1.8f, 1f), _matScuffDirt);
            Decal("D_Floor_ExitDoor", grp.transform, new Vector3(0.0f, 0.014f, -5.25f), Quaternion.Euler(90f, -8f, 0f), new Vector3(2.3f, 1.6f, 1f), _matScuffDirt);
            Decal("D_Floor_HubLocker", grp.transform, new Vector3(4.55f, 0.014f, 4.15f), Quaternion.Euler(90f, 35f, 0f), new Vector3(1.9f, 1.9f, 1f), _matScuffDirt);
            Decal("D_Floor_HubBarrel", grp.transform, new Vector3(4.75f, 0.015f, -4.95f), Quaternion.Euler(90f, 70f, 0f), new Vector3(2.4f, 2.2f, 1f), _matOil);
            Decal("D_Floor_MedCab", grp.transform, new Vector3(-17.45f, 0.014f, -2.55f), Quaternion.Euler(90f, -24f, 0f), new Vector3(2.4f, 2.0f, 1f), _matScuffDirt);
            Decal("D_Floor_EastPod", grp.transform, new Vector3(16.65f, 0.015f, -2.35f), Quaternion.Euler(90f, 48f, 0f), new Vector3(2.5f, 2.3f, 1f), _matOil);
            Decal("D_Floor_NCorr", grp.transform, new Vector3(-0.15f, 0.014f, 6.45f), Quaternion.Euler(90f, 5f, 0f), new Vector3(2.0f, 2.2f, 1f), _matScuffDirt);
        }

        private static void Decal(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            if (mat == null) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            _decalsAdded++;
        }

        // ------------------------------------------------------------------
        // Asset Loading & Procedural Decal Texture Synthesis
        // ------------------------------------------------------------------
        private static void LoadSharedAssets()
        {
            _matGrime = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Decal_GrimeStreak.mat");
            _matOil = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Decal_OilSpill.mat");
            _matDarkSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Prop_DarkSteel.mat");
            _matRust = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
            _matBrass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Hero/Mat_Hero_Brass.mat");
            _matFireRed = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Prop_FireRed.mat");
            _matHazard = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HazardStripe.mat");
            _matRubber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Hero/Mat_Hero_RubberCable.mat");
            _matSheet = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Prop_MedSheet.mat");

            _meshTubeArc = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Models/Generated/Mesh_TubeArc.asset");
            _meshTubeShort = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Models/Generated/Mesh_TubeArcShort.asset");

            // Smooth tapered cone mesh for hazard cone
            string conePath = "Assets/_Project/Models/Generated/Mesh_HazardCone.asset";
            _meshCone = AssetDatabase.LoadAssetAtPath<Mesh>(conePath);
            if (_meshCone == null)
            {
                _meshCone = BuildTaperedCone(0.03f, 1.0f, 1.0f, 18);
                AssetDatabase.CreateAsset(_meshCone, conePath);
            }

            // Generate 2 new subtle alpha-blended grime/scuff decals
            Texture2D tRust = WriteDecalTex("decal_rust_drip.png", GenRustDripTex(256, 256));
            Texture2D tScuff = WriteDecalTex("decal_scuff_dirt.png", GenScuffDirtTex(256, 256));
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            _matRustDrip = MakeDecalMat(unlit, "Mat_Decal_RustDrip", tRust, new Color(0.46f, 0.19f, 0.08f, 0.68f));
            _matScuffDirt = MakeDecalMat(unlit, "Mat_Decal_ScuffDirt", tScuff, new Color(0.06f, 0.055f, 0.05f, 0.64f));
        }

        private static Texture2D GenRustDripTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float edge = Mathf.Sin(nx * Mathf.PI);
                    float streak = Mathf.PerlinNoise(nx * 18f, ny * 2.2f);
                    float patch = Mathf.PerlinNoise(nx * 6f + 4f, ny * 7f + 2f);
                    float topFade = Mathf.SmoothStep(0f, 1f, ny);
                    float a = Mathf.Clamp01((streak * 0.72f + patch * 0.48f - 0.42f) * 2.1f) * edge * topFade;
                    tex.SetPixel(x, y, new Color(0.55f + patch * 0.25f, 0.22f + patch * 0.12f, 0.10f, a * 0.72f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenScuffDirtTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(0.5f, 0.5f);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float d = Mathf.Clamp01(Vector2.Distance(new Vector2(nx, ny), c) * 2f);
                    float n = Mathf.PerlinNoise(nx * 10f + 1.3f, ny * 10f + 5.7f) * 0.65f + Mathf.PerlinNoise(nx * 24f, ny * 24f) * 0.35f;
                    float a = Mathf.Clamp01((1f - d * d) * (n * 1.4f - 0.28f));
                    tex.SetPixel(x, y, new Color(0.14f, 0.13f, 0.11f, a * 0.62f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D WriteDecalTex(string filename, Texture2D tex)
        {
            string path = $"{DecalDir}/{filename}";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = true;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material MakeDecalMat(Shader unlit, string name, Texture2D tex, Color col)
        {
            string path = $"{MatOutDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(unlit); AssetDatabase.CreateAsset(m, path); }
            else m.shader = unlit;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Texture2D ImportTex(string path, bool sRgb, bool isNormal)
        {
            if (string.IsNullOrEmpty(path)) return null;
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                bool dirty = false;
                TextureImporterType targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != targetType) { imp.textureType = targetType; dirty = true; }
                if (!isNormal && imp.sRGBTexture != sRgb) { imp.sRGBTexture = sRgb; dirty = true; }
                if (imp.maxTextureSize > 1024) { imp.maxTextureSize = 1024; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static string FindFirstFile(string dir, string token)
        {
            if (!Directory.Exists(dir)) return null;
            foreach (string f in Directory.GetFiles(dir))
            {
                if (f.EndsWith(".meta")) continue;
                if (Path.GetFileName(f).Contains(token)) return f.Replace("\\", "/");
            }
            return null;
        }

        private static Mesh BuildTaperedCone(float rTop, float rBot, float h, int segs)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float a = u * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * rTop, 0f, Mathf.Sin(a) * rTop));
                uvs.Add(new Vector2(u, 1f));
                verts.Add(new Vector3(Mathf.Cos(a) * rBot, -h, Mathf.Sin(a) * rBot));
                uvs.Add(new Vector2(u, 0f));
            }
            for (int i = 0; i < segs; i++)
            {
                int k = i * 2;
                tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
                tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 3);
            }
            Mesh m = new Mesh { name = "Mesh_HazardCone" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static void HideObj(string path)
        {
            GameObject go = GameObject.Find(path);
            if (go != null) go.SetActive(false);
        }

        private static void EnsureDir(string dir)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        private static void SetFloat(SerializedProperty parent, string name, float val)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = val;
        }

        private static void SetInt(SerializedProperty parent, string name, int val)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null) p.intValue = val;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scl, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scl;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scl, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scl;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scl, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name; go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scl;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MeshPart(string name, Transform parent, Mesh mesh, Vector3 pos, Vector3 scl, Quaternion rot, Material mat)
        {
            if (mesh == null) return null;
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scl;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
