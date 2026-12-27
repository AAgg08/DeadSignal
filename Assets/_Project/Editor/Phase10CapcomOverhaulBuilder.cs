using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using DeadSignal.AI;
using DeadSignal.Audio;
using DeadSignal.Gameplay;
using DeadSignal.Player;
using DeadSignal.UI;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 10: Capcom Portfolio Showcase Overhaul ($0.00 spend).
    /// - 2K CC0 Poly Haven PBR upgrades (wet puddle parallax concrete, walls, ceilings, rust, lab tile)
    /// - Blender-rigged 36k-tri Subject-04 horror creature (CC0-1.0 Grab3D) + matching GazeScare silhouette
    /// - 34 photoreal CC0 Poly Haven 3D industrial/medical/lab props replacing blocky Phase 1 furniture
    /// - Voiced Kokoro neural audio logs + mastered bunker SFX wired cleanly
    /// - Barlow Condensed / IBM Plex Mono OFL typography, live TitleCameraDirector, Credits footer
    /// - Zero colliders added to decorative meshes; zero decorative objects on Environment layer (8).
    /// </summary>
    public static class Phase10CapcomOverhaulBuilder
    {
        private const string PhP10Root = "Assets/_Project/Imports/PolyHaven_P10";
        private const string Ph2KTexRoot = "Assets/_Project/Textures/PolyHaven_2K";
        private const string S04Root = "Assets/_Project/Imports/Subject04_Hero";
        private const string MatOutDir = "Assets/_Project/Materials/Phase10_CC0";
        private const string VoiceDir = "Assets/_Project/Audio/VoiceLogs";
        private const string SfxDir = "Assets/_Project/Audio/SFX";
        private const string FontDir = "Assets/_Project/Fonts";

        private static readonly Dictionary<string, GameObject> _prefabCache = new Dictionary<string, GameObject>();
        private static int _propsPlaced;
        private static int _hiddenBoxes;

        [MenuItem("DeadSignal/Phase 10 - Capcom Portfolio Overhaul")]
        public static string BuildAll()
        {
            _prefabCache.Clear();
            _propsPlaced = 0;
            _hiddenBoxes = 0;

            EnsureDir(MatOutDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string pbrLog = UpgradeMaterialsTo2K();
            string s04Log = UpgradeSubject04AndScares();
            string propLog = UpgradeRoomsWithCC0Props();
            UpgradeHeroInteractables();
            string audioLog = WireVoiceLogsAndHorrorSFX();
            string uiLog = UpgradeTypographyTitleAndHUD();
            TuneLightingAndProbes();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            return $"PHASE10_OK pbr=[{pbrLog}] s04=[{s04Log}] props=[{propLog}] audio=[{audioLog}] ui=[{uiLog}]";
        }

        // ==================================================================
        // 1. 2K CC0 Poly Haven PBR Material Upgrades
        // ==================================================================
        private static string UpgradeMaterialsTo2K()
        {
            var map = new (string matPath, string folder, float bump, float parallax, bool metallicFull)[]
            {
                ("Assets/_Project/Materials/Mat_Concrete_Weathered.mat", "Concrete_Weathered", 1.48f, 0f, false),
                ("Assets/_Project/Materials/Mat_Floor_WetConcrete.mat", "Floor_WetConcrete", 1.55f, 0.032f, false),
                ("Assets/_Project/Materials/Mat_Ceiling_RibbedSteel.mat", "Ceiling_RibbedSteel", 1.35f, 0f, true),
                ("Assets/_Project/Materials/Mat_RustedMetal.mat", "RustedMetal", 1.42f, 0f, true),
                ("Assets/_Project/Materials/Mat_Lab_Tile.mat", "Lab_Tile", 1.25f, 0f, false),
            };

            int upgraded = 0;
            foreach (var item in map)
            {
                string dir = Path.Combine(Ph2KTexRoot, item.folder).Replace("\\", "/");
                if (!Directory.Exists(dir)) continue;

                Texture2D alb = ImportTex(FindFirst(dir, "albedo"), true, false, 2048);
                Texture2D nrm = ImportTex(FindFirst(dir, "normal"), false, true, 2048);
                Texture2D msk = ImportTex(FindFirst(dir, "maskmap"), false, false, 2048);
                Texture2D hgt = item.parallax > 0f ? ImportTex(FindFirst(dir, "height"), false, false, 2048) : null;

                Material mat = AssetDatabase.LoadAssetAtPath<Material>(item.matPath);
                if (mat == null) continue;
                mat.shader = Shader.Find("Universal Render Pipeline/Lit");
                if (alb != null) mat.SetTexture("_BaseMap", alb);
                if (nrm != null)
                {
                    mat.SetTexture("_BumpMap", nrm);
                    mat.SetFloat("_BumpScale", item.bump);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (msk != null)
                {
                    mat.SetTexture("_MetallicGlossMap", msk);
                    mat.SetTexture("_OcclusionMap", msk);
                    mat.SetFloat("_OcclusionStrength", 0.92f);
                    mat.SetFloat("_Metallic", item.metallicFull ? 0.90f : 1.0f);
                    mat.SetFloat("_Smoothness", 1.0f);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (hgt != null && item.parallax > 0f)
                {
                    mat.SetTexture("_ParallaxMap", hgt);
                    mat.SetFloat("_Parallax", item.parallax);
                    mat.EnableKeyword("_PARALLAXMAP");
                }
                // Dark moody bunker color tint so surfaces stay ominous & rich
                if (item.folder == "Concrete_Weathered") mat.SetColor("_BaseColor", new Color(0.66f, 0.68f, 0.70f, 1f));
                if (item.folder == "Floor_WetConcrete") mat.SetColor("_BaseColor", new Color(0.56f, 0.59f, 0.63f, 1f));
                if (item.folder == "Lab_Tile") mat.SetColor("_BaseColor", new Color(0.64f, 0.70f, 0.70f, 1f));
                if (item.folder == "Ceiling_RibbedSteel") mat.SetColor("_BaseColor", new Color(0.52f, 0.53f, 0.56f, 1f));
                if (item.folder == "RustedMetal") mat.SetColor("_BaseColor", new Color(0.76f, 0.70f, 0.66f, 1f));

                EditorUtility.SetDirty(mat);
                upgraded++;
            }

            // Create Bunker Panel material for pillars/trim accents
            string bpDir = Path.Combine(Ph2KTexRoot, "Concrete_BunkerPanel").Replace("\\", "/");
            if (Directory.Exists(bpDir))
            {
                Material bpMat = GetOrCreateURPLit($"{MatOutDir}/Mat_Concrete_BunkerPanel.mat");
                bpMat.SetTexture("_BaseMap", ImportTex(FindFirst(bpDir, "albedo"), true, false, 2048));
                bpMat.SetTexture("_BumpMap", ImportTex(FindFirst(bpDir, "normal"), false, true, 2048));
                bpMat.SetFloat("_BumpScale", 1.35f);
                bpMat.EnableKeyword("_NORMALMAP");
                Texture2D m = ImportTex(FindFirst(bpDir, "maskmap"), false, false, 2048);
                if (m != null)
                {
                    bpMat.SetTexture("_MetallicGlossMap", m);
                    bpMat.SetFloat("_Metallic", 0.1f);
                    bpMat.SetFloat("_Smoothness", 0.85f);
                    bpMat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                bpMat.SetColor("_BaseColor", new Color(0.62f, 0.65f, 0.69f, 1f));
                EditorUtility.SetDirty(bpMat);
            }

            return $"upgraded={upgraded}";
        }

        // ==================================================================
        // 2. Subject-04 Rigged Horror Creature + GazeScare Silhouette
        // ==================================================================
        private static string UpgradeSubject04AndScares()
        {
            string heroFbx = $"{S04Root}/Subject04_Hero.fbx";
            string scareFbx = $"{S04Root}/Subject04_Scare.fbx";
            ConfigureFbxImporter(heroFbx, true);
            ConfigureFbxImporter(scareFbx, false);

            Texture2D alb = ImportTex($"{S04Root}/subject04_albedo.png", true, false, 2048);
            Texture2D nrm = ImportTex($"{S04Root}/subject04_normal.png", false, true, 2048);
            Texture2D msk = ImportTex($"{S04Root}/subject04_maskmap.png", false, false, 2048);

            Material s04Mat = GetOrCreateURPLit($"{MatOutDir}/Mat_Subject04_Necrotic.mat");
            if (alb != null) s04Mat.SetTexture("_BaseMap", alb);
            if (nrm != null)
            {
                s04Mat.SetTexture("_BumpMap", nrm);
                s04Mat.SetFloat("_BumpScale", 1.45f);
                s04Mat.EnableKeyword("_NORMALMAP");
            }
            if (msk != null)
            {
                s04Mat.SetTexture("_MetallicGlossMap", msk);
                s04Mat.SetTexture("_OcclusionMap", msk);
                s04Mat.SetFloat("_OcclusionStrength", 1.0f);
                s04Mat.SetFloat("_Metallic", 1.0f);
                s04Mat.SetFloat("_Smoothness", 1.0f);
                s04Mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            s04Mat.SetColor("_BaseColor", new Color(0.92f, 0.90f, 0.88f, 1f));
            EditorUtility.SetDirty(s04Mat);

            Material eyeMat = GetOrCreateURPLit($"{MatOutDir}/Mat_Subject04_OpticPin.mat");
            eyeMat.SetColor("_BaseColor", new Color(1f, 0.14f, 0.08f, 1f));
            eyeMat.EnableKeyword("_EMISSION");
            eyeMat.SetColor("_EmissionColor", new Color(1f, 0.16f, 0.08f, 1f) * 4.2f);
            EditorUtility.SetDirty(eyeMat);

            Material emberMat = GetOrCreateURPLit($"{MatOutDir}/Mat_Subject04_ChestEmber.mat");
            emberMat.SetColor("_BaseColor", new Color(0.85f, 0.12f, 0.04f, 1f));
            emberMat.EnableKeyword("_EMISSION");
            emberMat.SetColor("_EmissionColor", new Color(1f, 0.22f, 0.06f, 1f) * 1.4f);
            EditorUtility.SetDirty(emberMat);

            // --- Rebuild Stalker_AI scene instance AND save back to Stalker_AI.prefab ---
            GameObject stalkerGO = GameObject.Find("Stalker_AI");
            int bonesWired = 0;
            if (stalkerGO != null)
            {
                bonesWired = ReplaceStalkerVisual(stalkerGO, heroFbx, s04Mat, eyeMat, emberMat);
                PrefabUtility.SaveAsPrefabAssetAndConnect(
                    stalkerGO,
                    "Assets/_Project/Prefabs/Stalker_AI.prefab",
                    InteractionMode.AutomatedAction);
            }

            // --- Rebuild GazeScare_Trigger.prefab + all 4 Level_Scares instances ---
            GameObject scareAsset = AssetDatabase.LoadAssetAtPath<GameObject>(scareFbx);
            int scaresUpdated = 0;
            if (scareAsset != null)
            {
                GameObject scaresRoot = GameObject.Find("Level_Scares");
                if (scaresRoot != null)
                {
                    foreach (Transform sc in scaresRoot.transform)
                    {
                        ReplaceGazeScareVisual(sc.gameObject, scareAsset, s04Mat, eyeMat);
                        scaresUpdated++;
                    }
                }
                string gPath = "Assets/_Project/Prefabs/GazeScare_Trigger.prefab";
                GameObject gp = PrefabUtility.LoadPrefabContents(gPath);
                ReplaceGazeScareVisual(gp, scareAsset, s04Mat, eyeMat);
                PrefabUtility.SaveAsPrefabAsset(gp, gPath);
                PrefabUtility.UnloadPrefabContents(gp);
            }

            return $"bones={bonesWired} scares={scaresUpdated}";
        }

        private static int ReplaceStalkerVisual(GameObject stalkerGO, string heroFbx, Material bodyMat, Material eyeMat, Material emberMat)
        {
            Transform vr = stalkerGO.transform.Find("Visual_Root");
            if (vr == null)
            {
                GameObject vgo = new GameObject("Visual_Root");
                vgo.transform.SetParent(stalkerGO.transform, false);
                vr = vgo.transform;
            }
            for (int i = vr.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(vr.GetChild(i).gameObject);
            }
            vr.localPosition = Vector3.zero;
            vr.localRotation = Quaternion.identity;
            vr.localScale = Vector3.one;

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(heroFbx);
            if (modelAsset == null) return 0;

            GameObject inst = UnityEngine.Object.Instantiate(modelAsset, vr);
            inst.name = "Subject04_MeshRig";
            inst.transform.localPosition = Vector3.zero;
            // Blender exported -Z forward -> flip 180Y so monster faces Unity +Z (EyeOrigin forward!)
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            inst.transform.localScale = Vector3.one;

            // Remove any colliders and assign layer 0 (visual only; root CapsuleCollider handles Stalker physics)
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 10;

            // Assign necrotic wet PBR material to all renderers
            SkinnedMeshRenderer smr = null;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = Enumerable.Repeat(bodyMat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer s) smr = s;
            }

            // Seat exact ground min.y at 0.0 inside Stalker local space
            if (smr != null)
            {
                smr.updateWhenOffscreen = true;
                Bounds b = smr.bounds;
                float dy = stalkerGO.transform.position.y - b.min.y;
                inst.transform.position += Vector3.up * dy;
            }

            Transform FindBone(string name) => inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Transform head = FindBone("Head");
            Transform chest = FindBone("Chest");
            Transform armL = FindBone("UpperArm_L");
            Transform armR = FindBone("UpperArm_R");
            Transform thighL = FindBone("Thigh_L");
            Transform thighR = FindBone("Thigh_R");
            Transform shinL = FindBone("Shin_L");
            Transform shinR = FindBone("Shin_R");

            // Add tiny pinprick crimson optic lenses inside eye sockets (world-aligned relative to Stalker forward +Z)
            if (head != null)
            {
                foreach (float sx in new[] { -0.044f, 0.044f })
                {
                    GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    eye.name = sx < 0 ? "Optic_L" : "Optic_R";
                    UnityEngine.Object.DestroyImmediate(eye.GetComponent<Collider>());
                    eye.layer = 10;
                    eye.transform.SetParent(head, true);
                    Vector3 worldEye = stalkerGO.transform.TransformPoint(new Vector3(sx, 1.91f, 0.145f));
                    eye.transform.position = worldEye;
                    eye.transform.localScale = Vector3.one * 0.022f;
                    eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
                }
            }

            // Subtle deep ribcage ember glow + tiny close rim light so silhouette never dissolves to mud
            Renderer emberRend = null;
            if (chest != null)
            {
                GameObject emb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                emb.name = "Chest_EmberCore";
                UnityEngine.Object.DestroyImmediate(emb.GetComponent<Collider>());
                emb.layer = 10;
                emb.transform.SetParent(chest, true);
                emb.transform.position = stalkerGO.transform.TransformPoint(new Vector3(0f, 1.44f, 0.04f));
                emb.transform.localScale = new Vector3(0.06f, 0.14f, 0.05f);
                emberRend = emb.GetComponent<Renderer>();
                emberRend.sharedMaterial = emberMat;
                emberRend.shadowCastingMode = ShadowCastingMode.Off;

                GameObject gl = new GameObject("Subject04_SubtleRimLight");
                gl.transform.SetParent(chest, true);
                gl.transform.position = stalkerGO.transform.TransformPoint(new Vector3(0f, 1.56f, 0.34f));
                Light l = gl.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.95f, 0.18f, 0.10f);
                l.intensity = 0.65f;
                l.range = 2.4f;
                l.shadows = LightShadows.None;
            }

            // Wire StalkerAI serialized pivot references cleanly
            StalkerAI ai = stalkerGO.GetComponent<StalkerAI>();
            int wired = 0;
            if (ai != null)
            {
                SerializedObject so = new SerializedObject(ai);
                void SetRef(string prop, UnityEngine.Object val)
                {
                    SerializedProperty p = so.FindProperty(prop);
                    if (p != null) { p.objectReferenceValue = val; if (val != null) wired++; }
                }
                SetRef("visualRoot", vr);
                SetRef("headPivot", head);
                SetRef("chestPivot", chest);
                SetRef("armLeftPivot", armL);
                SetRef("armRightPivot", armR);
                SetRef("thighLeftPivot", thighL);
                SetRef("thighRightPivot", thighR);
                SetRef("shinLeftPivot", shinL);
                SetRef("shinRightPivot", shinR);
                SetRef("chestEmberRenderer", emberRend);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ai);
            }
            return wired;
        }

        private static void ReplaceGazeScareVisual(GameObject scareGO, GameObject scareAsset, Material bodyMat, Material eyeMat)
        {
            Transform sv = scareGO.transform.Find("ScareVisual");
            if (sv == null)
            {
                GameObject sgo = new GameObject("ScareVisual");
                sgo.transform.SetParent(scareGO.transform, false);
                sv = sgo.transform;
            }
            bool wasActive = sv.gameObject.activeSelf;
            for (int i = sv.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(sv.GetChild(i).gameObject);
            }
            GameObject inst = UnityEngine.Object.Instantiate(scareAsset, sv);
            inst.name = "Subject04_ScareMesh";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = Enumerable.Repeat(bodyMat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
            }
            // Pinprick eyes facing +Z local
            foreach (float sx in new[] { -0.044f, 0.044f })
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = sx < 0 ? "ScareOptic_L" : "ScareOptic_R";
                UnityEngine.Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.layer = 0;
                eye.transform.SetParent(sv, false);
                eye.transform.localPosition = new Vector3(sx, 1.91f, 0.15f);
                eye.transform.localScale = Vector3.one * 0.028f;
                eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
            }
            // Dramatic crimson rim backlight behind silhouette during 0.6s flash
            GameObject rim = new GameObject("Scare_RimBacklight");
            rim.transform.SetParent(sv, false);
            rim.transform.localPosition = new Vector3(0f, 1.75f, -0.55f);
            Light rl = rim.AddComponent<Light>();
            rl.type = LightType.Point;
            rl.color = new Color(1.0f, 0.14f, 0.08f);
            rl.intensity = 6.2f;
            rl.range = 4.6f;
            rl.shadows = LightShadows.None;

            GameObject front = new GameObject("Scare_FlashFill");
            front.transform.SetParent(sv, false);
            front.transform.localPosition = new Vector3(0.35f, 1.85f, 0.85f);
            Light fl = front.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(0.95f, 0.72f, 0.58f);
            fl.intensity = 2.8f;
            fl.range = 3.8f;
            fl.shadows = LightShadows.None;

            sv.gameObject.SetActive(wasActive);
        }

        // ==================================================================
        // 3. Replace Boxy Level_Props Visuals + Kitbash All 4 Rooms with CC0
        // ==================================================================
        private static string UpgradeRoomsWithCC0Props()
        {
            GameObject old = GameObject.Find("Level_Phase10_Props");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            GameObject root = new GameObject("Level_Phase10_Props");
            root.layer = 0;

            // Hide primitive cube MeshRenderers (KEEP BoxColliders & Environment layer 8 intact!)
            string[] boxRenderersToHide = {
                "Prop_Hub_NoteCrate", "Prop_Medbay_Bed1", "Prop_Medbay_Bed2", "Prop_Medbay_Desk",
                "Prop_Storage_Shelf1", "Prop_Storage_Shelf2", "Prop_Storage_Shelf3",
                "Prop_Storage_CellCrate", "Prop_Storage_Workbench",
                "Prop_EastLab_Table", "Prop_EastLab_Pedestal"
            };
            foreach (string n in boxRenderersToHide) HideMeshOnly(n);

            // Hide redundant Phase 7B blocky furniture dressing replaced by real CC0 Poly Haven scans
            string[] dressingToHide = {
                "Dressing_MedbayProps/Gurney_Detail_1", "Dressing_MedbayProps/Gurney_Detail_2",
                "Dressing_MedbayProps/Medbay_DebrisTray",
                "Dressing_StorageProps/RackCrate_0_A", "Dressing_StorageProps/RackCrate_0_B",
                "Dressing_StorageProps/RackCrate_1_A", "Dressing_StorageProps/RackCrate_1_B",
                "Dressing_StorageProps/RackCrate_2_A", "Dressing_StorageProps/RackCrate_2_B",
                "Dressing_StorageProps/RackPost_0_L", "Dressing_StorageProps/RackPost_0_R",
                "Dressing_StorageProps/RackPost_1_L", "Dressing_StorageProps/RackPost_1_R",
                "Dressing_StorageProps/RackPost_2_L", "Dressing_StorageProps/RackPost_2_R",
                "Dressing_StorageProps/Storage_Drum_NE1", "Dressing_StorageProps/Storage_Drum_NE2",
                "Dressing_StorageProps/Storage_Drum_NW1",
                "Dressing_HubProps/HazardCone_Tipped"
            };
            foreach (string p in dressingToHide)
            {
                GameObject g = GameObject.Find(p);
                if (g != null) g.SetActive(false);
            }

            // Hide blocky corridor fire extinguishers (replaced with photo-scanned korean_fire_extinguisher_01!)
            GameObject cd = GameObject.Find("Dressing_CorridorDetails");
            if (cd != null)
            {
                foreach (Transform c in cd.transform)
                {
                    if (c.name.Contains("FireExt") || c.name.Contains("Extinguisher"))
                        c.gameObject.SetActive(false);
                }
            }

            // Hide duplicate raw wooden crate inside Hub so new kitbash shines cleanly
            GameObject p9 = GameObject.Find("Level_Phase9_HeroProps");
            if (p9 != null)
            {
                foreach (Transform c in p9.transform)
                {
                    if (c.name == "Hub_Box_SW" || c.name == "Hub_Box_NE") c.gameObject.SetActive(false);
                }
            }

            // --- PILLAR ARCHITECTURAL ARMOR (kills bare square concrete columns!) ---
            DressPillar("Prop_Hub_Pillar_NW", root.transform);
            DressPillar("Prop_Hub_Pillar_SE", root.transform);
            DressPillar("Prop_EastLab_PillarN", root.transform);
            DressPillar("Prop_EastLab_PillarS", root.transform);

            // --- MAIN HUB ---
            PlaceFit("ammo_box", root.transform, "Hub_NoteStand_Base", new Vector3(3.00f, 0f, -4.80f), 0.85f, 4f, true);
            PlaceFit("clipboard", root.transform, "Hub_Clipboard_Note1", new Vector3(3.00f, 0.86f, -4.80f), 0.34f, 18f, false);
            PlaceFit("portable_generator", root.transform, "Hub_Generator_W", new Vector3(-4.95f, 0f, 3.25f), 1.45f, 90f, false);
            PlaceFit("WetFloorSign_01", root.transform, "Hub_WetFloorSign", new Vector3(-1.85f, 0f, 1.45f), 0.72f, 28f, true);
            PlaceFit("propane_tank", root.transform, "Hub_Propane_Panel", new Vector3(4.15f, 0f, -5.42f), 0.82f, -20f, true);
            PlaceFit("metal_trash_can", root.transform, "Hub_TrashCan_NE", new Vector3(4.95f, 0f, 3.45f), 0.76f, 35f, true);
            PlaceFit("trashbag", root.transform, "Hub_TrashBag_NW", new Vector3(-5.25f, 0f, -3.75f), 0.56f, 12f, true);
            PlaceFit("hand_truck", root.transform, "Hub_HandTruck_SW", new Vector3(-3.80f, 0f, -5.25f), 1.25f, 162f, true);
            PlaceFit("utility_box_01", root.transform, "Hub_UtilityBox_West", new Vector3(-5.80f, 1.10f, 2.30f), 0.90f, 90f, true);
            PlaceFit("power_box_01", root.transform, "Hub_PowerBox_East", new Vector3(5.82f, 1.25f, -2.50f), 0.80f, -90f, true);
            PlaceFit("power_box_01", root.transform, "Hub_PowerBox_NorthW", new Vector3(-2.60f, 1.20f, 5.82f), 0.74f, 180f, true);
            PlaceFit("fire_alarm", root.transform, "Hub_FireAlarm_Exit", new Vector3(-1.60f, 1.38f, -5.84f), 0.24f, 0f, true);
            PlaceFit("security_camera_01", root.transform, "Hub_SecCam_NW", new Vector3(-5.45f, 3.12f, 5.45f), 0.42f, 138f, true);
            PlaceFit("security_camera_01", root.transform, "Hub_SecCam_SE", new Vector3(5.45f, 3.12f, -5.45f), 0.42f, -45f, true);
            PlaceFit("korean_fire_extinguisher_01", root.transform, "Hub_FireExt_North", new Vector3(-1.65f, 0f, 5.58f), 0.66f, 175f, true);
            PlaceFit("korean_fire_extinguisher_01", root.transform, "Hub_FireExt_Exit", new Vector3(1.55f, 0f, -5.58f), 0.66f, -15f, true);
            PlaceFit("oil_tin", root.transform, "Hub_OilTin_Gen", new Vector3(-4.15f, 0f, 3.85f), 0.30f, 24f, true);

            // --- WEST MEDBAY (replace flat block beds & desk with real CC0!) ---
            PlaceFit("old_bed_frame", root.transform, "Medbay_Bed1_CC0", new Vector3(-13.70f, 0f, 1.65f), 2.15f, 90f, false);
            PlaceFit("old_bed_frame", root.transform, "Medbay_Bed2_CC0", new Vector3(-13.70f, 0f, -1.95f), 2.15f, 90f, false);
            PlaceFit("metal_office_desk", root.transform, "Medbay_Desk_CC0", new Vector3(-16.50f, 0f, 2.50f), 1.55f, 90f, false);
            PlaceFit("metal_stool_02", root.transform, "Medbay_Stool", new Vector3(-15.55f, 0f, 2.45f), 0.62f, 25f, true);
            PlaceFit("wheelchair_01", root.transform, "Medbay_Wheelchair", new Vector3(-16.45f, 0f, -0.55f), 0.96f, 128f, true);
            PlaceFit("industrial_storage_cart", root.transform, "Medbay_MedCart", new Vector3(-11.45f, 0f, -3.55f), 0.88f, 16f, true);
            PlaceFit("medical_box", root.transform, "Medbay_MedBox_Desk", new Vector3(-16.82f, 0.86f, 2.92f), 0.34f, -18f, false);
            PlaceFit("medical_box", root.transform, "Medbay_MedBox_Cart", new Vector3(-11.45f, 0.88f, -3.55f), 0.30f, 12f, false);
            PlaceFit("bleach_bottle", root.transform, "Medbay_Bleach1", new Vector3(-16.25f, 0.86f, 1.98f), 0.28f, 40f, false);
            PlaceFit("bleach_bottle", root.transform, "Medbay_Bleach2", new Vector3(-17.95f, 0f, -1.25f), 0.30f, -25f, false);
            PlaceFit("trashbag", root.transform, "Medbay_BioBag", new Vector3(-17.90f, 0f, 0.65f), 0.54f, 48f, true);
            PlaceFit("clipboard", root.transform, "Medbay_Clipboard_Note2", new Vector3(-16.10f, 0.86f, 2.30f), 0.34f, -10f, false);
            PlaceFit("old_gas_mask", root.transform, "Medbay_GasMask_Bed", new Vector3(-13.20f, 0.58f, 1.55f), 0.26f, 210f, false);
            PlaceFit("power_box_01", root.transform, "Medbay_PowerBox_W", new Vector3(-18.78f, 1.45f, -0.45f), 0.68f, 90f, true);
            PlaceFit("fire_alarm", root.transform, "Medbay_FireAlarm", new Vector3(-10.45f, 1.38f, 1.55f), 0.24f, -90f, true);
            PlaceFit("security_camera_01", root.transform, "Medbay_SecCam", new Vector3(-18.45f, 3.12f, 4.15f), 0.40f, 132f, true);
            PlaceFit("korean_fire_extinguisher_01", root.transform, "Medbay_FireExt", new Vector3(-10.85f, 0f, 4.15f), 0.66f, 190f, true);
            // Subtle IV steel drip rods kept off floor boxes? Replace bed visual cleanly with overhead IV bottle glow near Bed 1!
            PlaceFit("metal_trash_can", root.transform, "Medbay_TrashCan", new Vector3(-12.40f, 0f, 3.95f), 0.68f, 10f, true);

            // --- NORTH STORAGE (replace monolith brown slab shelves with OPEN STEEL RACKS!) ---
            PlaceRackPair("worn_metal_rack", root.transform, "Storage_Rack1", new Vector3(-1.75f, 0f, 14.00f), 4.20f, 90f);
            PlaceRackPair("steel_frame_shelves_01", root.transform, "Storage_Rack2", new Vector3(1.50f, 0f, 12.80f), 2.10f, 0f);
            PlaceRackPair("worn_metal_rack", root.transform, "Storage_Rack3", new Vector3(4.35f, 0f, 14.00f), 4.20f, 90f);
            // Clutter seated on top/mid open rack shelves
            PlaceFit("plastic_crate_01", root.transform, "Stor_ShelfCrate1", new Vector3(-1.75f, 0.90f, 13.05f), 0.42f, 8f, false);
            PlaceFit("ammo_box", root.transform, "Stor_ShelfAmmo1", new Vector3(-1.75f, 0.90f, 14.65f), 0.36f, -11f, false);
            PlaceFit("oil_tin", root.transform, "Stor_ShelfOil1", new Vector3(-1.70f, 1.48f, 13.55f), 0.28f, 34f, false);
            PlaceFit("plastic_crate_01", root.transform, "Stor_ShelfCrate3", new Vector3(4.35f, 0.90f, 13.20f), 0.44f, 185f, false);
            PlaceFit("bleach_bottle", root.transform, "Stor_ShelfChem3", new Vector3(4.30f, 1.48f, 14.40f), 0.30f, -20f, false);
            PlaceFit("ammo_box", root.transform, "Stor_ShelfAmmo2", new Vector3(1.40f, 0.92f, 12.80f), 0.38f, 14f, false);

            // Cell 1 crate + Workbench + Tools
            PlaceFit("plastic_crate_01", root.transform, "Stor_Cell1_Crate", new Vector3(1.50f, 0f, 15.00f), 0.85f, 3f, true);
            PlaceFit("metal_office_desk", root.transform, "Stor_Workbench_CC0", new Vector3(-4.50f, 0f, 15.50f), 1.65f, 0f, false);
            PlaceFit("metal_toolbox", root.transform, "Stor_Toolbox", new Vector3(-4.95f, 0.86f, 15.55f), 0.44f, 18f, false);
            PlaceFit("oil_tin", root.transform, "Stor_OilBench", new Vector3(-3.92f, 0.86f, 15.72f), 0.26f, -35f, false);
            PlaceFit("clipboard", root.transform, "Stor_Clipboard_Note3", new Vector3(-4.10f, 0.86f, 15.30f), 0.34f, 9f, false);
            PlaceFit("wooden_ladder", root.transform, "Stor_Ladder_NW", new Vector3(-5.65f, 0f, 17.10f), 2.45f, 78f, true, 12f);
            PlaceFit("hand_truck", root.transform, "Stor_HandTruck", new Vector3(3.15f, 0f, 17.95f), 1.25f, 200f, true);
            PlaceFit("propane_tank", root.transform, "Stor_Propane1", new Vector3(-3.65f, 0f, 18.25f), 0.82f, 35f, true);
            PlaceFit("propane_tank", root.transform, "Stor_Propane2", new Vector3(-3.12f, 0f, 18.30f), 0.82f, -20f, true);
            PlaceFit("security_camera_01", root.transform, "Stor_SecCam", new Vector3(5.35f, 3.12f, 18.10f), 0.42f, -142f, true);
            PlaceFit("utility_box_01", root.transform, "Stor_UtilityBox", new Vector3(5.80f, 1.15f, 16.50f), 0.88f, -90f, true);

            // --- EAST LAB (upgrade blank slab table + containment pod + sci-fi bunker feel!) ---
            PlaceFit("metal_office_desk", root.transform, "EastLab_Desk_CC0", new Vector3(14.10f, 0f, 0.00f), 1.85f, 90f, false);
            PlaceFit("chemistry_set", root.transform, "EastLab_ChemSet", new Vector3(14.20f, 0.86f, -0.58f), 0.56f, 22f, false);
            PlaceFit("bunsen_burner", root.transform, "EastLab_Bunsen", new Vector3(13.92f, 0.86f, -0.18f), 0.24f, 0f, false);
            PlaceFit("retro_multimeter", root.transform, "EastLab_Multimeter", new Vector3(14.25f, 0.86f, 0.68f), 0.22f, -35f, false);
            PlaceFit("old_gas_mask", root.transform, "EastLab_GasMask", new Vector3(13.85f, 0.86f, 0.68f), 0.24f, 155f, false);
            PlaceFit("metal_stool_02", root.transform, "EastLab_Stool1", new Vector3(13.05f, 0f, -0.35f), 0.62f, 18f, true);
            PlaceFit("metal_stool_02", root.transform, "EastLab_Stool2", new Vector3(14.85f, 0f, -3.55f), 0.62f, 160f, true);
            PlaceFit("vintage_radio_transceiver", root.transform, "EastLab_Radio", new Vector3(14.50f, 0.90f, -4.35f), 0.42f, 0f, false);
            PlaceFit("ammo_box", root.transform, "EastLab_Pedestal_CC0", new Vector3(16.50f, 0f, 0.00f), 0.86f, 0f, true);
            PlaceFit("security_camera_01", root.transform, "EastLab_SecCam", new Vector3(18.50f, 3.12f, -4.10f), 0.42f, -35f, true);
            PlaceFit("power_box_01", root.transform, "EastLab_PowerBox", new Vector3(18.78f, 1.35f, 0.40f), 0.72f, -90f, true);
            PlaceFit("fire_alarm", root.transform, "EastLab_FireAlarm", new Vector3(10.55f, 1.38f, 1.55f), 0.24f, -90f, true);
            PlaceFit("korean_fire_extinguisher_01", root.transform, "EastLab_FireExt", new Vector3(10.95f, 0f, -1.65f), 0.66f, 12f, true);
            UpgradeEastLabContainmentPod(root.transform);

            // --- CORRIDORS (break flat corridor stretches!) ---
            PlaceFit("korean_fire_extinguisher_01", root.transform, "CorrN_FireExt", new Vector3(-1.32f, 0f, 7.65f), 0.66f, 92f, true);
            PlaceFit("fire_alarm", root.transform, "CorrN_FireAlarm", new Vector3(1.38f, 1.35f, 7.20f), 0.24f, -90f, true);
            PlaceFit("power_box_01", root.transform, "CorrW_PowerBox", new Vector3(-8.20f, 1.30f, 1.38f), 0.62f, 180f, true);
            PlaceFit("power_box_01", root.transform, "CorrE_PowerBox", new Vector3(8.20f, 1.30f, -1.38f), 0.62f, 0f, true);
            PlaceFit("security_camera_01", root.transform, "CorrN_SecCam", new Vector3(1.30f, 3.12f, 9.60f), 0.36f, -155f, true);
            PlaceFit("trashbag", root.transform, "NWLoop_Trash", new Vector3(-17.80f, 0f, 14.80f), 0.56f, 42f, true);
            PlaceFit("oil_tin", root.transform, "NELoop_Oil", new Vector3(15.60f, 0f, 14.10f), 0.32f, 12f, true);

            return $"placed={_propsPlaced} hiddenBoxes={_hiddenBoxes}";
        }

        private static void UpgradeHeroInteractables()
        {
            // 1. Replace KeyItem_Crowbar_Storage primitive mesh with photo-scanned CC0 crowbar_01!
            GameObject cb = GameObject.Find("KeyItem_Crowbar_Storage");
            if (cb != null)
            {
                foreach (var r in cb.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name != "Crowbar_CC0_Mesh") r.enabled = false;
                }
                Transform old = cb.transform.Find("Crowbar_CC0_Visual");
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                GameObject vis = new GameObject("Crowbar_CC0_Visual");
                vis.transform.SetParent(cb.transform, false);
                vis.transform.localPosition = Vector3.zero;
                GameObject placed = PlaceFit("crowbar_01", vis.transform, "Crowbar_CC0_Mesh", cb.transform.position, 0.72f, 42f, false);
                if (placed != null)
                {
                    placed.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                    placed.transform.localRotation = Quaternion.Euler(0f, 38f, 90f) * placed.transform.localRotation;
                }
            }

            // 2. PowerPanel: hide 3 sphere balls and mount crisp recessed circuit breaker slots!
            GameObject pp = GameObject.Find("PowerPanel");
            if (pp != null)
            {
                for (int i = 0; i < pp.transform.childCount; i++)
                {
                    Transform ch = pp.transform.GetChild(i);
                    foreach (var mr in ch.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.name.Contains("Slot") || mr.name.Contains("Indicator") || mr.name.Contains("Ball") || mr.name.Contains("Orb"))
                        {
                            // Only slim/flatten spherical slot bulbs if they are spheres
                            MeshFilter mf = mr.GetComponent<MeshFilter>();
                            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.Contains("Sphere"))
                            {
                                mr.transform.localScale = new Vector3(0.085f, 0.22f, 0.04f);
                            }
                        }
                    }
                }
            }

            // 3. ExitDoor: add industrial beveled reinforcement plates, hazard kickplate & bolts
            GameObject ed = GameObject.Find("ExitDoor");
            if (ed != null && ed.transform.Find("ExitDoor_P10Detail") == null)
            {
                Material darkSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Hero/Mat_Prop_DarkSteel.mat")
                    ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
                Material hazard = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HazardStripe.mat");
                GameObject det = new GameObject("ExitDoor_P10Detail");
                det.transform.SetParent(ed.transform, false);
                det.layer = 0;
                // Diagonal bolted kickplate
                MakeDecoBox(det.transform, "Kickplate", new Vector3(0f, -0.98f, 0.105f), new Vector3(1.66f, 0.36f, 0.03f), hazard);
                // Vertical hydraulic lock pistons left & right
                MakeDecoBox(det.transform, "Hydraulic_L", new Vector3(-0.74f, 0.1f, 0.11f), new Vector3(0.09f, 1.85f, 0.05f), darkSteel);
                MakeDecoBox(det.transform, "Hydraulic_R", new Vector3(0.74f, 0.1f, 0.11f), new Vector3(0.09f, 1.85f, 0.05f), darkSteel);
                // Recessed riveted steel cross-bar rivets
                for (int i = -3; i <= 3; i++)
                {
                    MakeDecoBox(det.transform, $"Bolt_H_{i}", new Vector3(i * 0.22f, -0.45f, 0.135f), new Vector3(0.025f, 0.025f, 0.02f), darkSteel);
                    MakeDecoBox(det.transform, $"Bolt_T_{i}", new Vector3(i * 0.22f, 0.92f, 0.135f), new Vector3(0.025f, 0.025f, 0.02f), darkSteel);
                }
            }

            // 4. HidingLocker_1_Hub: slightly brighten louvered interior steel trim so peek framing reads as real steel!
            foreach (var hs in UnityEngine.Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None))
            {
                Transform slit = hs.transform.Find("Locker_DoorSlit");
                if (slit == null) continue;
                Material lockerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Locker_PaintedSteel.mat");
                if (lockerMat == null) continue;
                foreach (var mr in slit.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.sharedMaterial = lockerMat;
                }
            }
        }

        private static void UpgradeEastLabContainmentPod(Transform parent)
        {
            GameObject pod = GameObject.Find("Dressing_EastLabProps/EastLab_ContainmentPod");
            if (pod == null) return;
            Transform oldPod = parent.Find("EastLab_Pod_OrganismAndRibs");
            GameObject old = oldPod != null ? oldPod.gameObject : null;
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject grp = new GameObject("EastLab_Pod_OrganismAndRibs");
            grp.transform.SetParent(parent, false);
            grp.transform.position = pod.transform.position;
            grp.layer = 0;

            Material darkSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
            Material s04Mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatOutDir}/Mat_Subject04_Necrotic.mat");
            // 6 heavy steel external containment cage ribs
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                Vector3 lp = new Vector3(Mathf.Cos(ang) * 0.66f, 1.45f, Mathf.Sin(ang) * 0.66f);
                var rib = MakeDecoBox(grp.transform, $"PodRib_{i}", lp, new Vector3(0.06f, 2.55f, 0.08f), darkSteel);
                rib.transform.localRotation = Quaternion.Euler(0f, -i * 60f, 0f);
            }
            // Creepy shadowy partial organic specimen suspended faintly inside glass pod!
            GameObject scareAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{S04Root}/Subject04_Scare.fbx");
            if (scareAsset != null)
            {
                GameObject spec = UnityEngine.Object.Instantiate(scareAsset, grp.transform);
                spec.name = "Pod_SuspendedSpecimen";
                spec.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                spec.transform.localRotation = Quaternion.Euler(8f, -125f, -6f);
                spec.transform.localScale = Vector3.one * 0.62f;
                foreach (var c in spec.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var t in spec.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
                if (s04Mat != null)
                {
                    foreach (var r in spec.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterials = Enumerable.Repeat(s04Mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                }
            }
        }

        private static void DressPillar(string pillarName, Transform parent)
        {
            GameObject pil = GameObject.Find(pillarName);
            if (pil == null) return;
            Collider c = pil.GetComponent<Collider>();
            Bounds b = c != null ? c.bounds : new Bounds(pil.transform.position, new Vector3(0.9f, 3.6f, 0.9f));

            Material panelMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatOutDir}/Mat_Concrete_BunkerPanel.mat");
            if (panelMat != null && pil.GetComponent<MeshRenderer>() != null)
                pil.GetComponent<MeshRenderer>().sharedMaterial = panelMat;

            Material rust = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
            Material hazard = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HazardStripe.mat");

            GameObject g = new GameObject($"{pillarName}_Armor");
            g.transform.SetParent(parent, false);
            g.transform.position = new Vector3(b.center.x, 0f, b.center.z);
            g.layer = 0;

            float hx = b.extents.x;
            float hz = b.extents.z;
            // Hazard base collar
            MakeDecoBox(g.transform, "HazardBase", new Vector3(0f, 0.22f, 0f), new Vector3(b.size.x + 0.04f, 0.44f, b.size.z + 0.04f), hazard);
            // Dark floor skirt plate
            MakeDecoBox(g.transform, "FloorPlate", new Vector3(0f, 0.03f, 0f), new Vector3(b.size.x + 0.14f, 0.06f, b.size.z + 0.14f), rust);
            // Upper steel capital collar
            MakeDecoBox(g.transform, "TopCollar", new Vector3(0f, 3.40f, 0f), new Vector3(b.size.x + 0.10f, 0.22f, b.size.z + 0.10f), rust);
            // 4 corner angle-iron guards
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                MakeDecoBox(g.transform, $"Corner_{sx}_{sz}", new Vector3(sx * hx, 1.80f, sz * hz), new Vector3(0.09f, 3.55f, 0.09f), rust);
            }
            // Mid steel strap band
            MakeDecoBox(g.transform, "MidBand", new Vector3(0f, 1.72f, 0f), new Vector3(b.size.x + 0.05f, 0.10f, b.size.z + 0.05f), rust);
        }

        private static void PlaceRackPair(string slug, Transform parent, string baseName, Vector3 center, float targetLen, float yawDeg)
        {
            // Place 1–2 open steel shelving units cleanly along shelf footprint
            if (targetLen > 3.2f)
            {
                Vector3 dir = Quaternion.Euler(0f, yawDeg, 0f) * Vector3.right;
                PlaceFit(slug, parent, $"{baseName}_A", center - dir * 1.02f, 1.98f, yawDeg, false);
                PlaceFit(slug, parent, $"{baseName}_B", center + dir * 1.02f, 1.98f, yawDeg, false);
            }
            else
            {
                PlaceFit(slug, parent, baseName, center, targetLen, yawDeg, false);
            }
        }

        // ==================================================================
        // 4. Wire Voiced Kokoro Audio Logs + Mastered Horror SFX
        // ==================================================================
        private static string WireVoiceLogsAndHorrorSFX()
        {
            var noteMap = new (string obj, string wav)[]
            {
                ("LoreNote_1_Hub", $"{VoiceDir}/log_01_hub.wav"),
                ("LoreNote_2_Medbay", $"{VoiceDir}/log_02_medbay.wav"),
                ("LoreNote_3_Storage", $"{VoiceDir}/log_03_storage.wav"),
            };
            int wiredNotes = 0;
            foreach (var (objName, wavPath) in noteMap)
            {
                AudioClip clip = ImportAudio(wavPath, false);
                GameObject go = GameObject.Find(objName);
                if (go == null || clip == null) continue;
                LoreNotePickup ln = go.GetComponent<LoreNotePickup>();
                if (ln == null) continue;
                SerializedObject so = new SerializedObject(ln);
                so.FindProperty("voiceLogClip").objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ln);
                wiredNotes++;
            }

            AudioManager am = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
            int wiredSfx = 0;
            if (am != null)
            {
                SerializedObject so = new SerializedObject(am);
                void SetClip(string prop, string path, bool loop)
                {
                    AudioClip c = ImportAudio(path, loop);
                    SerializedProperty p = so.FindProperty(prop);
                    if (p != null && c != null) { p.objectReferenceValue = c; wiredSfx++; }
                }
                SetClip("bunkerAmbienceLoop", $"{SfxDir}/bunker_ambience_loop.wav", true);
                SetClip("bunkerMetalGroanClip", $"{SfxDir}/bunker_metal_groan.wav", false);
                SetClip("stalkerRaspBreathClip", $"{SfxDir}/stalker_rasp_breath.wav", false);
                SetClip("introRadioClip", $"{VoiceDir}/mara_intro_radio.wav", false);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(am);
            }
            return $"notes={wiredNotes}/3 sfx={wiredSfx}/4";
        }

        // ==================================================================
        // 5. OFL Cinematic Typography, Live TitleCameraDirector, Credits
        // ==================================================================
        private static string UpgradeTypographyTitleAndHUD()
        {
            Font fBold = ImportFont($"{FontDir}/BarlowCondensed-Bold.ttf");
            Font fSemi = ImportFont($"{FontDir}/BarlowCondensed-SemiBold.ttf");
            Font fMono = ImportFont($"{FontDir}/IBMPlexMono-Medium.ttf");

            GameObject canvas = GameObject.Find("GameUI_Canvas");
            int textsStyled = 0;
            if (canvas != null)
            {
                foreach (Text t in canvas.GetComponentsInChildren<Text>(true))
                {
                    string n = t.name;
                    if (n.Contains("DEAD SIGNAL") || n.Contains("PAUSED") || n.Contains("SIGNAL LOST") || n.Contains("ESCAPED"))
                    {
                        if (fBold != null) t.font = fBold;
                        t.fontStyle = FontStyle.Normal;
                        if (n.Contains("DEAD SIGNAL")) t.fontSize = 98;
                    }
                    else if (n.Contains("Btn_") || t.transform.parent != null && t.transform.parent.name.StartsWith("Btn_"))
                    {
                        if (fSemi != null) t.font = fSemi;
                        t.fontSize = Mathf.Max(t.fontSize, 26);
                    }
                    else if (n.Contains("STATION KESTREL") || n.Contains("Title"))
                    {
                        if (fSemi != null) t.font = fSemi;
                    }
                    else
                    {
                        if (fMono != null) t.font = fMono;
                    }
                    textsStyled++;
                }

                // Add classy recruiter-friendly tech stack credits footer to Title_Panel
                Transform titlePanel = canvas.transform.Find("Title_Panel");
                if (titlePanel != null)
                {
                    Transform oldCred = titlePanel.Find("Credits_Footer");
                    if (oldCred != null) UnityEngine.Object.DestroyImmediate(oldCred.gameObject);
                    GameObject credGO = new GameObject("Credits_Footer", typeof(RectTransform), typeof(Text));
                    credGO.transform.SetParent(titlePanel, false);
                    RectTransform rt = credGO.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0f, 22f);
                    rt.sizeDelta = new Vector2(1180f, 32f);
                    Text ct = credGO.GetComponent<Text>();
                    ct.text = "UNITY 6 URP   ·   C#   ·   BLENDER   ·   CC0 POLY HAVEN & GRAB3D   ·   LOCAL KOKORO AUDIO   ·   PORTFOLIO BUILD v1.0";
                    ct.font = fMono != null ? fMono : fSemi;
                    ct.fontSize = 14;
                    ct.alignment = TextAnchor.MiddleCenter;
                    ct.color = new Color(0.68f, 0.74f, 0.78f, 0.62f);
                    ct.raycastTarget = false;

                    // Subtle Play button outline upgrade
                    Transform playBtn = titlePanel.Find("Btn_Play");
                    if (playBtn != null)
                    {
                        Image img = playBtn.GetComponent<Image>();
                        if (img != null) img.color = new Color(0.08f, 0.22f, 0.24f, 0.86f);
                        Outline ol = playBtn.GetComponent<Outline>();
                        if (ol == null) ol = playBtn.gameObject.AddComponent<Outline>();
                        ol.effectColor = new Color(0.28f, 0.86f, 0.88f, 0.58f);
                        ol.effectDistance = new Vector2(1.5f, -1.5f);
                    }
                    Transform quitBtn = titlePanel.Find("Btn_TitleQuit");
                    if (quitBtn != null)
                    {
                        Image img = quitBtn.GetComponent<Image>();
                        if (img != null) img.color = new Color(0.06f, 0.08f, 0.11f, 0.68f);
                    }
                }

                // Wire NoteReader CanvasGroup + Audio Log Playing indicator to GameHUD
                Transform notePanel = canvas.transform.Find("NoteReader_Panel");
                GameHUD hud = canvas.GetComponentInChildren<GameHUD>(true);
                if (notePanel != null && hud != null)
                {
                    CanvasGroup cg = notePanel.GetComponent<CanvasGroup>();
                    if (cg == null) cg = notePanel.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 1f;
                    Transform card = notePanel.Find("NoteCard");
                    GameObject indicator = null;
                    if (card != null)
                    {
                        Transform oldInd = card.Find("AudioLog_Indicator");
                        if (oldInd != null) UnityEngine.Object.DestroyImmediate(oldInd.gameObject);
                        indicator = new GameObject("AudioLog_Indicator", typeof(RectTransform), typeof(Text));
                        indicator.transform.SetParent(card, false);
                        RectTransform irt = indicator.GetComponent<RectTransform>();
                        irt.anchorMin = new Vector2(1f, 1f);
                        irt.anchorMax = new Vector2(1f, 1f);
                        irt.pivot = new Vector2(1f, 1f);
                        irt.anchoredPosition = new Vector2(-24f, -18f);
                        irt.sizeDelta = new Vector2(260f, 28f);
                        Text it = indicator.GetComponent<Text>();
                        it.text = "●  AUDIO LOG PLAYING";
                        it.font = fMono != null ? fMono : fSemi;
                        it.fontSize = 14;
                        it.alignment = TextAnchor.MiddleRight;
                        it.color = new Color(0.32f, 0.92f, 0.86f, 0.95f);
                        indicator.SetActive(false);
                    }
                    SerializedObject hso = new SerializedObject(hud);
                    hso.FindProperty("noteCanvasGroup").objectReferenceValue = cg;
                    if (indicator != null) hso.FindProperty("audioLogIndicator").objectReferenceValue = indicator;
                    hso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(hud);
                }
            }

            // Attach TitleCameraDirector on GameSystems
            GameObject gs = GameObject.Find("GameSystems");
            if (gs != null)
            {
                TitleCameraDirector tcd = gs.GetComponent<TitleCameraDirector>();
                if (tcd == null) tcd = gs.AddComponent<TitleCameraDirector>();
                SerializedObject so = new SerializedObject(tcd);
                so.FindProperty("playerController").objectReferenceValue = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(tcd);
            }

            return $"texts={textsStyled}";
        }

        // ==================================================================
        // 6. Lighting Contrast Polish + Reflection Probe Rebake
        // ==================================================================
        private static void TuneLightingAndProbes()
        {
            // Keep unmistakable RE2/Alien:Isolation cold-blue vs warm-amber vs cyan vs crimson contrast
            SetLight("Light_Hub_Center", new Color(0.76f, 0.87f, 1.00f), 15.5f, 16.0f);
            SetLight("Light_Medbay_Main", new Color(0.68f, 0.88f, 0.94f), 13.5f, 13.5f);
            SetLight("Light_Storage_Main", new Color(1.00f, 0.72f, 0.42f), 14.2f, 14.0f);
            SetLight("Light_EastLab_Main", new Color(0.46f, 0.88f, 0.96f), 12.8f, 12.5f);
            SetLight("Light_NorthCorridor", new Color(1.00f, 0.58f, 0.20f), 13.8f, 12.2f);
            SetLight("Light_PowerPanel_Amber", new Color(1.00f, 0.56f, 0.20f), 12.2f, 10.2f);

            // Refresh all Box-Projected 256px ReflectionProbes so wet floors mirror all new CC0 props!
            foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
            {
                p.boxProjection = true;
                p.resolution = 256;
                p.intensity = 1.65f;
                p.RenderProbe();
                EditorUtility.SetDirty(p);
            }
        }

        private static void SetLight(string name, Color col, float intensity, float range)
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

        // ==================================================================
        // Helper Utilities (bounds-safe CC0 placement + importer helpers)
        // ==================================================================
        private static GameObject PlaceFit(string slug, Transform parent, string instName, Vector3 anchorPos,
            float targetMajorDim, float yawDeg, bool groundAtAnchorY, float tiltX = 0f)
        {
            GameObject asset = LoadCC0Model(slug);
            if (asset == null) return null;

            GameObject wrapper = new GameObject(instName);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = anchorPos;
            wrapper.transform.rotation = Quaternion.Euler(tiltX, yawDeg, 0f);
            wrapper.layer = 0;

            GameObject inst = UnityEngine.Object.Instantiate(asset, wrapper.transform);
            inst.name = $"{slug}_Mesh";
            // Preserve Blender FBX nativeScale/nativeRot inside wrapper!
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;

            // Compute unscaled world bounds after wrapper rotation, then scale uniformly so max horizontal/vertical dim matches targetMajorDim
            Bounds b = CalcRendererBounds(inst);
            float curMax = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (curMax > 0.0001f)
            {
                float mul = targetMajorDim / curMax;
                inst.transform.localScale *= mul;
            }
            // Ground bottom cleanly onto anchorPos.y
            b = CalcRendererBounds(inst);
            Vector3 centerOffset = new Vector3(anchorPos.x - b.center.x, 0f, anchorPos.z - b.center.z);
            float yOffset = groundAtAnchorY ? (anchorPos.y - b.min.y) : (anchorPos.y - b.min.y);
            inst.transform.position += new Vector3(centerOffset.x, yOffset, centerOffset.z);

            _propsPlaced++;
            return wrapper;
        }

        private static GameObject LoadCC0Model(string slug)
        {
            if (_prefabCache.TryGetValue(slug, out GameObject cached) && cached != null) return cached;
            string dir = $"{PhP10Root}/{slug}";
            string fbxPath = $"{dir}/{slug}_1k.fbx";
            if (!File.Exists(fbxPath)) return null;

            ConfigureFbxImporter(fbxPath, false);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null) return null;

            // Build URP Lit material wired to the companion downloaded PBR maps
            Material mat = BuildCC0Material(slug, dir);
            if (mat != null)
            {
                // Assign via a lightweight prefab-free cached template clone? Better: remap materials in ModelImporter or apply at instantiate!
                string pPath = $"{MatOutDir}/{slug}_URP.prefab";
                GameObject tmp = UnityEngine.Object.Instantiate(model);
                foreach (var c in tmp.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var r in tmp.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(tmp, pPath);
                UnityEngine.Object.DestroyImmediate(tmp);
                _prefabCache[slug] = saved;
                return saved;
            }
            _prefabCache[slug] = model;
            return model;
        }

        private static Material BuildCC0Material(string slug, string dir)
        {
            string texDir = Path.Combine(dir, "textures").Replace("\\", "/");
            if (!Directory.Exists(texDir)) return null;

            string[] files = Directory.GetFiles(texDir).Where(f => !f.EndsWith(".meta")).ToArray();
            string Find(params string[] kws) => files.FirstOrDefault(f =>
                kws.Any(k => Path.GetFileName(f).ToLowerInvariant().Contains(k)));

            string albP = Find("_diff_", "_albedo", "_col", "_basecolor");
            string nrmP = Find("_nor_gl_", "_normal", "_nor_dx");
            string armP = Find("_arm_");
            string roughP = Find("_rough_");
            string metalP = Find("_metal_");

            Material m = GetOrCreateURPLit($"{MatOutDir}/Mat_CC0_{slug}.mat");
            if (!string.IsNullOrEmpty(albP)) m.SetTexture("_BaseMap", ImportTex(albP.Replace("\\", "/"), true, false, 1024));
            if (!string.IsNullOrEmpty(nrmP))
            {
                m.SetTexture("_BumpMap", ImportTex(nrmP.Replace("\\", "/"), false, true, 1024));
                m.SetFloat("_BumpScale", 1.15f);
                m.EnableKeyword("_NORMALMAP");
            }
            if (!string.IsNullOrEmpty(armP))
            {
                // Poly Haven arm: R=AO, G=Rough, B=Metal -> rough fallback scalar keeps safe matte/metal sheen
                Texture2D armTex = ImportTex(armP.Replace("\\", "/"), false, false, 1024);
                m.SetTexture("_OcclusionMap", armTex);
                m.SetFloat("_OcclusionStrength", 0.7f);
            }
            bool isMetal = slug.Contains("metal") || slug.Contains("steel") || slug.Contains("iron") ||
                           slug.Contains("rack") || slug.Contains("cart") || slug.Contains("bed") ||
                           slug.Contains("crowbar") || slug.Contains("extinguisher") || slug.Contains("camera") ||
                           slug.Contains("power_box") || slug.Contains("utility") || slug.Contains("propane") ||
                           slug.Contains("generator") || slug.Contains("hand_truck") || slug.Contains("oil_tin") ||
                           slug.Contains("stool") || slug.Contains("wheelchair") || slug.Contains("trash_can") ||
                           slug.Contains("bunsen") || slug.Contains("ammo");
            m.SetFloat("_Metallic", isMetal ? 0.68f : 0.08f);
            m.SetFloat("_Smoothness", isMetal ? 0.44f : 0.28f);
            if (!string.IsNullOrEmpty(metalP)) m.SetFloat("_Metallic", 0.75f);
            if (!string.IsNullOrEmpty(roughP) && slug.Contains("trashbag")) m.SetFloat("_Smoothness", 0.68f);
            if (slug == "crowbar_01") m.SetColor("_BaseColor", new Color(0.95f, 0.28f, 0.22f, 1f));
            else if (slug == "korean_fire_extinguisher_01") m.SetColor("_BaseColor", new Color(0.95f, 0.24f, 0.20f, 1f));
            else m.SetColor("_BaseColor", new Color(0.84f, 0.84f, 0.84f, 1f));

            EditorUtility.SetDirty(m);
            return m;
        }

        private static void HideMeshOnly(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mr.enabled) { mr.enabled = false; _hiddenBoxes++; }
        }

        private static GameObject MakeDecoBox(Transform parent, string name, Vector3 lp, Vector3 ls, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            g.layer = 0;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localScale = ls;
            if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        private static Bounds CalcRendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static Material GetOrCreateURPLit(string assetPath)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, assetPath);
            }
            return m;
        }

        private static void ConfigureFbxImporter(string path, bool genericRig)
        {
            ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            bool dirty = false;
            if (imp.importCameras) { imp.importCameras = false; dirty = true; }
            if (imp.importLights) { imp.importLights = false; dirty = true; }
            var wantAnim = genericRig ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (imp.animationType != wantAnim) { imp.animationType = wantAnim; dirty = true; }
            if (imp.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();
        }

        private static Texture2D ImportTex(string path, bool srgb, bool isNormal, int maxSize)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (imp != null)
            {
                bool dirty = false;
                var wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != wantType) { imp.textureType = wantType; dirty = true; }
                if (!isNormal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
                if (imp.maxTextureSize != maxSize) { imp.maxTextureSize = maxSize; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static AudioClip ImportAudio(string path, bool loop)
        {
            if (!File.Exists(path)) return null;
            AudioImporter imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(path) as AudioImporter;
            }
            if (imp != null)
            {
                AudioImporterSampleSettings s = imp.defaultSampleSettings;
                s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.85f;
                imp.defaultSampleSettings = s;
                imp.forceToMono = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static Font ImportFont(string path)
        {
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Font>(path);
        }

        private static string FindFirst(string dir, string stem)
        {
            foreach (var ext in new[] { ".png", ".jpg", ".jpeg" })
            {
                string p = Path.Combine(dir, stem + ext).Replace("\\", "/");
                if (File.Exists(p)) return p;
            }
            return null;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
