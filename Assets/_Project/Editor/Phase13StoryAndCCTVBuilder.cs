using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using DeadSignal.Gameplay;
using DeadSignal.Horror;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 13: 5 Environmental Storytelling Beats, 2 Live Throttled CCTV Feeds,
    /// 4 Rotating Ceiling Fans, Exit Freight Shaft, Shattered Lab Glass & Corridor Verticality.
    /// Zero colliders added; zero decorative objects on Environment layer (8).
    /// </summary>
    public static class Phase13StoryAndCCTVBuilder
    {
        private const string P13Root = "Assets/_Project/Imports/PolyHaven_P13";
        private const string MatDir = "Assets/_Project/Materials/Phase13_CC0";
        private const string TexDir = "Assets/_Project/Textures/Generated/Phase13";
        private static readonly Dictionary<string, GameObject> _cache = new Dictionary<string, GameObject>();
        private static int _placed;

        [MenuItem("DeadSignal/Phase 13 - Storytelling, CCTV & Verticality")]
        public static string BuildAll()
        {
            _cache.Clear();
            _placed = 0;
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(TexDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject old = GameObject.Find("Level_Phase13_Story");
            if (old != null) Object.DestroyImmediate(old);
            GameObject root = new GameObject("Level_Phase13_Story");
            root.layer = 0;

            Material dragMat = CreateSoftDecalMat("decal_drag_smear.png", new Color(0.24f, 0.05f, 0.04f, 0.58f), false);
            Material bootMat = CreateSoftDecalMat("decal_boot_mud.png", new Color(0.08f, 0.07f, 0.06f, 0.52f), true);
            Material shardMat = CreateGlassShardMat();
            Material scratchMat = CreateTallyDecalMat();
            Material rustMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
            Material hazMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HazardStripe.mat");
            Material darkSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Hero/Mat_Prop_DarkSteel.mat") ?? rustMat;

            // 1. HUB BREACH ZONE (barrier pointing toward West Medbay + wrench + notebook + mud smear)
            PlaceFit("concrete_road_barrier", root.transform, "Story_Hub_Barrier", new Vector3(-3.85f, 0f, -1.65f), 1.45f, 118f);
            PlaceFit("pipe_wrench", root.transform, "Story_Hub_Wrench", new Vector3(-2.65f, 0f, -0.95f), 0.42f, 46f);
            PlaceFit("binder_notebook", root.transform, "Story_Hub_Notebook", new Vector3(-2.95f, 0f, -1.25f), 0.30f, -24f);
            MakeFloorDecal(root.transform, "Decal_Hub_MudTrail", new Vector3(-3.1f, 0.008f, -0.2f), new Vector2(2.6f, 1.0f), 12f, bootMat);

            // 2. MEDBAY STRUGGLE (drag smear Bed2 -> CrowbarCabinet + scattered tools + locker 2 scratches)
            MakeFloorDecal(root.transform, "Decal_Medbay_DragSmear", new Vector3(-16.1f, 0.009f, -2.25f), new Vector2(4.2f, 0.95f), 6f, dragMat);
            PlaceFit("pipe_wrench", root.transform, "Story_Medbay_Wrench", new Vector3(-15.0f, 0f, -1.6f), 0.38f, 112f);
            PlaceFit("stationery_supplies", root.transform, "Story_Medbay_Papers", new Vector3(-16.65f, 0.858f, 2.58f), 0.32f, 8f);
            // Scratched warning tally inside HidingLocker_2_Medbay
            GameObject l2 = GameObject.Find("HidingLocker_2_Medbay");
            if (l2 != null)
            {
                Transform inner = l2.transform.Find("Locker_Scratches");
                if (inner != null) Object.DestroyImmediate(inner.gameObject);
                GameObject sc = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sc.name = "Locker_Scratches";
                Object.DestroyImmediate(sc.GetComponent<Collider>());
                sc.layer = 0;
                sc.transform.SetParent(l2.transform, false);
                sc.transform.localPosition = new Vector3(0.30f, 1.32f, 0.0f);
                sc.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                sc.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
                sc.GetComponent<Renderer>().sharedMaterial = scratchMat;
            }

            // 3. NORTH STORAGE LOCKDOWN (welded hatch barricade + rations beside workbench)
            GameObject bar = new GameObject("Story_Storage_HatchBarricade");
            bar.transform.SetParent(root.transform, false);
            bar.transform.position = new Vector3(-5.82f, 0f, 11.9f);
            MakeBox(bar.transform, "Hatch_Plate", new Vector3(0f, 1.05f, 0f), new Vector3(0.08f, 2.0f, 1.35f), darkSteel);
            MakeBox(bar.transform, "Hatch_Cross1", new Vector3(0.06f, 1.35f, 0f), new Vector3(0.06f, 0.14f, 1.48f), hazMat, 22f);
            MakeBox(bar.transform, "Hatch_Cross2", new Vector3(0.06f, 0.72f, 0f), new Vector3(0.06f, 0.14f, 1.48f), hazMat, -18f);
            PlaceFit("wooden_crate_02", root.transform, "Story_Storage_Crate", new Vector3(-3.35f, 0f, 15.85f), 0.72f, 14f);
            PlaceFit("long_life_food", root.transform, "Story_Storage_Rations1", new Vector3(-3.40f, 0.50f, 15.82f), 0.24f, -15f);
            PlaceFit("screwdriver", root.transform, "Story_Storage_Driver", new Vector3(-4.22f, 0.858f, 15.18f), 0.28f, 64f);

            // 4. EAST LAB FAILURE (shattered containment glass shards + spilled jars + red quarantine binder)
            PlaceFit("plastic_container", root.transform, "Story_EastLab_Reagent1", new Vector3(16.65f, 0f, -1.55f), 0.36f, 38f);
            PlaceFit("binder_notebook", root.transform, "Story_EastLab_Binder", new Vector3(13.68f, 0.858f, -0.45f), 0.30f, -18f);
            GameObject shards = new GameObject("Story_EastLab_GlassShards");
            shards.transform.SetParent(root.transform, false);
            shards.transform.position = new Vector3(17.2f, 0.008f, -2.1f);
            var rng = new System.Random(13);
            for (int i = 0; i < 22; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 0.25f + (float)rng.NextDouble() * 1.45f;
                GameObject sh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sh.name = $"Shard_{i}";
                Object.DestroyImmediate(sh.GetComponent<Collider>());
                sh.layer = 0;
                sh.transform.SetParent(shards.transform, false);
                sh.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0.006f, Mathf.Sin(a) * r);
                sh.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                sh.transform.localScale = new Vector3(0.05f + (float)rng.NextDouble() * 0.14f, 0.008f, 0.03f + (float)rng.NextDouble() * 0.09f);
                sh.GetComponent<Renderer>().sharedMaterial = shardMat;
            }

            // 5. EXIT AIRLOCK FREIGHT SHAFT (visible beyond green wire-glass ExitDoor!)
            GameObject shaft = new GameObject("Story_ExitFreightShaft");
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.position = new Vector3(0f, 0f, -8.8f);
            MakeBox(shaft.transform, "Shaft_BackBulkhead", new Vector3(0f, 1.8f, -2.0f), new Vector3(3.4f, 3.6f, 0.12f), darkSteel);
            for (int i = -1; i <= 1; i++)
            {
                MakeBox(shaft.transform, $"Shaft_GuideRail_{i}", new Vector3(i * 1.15f, 1.8f, -1.88f), new Vector3(0.12f, 3.6f, 0.18f), rustMat);
            }
            MakeBox(shaft.transform, "Shaft_HazardBeam", new Vector3(0f, 0.45f, -1.85f), new Vector3(3.0f, 0.24f, 0.08f), hazMat);

            // 6. 2 LIVE DIEGETIC CCTV SECURITY MONITOR STATIONS (320x180, 9 Hz, NO AudioListener!)
            BuildCCTVStation(root.transform, "CCTV_Hub_NorthFeed",
                new Vector3(4.35f, 0.0f, 2.35f), Quaternion.Euler(0f, -142f, 0f),
                new Vector3(0.0f, 2.75f, 5.20f), new Vector3(0.0f, 1.15f, 11.20f),
                new Color(0.52f, 1.0f, 0.72f), darkSteel);
            BuildCCTVStation(root.transform, "CCTV_EastLab_MedbayFeed",
                new Vector3(14.50f, 0.90f, -4.15f), Quaternion.Euler(0f, 0f, 0f),
                new Vector3(-6.20f, 2.70f, 0.0f), new Vector3(-13.50f, 1.10f, 0.0f),
                new Color(1.0f, 0.76f, 0.36f), darkSteel, deskMounted: true);

            // 7. 4 SLOWLY ROTATING OVERHEAD CEILING FANS (Y = 3.40 m, clear of 2.12 m Stalker!)
            PlaceCeilingFan(root.transform, "Fan_Hub", new Vector3(0.0f, 3.46f, 0.0f), 32f);
            PlaceCeilingFan(root.transform, "Fan_Medbay", new Vector3(-14.5f, 3.46f, 0.0f), -26f);
            PlaceCeilingFan(root.transform, "Fan_Storage", new Vector3(0.0f, 3.46f, 14.5f), 28f);
            PlaceCeilingFan(root.transform, "Fan_EastLab", new Vector3(14.5f, 3.46f, 0.0f), -36f);

            // 8. CORRIDOR VERTICALITY (floor drain grates + overhead conduit gusset brackets)
            Material grateMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Grate_Industrial.mat") ?? darkSteel;
            Vector3[] drains = {
                new Vector3(0f, 0.008f, 7.9f), new Vector3(-8.0f, 0.008f, 0f),
                new Vector3(8.0f, 0.008f, 0f), new Vector3(-14.5f, 0.008f, 14.5f),
                new Vector3(14.5f, 0.008f, 14.5f)
            };
            for (int i = 0; i < drains.Length; i++)
            {
                MakeBox(root.transform, $"FloorDrain_{i}", drains[i], new Vector3(0.95f, 0.014f, 0.42f), grateMat);
            }

            // Refresh ReflectionProbes
            foreach (var pr in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
            {
                pr.RenderProbe();
                EditorUtility.SetDirty(pr);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            string audit = RunDoorwayAndColliderAudit(root);
            return $"PHASE13_OK placed={_placed} cctv=2 fans=4 {audit}";
        }

        private static void BuildCCTVStation(Transform parent, string name, Vector3 pos, Quaternion rot,
            Vector3 camPos, Vector3 camLookAt, Color tint, Material chassisMat, bool deskMounted = false)
        {
            GameObject st = new GameObject(name);
            st.transform.SetParent(parent, false);
            st.transform.SetPositionAndRotation(pos, rot);
            st.layer = 0;

            float screenY = deskMounted ? 0.56f : 1.38f;
            if (!deskMounted)
            {
                // Industrial steel stand pedestal (collider-free)
                MakeBox(st.transform, "Stand_Base", new Vector3(0f, 0.04f, 0f), new Vector3(0.76f, 0.08f, 0.58f), chassisMat);
                MakeBox(st.transform, "Stand_LegL", new Vector3(-0.30f, 0.54f, 0f), new Vector3(0.08f, 1.0f, 0.12f), chassisMat);
                MakeBox(st.transform, "Stand_LegR", new Vector3(0.30f, 0.54f, 0f), new Vector3(0.08f, 1.0f, 0.12f), chassisMat);
                MakeBox(st.transform, "Stand_Shelf", new Vector3(0f, 1.02f, 0f), new Vector3(0.84f, 0.06f, 0.52f), chassisMat);
            }

            // Thick CRT monitor housing bezel
            MakeBox(st.transform, "CRT_Housing", new Vector3(0f, screenY, -0.14f), new Vector3(0.72f, 0.46f, 0.30f), chassisMat);
            MakeBox(st.transform, "CRT_BezelTop", new Vector3(0f, screenY + 0.22f, 0.02f), new Vector3(0.74f, 0.04f, 0.06f), chassisMat);
            MakeBox(st.transform, "CRT_BezelBot", new Vector3(0f, screenY - 0.22f, 0.02f), new Vector3(0.74f, 0.04f, 0.06f), chassisMat);

            // Screen quad using DeadSignal/CRTMonitorScanline
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CRT_Screen";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.layer = 0;
            quad.transform.SetParent(st.transform, false);
            quad.transform.localPosition = new Vector3(0f, screenY, 0.015f);
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            quad.transform.localScale = new Vector3(0.64f, 0.38f, 1f);
            Shader crtShader = Shader.Find("DeadSignal/CRTMonitorScanline");
            Material crtMat = new Material(crtShader != null ? crtShader : Shader.Find("Universal Render Pipeline/Unlit"));
            crtMat.SetColor("_Tint", tint);
            string matPath = $"{MatDir}/Mat_CRT_{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null) AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(crtMat, matPath);
            quad.GetComponent<Renderer>().sharedMaterial = crtMat;

            // Subtle monitor glow light
            GameObject gl = new GameObject("CRT_Glow");
            gl.transform.SetParent(st.transform, false);
            gl.transform.localPosition = new Vector3(0f, screenY, 0.35f);
            Light l = gl.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = tint;
            l.intensity = 1.25f;
            l.range = 3.2f;
            l.shadows = LightShadows.None;

            // Dedicated CCTV camera (enabled=false, NO AudioListener!)
            GameObject camGO = new GameObject($"Cam_{name}");
            camGO.transform.SetParent(parent, false);
            camGO.transform.position = camPos;
            camGO.transform.rotation = Quaternion.LookRotation((camLookAt - camPos).normalized, Vector3.up);
            Camera cam = camGO.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 24f;
            cam.allowMSAA = false;
            cam.allowHDR = false;

            var feed = st.AddComponent<SecurityMonitorFeed>();
            SerializedObject so = new SerializedObject(feed);
            so.FindProperty("cctvCamera").objectReferenceValue = cam;
            so.FindProperty("screenRenderer").objectReferenceValue = quad.GetComponent<Renderer>();
            so.FindProperty("phosphorTint").colorValue = tint;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feed);
        }

        private static void PlaceCeilingFan(Transform parent, string name, Vector3 pos, float speed)
        {
            GameObject w = PlaceFit("ceiling_fan", parent, name, pos, 1.35f, 0f, false);
            if (w == null) return;
            // Seat top cleanly at ceiling Y = 3.58
            Bounds b = CalcBounds(w);
            w.transform.position += Vector3.up * (3.58f - b.max.y);
            var rf = w.AddComponent<RotatingFan>();
            SerializedObject so = new SerializedObject(rf);
            so.FindProperty("degreesPerSecond").floatValue = speed;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string RunDoorwayAndColliderAudit(GameObject root)
        {
            int cols = root.GetComponentsInChildren<Collider>(true).Length;
            int env = root.GetComponentsInChildren<Transform>(true).Count(t => t.gameObject.layer == 8);
            int floating = 0;
            foreach (Transform c in root.transform)
            {
                if (!c.name.StartsWith("Story_") || c.name.Contains("Hatch") || c.name.Contains("Shaft") || c.name.Contains("Glass")) continue;
                Bounds b = CalcBounds(c.gameObject);
                // Ignore tabletop items (y ~ 0.5 or 0.858)
                if (b.min.y > 0.03f && b.min.y < 0.45f) floating++;
            }
            return $"cols={cols} env={env} floating={floating}";
        }

        private static GameObject PlaceFit(string slug, Transform parent, string name, Vector3 pos, float majorDim, float yaw, bool ground = true)
        {
            GameObject asset = LoadCC0(slug);
            if (asset == null) return null;
            GameObject w = new GameObject(name);
            w.transform.SetParent(parent, false);
            w.transform.position = pos;
            w.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            w.layer = 0;
            GameObject inst = Object.Instantiate(asset, w.transform);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            Bounds b = CalcBounds(inst);
            float mx = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (mx > 0.0001f) inst.transform.localScale *= (majorDim / mx);
            b = CalcBounds(inst);
            inst.transform.position += new Vector3(pos.x - b.center.x, ground ? (pos.y - b.min.y) : 0f, pos.z - b.center.z);
            _placed++;
            return w;
        }

        private static GameObject LoadCC0(string slug)
        {
            if (_cache.TryGetValue(slug, out var cached) && cached != null) return cached;
            string dir = $"{P13Root}/{slug}";
            string fbx = $"{dir}/{slug}_1k.fbx";
            if (!File.Exists(fbx)) return null;
            ModelImporter imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp != null)
            {
                imp.importCameras = false; imp.importLights = false;
                imp.animationType = ModelImporterAnimationType.None;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
            GameObject mObj = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (mObj == null) return null;
            string texD = Path.Combine(dir, "textures").Replace("\\", "/");
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (Directory.Exists(texD))
            {
                string[] files = Directory.GetFiles(texD).Where(f => !f.EndsWith(".meta")).ToArray();
                string Find(params string[] kws) => files.FirstOrDefault(f => kws.Any(k => Path.GetFileName(f).ToLowerInvariant().Contains(k)));
                string alb = Find("_diff_", "_albedo", "_col");
                string nrm = Find("_nor_gl_", "_normal");
                if (!string.IsNullOrEmpty(alb)) mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(alb.Replace("\\", "/")));
                if (!string.IsNullOrEmpty(nrm))
                {
                    string np = nrm.Replace("\\", "/");
                    TextureImporter ti = AssetImporter.GetAtPath(np) as TextureImporter;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(np));
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            mat.SetColor("_BaseColor", new Color(0.76f, 0.76f, 0.76f, 1f));
            mat.SetFloat("_Smoothness", slug == "ceiling_fan" || slug == "pipe_wrench" || slug == "screwdriver" ? 0.45f : 0.25f);
            mat.SetFloat("_Metallic", slug == "ceiling_fan" || slug == "pipe_wrench" || slug == "screwdriver" ? 0.72f : 0.08f);
            mat.enableInstancing = true;
            string mp = $"{MatDir}/Mat_P13_{slug}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mat, mp);
            GameObject tmp = Object.Instantiate(mObj);
            foreach (var c in tmp.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in tmp.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
            string pp = $"{MatDir}/{slug}_URP.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(tmp, pp);
            Object.DestroyImmediate(tmp);
            _cache[slug] = saved;
            return saved;
        }

        private static Material CreateSoftDecalMat(string file, Color tint, bool dashed)
        {
            int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var rng = new System.Random(dashed ? 7 : 19);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)(s - 1), v = y / (float)(s - 1);
                float edge = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
                float n = Mathf.PerlinNoise(u * 8f + (dashed ? 11f : 3f), v * 4f);
                float a = Mathf.Clamp01(edge * (0.4f + 0.8f * n) * (dashed ? (Mathf.Sin(u * 18f) > 0.2f ? 1f : 0.25f) : 1f)) * tint.a;
                a *= a > 0.02f ? 1f : 0f;
                tex.SetPixel(x, y, new Color(tint.r, tint.g, tint.b, a));
            }
            tex.Apply();
            string p = $"{TexDir}/{file}";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti != null) { ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(p));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            string mp = $"{MatDir}/{Path.GetFileNameWithoutExtension(file)}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(m, mp);
            return m;
        }

        private static Material CreateTallyDecalMat()
        {
            int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++) tex.SetPixel(x, y, new Color(0, 0, 0, 0));
            for (int i = 0; i < 4; i++)
            {
                int bx = 56 + i * 36;
                for (int y = 76; y < 180; y++) tex.SetPixel(bx + (y % 9 == 0 ? 1 : 0), y, new Color(0.75f, 0.72f, 0.68f, 0.75f));
            }
            for (int k = 0; k < 150; k++) tex.SetPixel(44 + k, 168 - k / 2, new Color(0.82f, 0.25f, 0.20f, 0.75f));
            tex.Apply();
            string p = $"{TexDir}/decal_locker_scratches.png";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(p));
            m.SetFloat("_Surface", 1f); m.SetFloat("_ZWrite", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3001;
            string mp = $"{MatDir}/Mat_LockerScratches.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(m, mp);
            return m;
        }

        private static Material CreateGlassShardMat()
        {
            Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", new Color(0.55f, 0.88f, 0.96f, 0.65f));
            m.SetFloat("_Metallic", 0.25f);
            m.SetFloat("_Smoothness", 0.95f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.18f, 0.55f, 0.68f) * 0.45f);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3002;
            string mp = $"{MatDir}/Mat_LabGlassShard.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(m, mp);
            return m;
        }

        private static void MakeFloorDecal(Transform parent, string name, Vector3 pos, Vector2 size, float yaw, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.layer = 0;
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject MakeBox(Transform parent, string name, Vector3 lp, Vector3 ls, Material mat, float rotX = 0f)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.layer = 0;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localRotation = Quaternion.Euler(rotX, 0f, 0f);
            g.transform.localScale = ls;
            if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        private static Bounds CalcBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
