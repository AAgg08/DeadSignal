using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using DeadSignal.Horror;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 7B Modular Architectural Dressing & Environmental Storytelling Builder.
    /// Builds ONLY collider-free meshes on the Default layer (off Environment) under Level_Dressing
    /// so NavMesh, colliders, raycasts, and Phase 0-6 scripts remain 100% untouched.
    /// </summary>
    public static class Phase7BDressingBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/DeadSignal_Main.unity";
        private const float CeilY = 3.6f;

        private static Material _rust;
        private static Material _concrete;
        private static Material _hazard;
        private static Material _grate;
        private static Material _ceiling;
        private static Material _locker;
        private static Material _darkMetal;
        private static Material _copper;
        private static Material _duct;
        private static Material _extRed;
        private static Material _cardboard;
        private static Material _sheet;
        private static Material _glass;
        private static Material _amber;
        private static Material _cyan;
        private static Material _crimson;
        private static Material _green;
        private static Material _fluoCool;
        private static Material _fluoWarm;

        private static int _meshCount;

        [MenuItem("DeadSignal/Phase 7B/Build Modular Dressing & Light Cages")]
        public static string BuildAll()
        {
            var log = new List<string>();
            _meshCount = 0;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            LoadOrCreateMaterials();

            GameObject old = GameObject.Find("Level_Dressing");
            if (old != null) Object.DestroyImmediate(old);
            GameObject root = new GameObject("Level_Dressing");

            GameObject gStruct = Group("Dressing_Structural", root.transform);
            GameObject gOverhead = Group("Dressing_OverheadPipesAndDucts", root.transform);
            GameObject gDoors = Group("Dressing_DoorFramesAndThresholds", root.transform);
            GameObject gLights = Group("Dressing_LightCages", root.transform);
            GameObject gHub = Group("Dressing_HubProps", root.transform);
            GameObject gMedbay = Group("Dressing_MedbayProps", root.transform);
            GameObject gStorage = Group("Dressing_StorageProps", root.transform);
            GameObject gEastLab = Group("Dressing_EastLabProps", root.transform);
            GameObject gCorr = Group("Dressing_CorridorDetails", root.transform);

            // 1. Structural Framing (baseboards, crown soffits, I-beam pilasters)
            BuildRoomFraming(gStruct.transform, "Hub", -6f, 6f, -6f, 6f);
            BuildRoomFraming(gStruct.transform, "Medbay", -19f, -10f, -5f, 5f);
            BuildRoomFraming(gStruct.transform, "Storage", -6f, 6f, 10f, 19f);
            BuildRoomFraming(gStruct.transform, "EastLab", 10f, 19f, -5f, 5f);
            BuildRoomFraming(gStruct.transform, "Airlock", -2.5f, 2.5f, -11f, -6f);

            // 2. Door Frames, Bolted Jambs, Hazard Thresholds & Warning Beacons
            BuildDoorFrame(gDoors.transform, "Frame_ExitDoor", new Vector3(0f, 0f, -6.0f), 0f, 1.8f, _crimson);
            BuildDoorFrame(gDoors.transform, "Frame_EastKeycard", new Vector3(6.0f, 0f, 0f), 90f, 1.8f, _amber);
            BuildDoorFrame(gDoors.transform, "Frame_OneWayLatch", new Vector3(14.5f, 0f, 5.0f), 0f, 1.8f, _amber);
            BuildDoorFrame(gDoors.transform, "Frame_NorthCorr_Hub", new Vector3(0f, 0f, 6.0f), 0f, 3.0f, _amber);
            BuildDoorFrame(gDoors.transform, "Frame_NorthCorr_Storage", new Vector3(0f, 0f, 10.0f), 0f, 3.0f, _amber);
            BuildDoorFrame(gDoors.transform, "Frame_WestCorr_Hub", new Vector3(-6.0f, 0f, 0f), 90f, 3.0f, _amber);
            BuildDoorFrame(gDoors.transform, "Frame_WestCorr_Medbay", new Vector3(-10.0f, 0f, 0f), 90f, 3.0f, _amber);
            BuildDoorFrame(gDoors.transform, "Frame_EastCorr_Lab", new Vector3(10.0f, 0f, 0f), 90f, 3.0f, _cyan);
            // Crowbar Vent trim bezel (clear 1.40 x 1.25 preserved!)
            BuildVentFrame(gDoors.transform, new Vector3(-4.5f, 0f, 5.97f));

            // 3. Exposed Overhead Infrastructure (all Y >= 3.15m!)
            BuildOverheadInfra(gOverhead.transform);

            // 4. Physical Light Cages synced to LightFlicker
            int cagesBuilt = BuildLightCages(gLights.transform);
            log.Add($"Built {cagesBuilt} physical light cages synced to LightFlicker.");

            // 5. Room-specific storytelling props (NavMesh-safe along edges/ceilings/existing prop footprints)
            BuildHubProps(gHub.transform);
            BuildMedbayProps(gMedbay.transform);
            BuildStorageProps(gStorage.transform);
            BuildEastLabProps(gEastLab.transform);
            BuildCorridorDetails(gCorr.transform);

            int totalCols = root.GetComponentsInChildren<Collider>(true).Length;
            log.Add($"Level_Dressing built: {_meshCount} decorative meshes, colliders={totalCols} (expected 0).");

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);

            return string.Join("\n", log);
        }

        private static void BuildRoomFraming(Transform parent, string room, float xMin, float xMax, float zMin, float zMax)
        {
            Transform g = Group($"Framing_{room}", parent).transform;

            // Corner I-beam pilasters (floor to ceiling, slight inset 0.14m so corners feel heavy)
            Vector3[] corners =
            {
                new Vector3(xMin + 0.08f, 0f, zMin + 0.08f),
                new Vector3(xMax - 0.08f, 0f, zMin + 0.08f),
                new Vector3(xMin + 0.08f, 0f, zMax - 0.08f),
                new Vector3(xMax - 0.08f, 0f, zMax - 0.08f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                BuildIBeamColumn(g, $"CornerBeam_{i}", corners[i], CeilY);
            }

            // Crown soffits & baseboards along perimeter (skipping doorway spans cleanly!)
            BuildTrimSpanX(g, "Crown_S", xMin, xMax, zMin + 0.06f, CeilY - 0.11f, 0.22f, 0.14f, room);
            BuildTrimSpanX(g, "Crown_N", xMin, xMax, zMax - 0.06f, CeilY - 0.11f, 0.22f, 0.14f, room);
            BuildTrimSpanZ(g, "Crown_W", zMin, zMax, xMin + 0.06f, CeilY - 0.11f, 0.22f, 0.14f, room);
            BuildTrimSpanZ(g, "Crown_E", zMin, zMax, xMax - 0.06f, CeilY - 0.11f, 0.22f, 0.14f, room);

            // Ceiling cross-beams spaced cleanly every ~3.5m at Y = 3.44m (clear height 3.28m >> 2.1m Stalker!)
            float width = xMax - xMin;
            int beams = Mathf.Max(1, Mathf.FloorToInt(width / 3.8f));
            for (int i = 1; i <= beams; i++)
            {
                float bx = Mathf.Lerp(xMin, xMax, (float)i / (beams + 1));
                Box($"CeilBeam_{i}", g, new Vector3(bx, 3.46f, (zMin + zMax) * 0.5f), new Vector3(0.22f, 0.26f, zMax - zMin - 0.12f), _rust);
                Box($"CeilBeamFlange_{i}", g, new Vector3(bx, 3.33f, (zMin + zMax) * 0.5f), new Vector3(0.32f, 0.04f, zMax - zMin - 0.12f), _darkMetal);
            }
        }

        private static void BuildTrimSpanX(Transform parent, string name, float xMin, float xMax, float z, float y, float h, float d, string room)
        {
            Box($"{name}_{room}", parent, new Vector3((xMin + xMax) * 0.5f, y, z), new Vector3(xMax - xMin, h, d), _darkMetal);
        }

        private static void BuildTrimSpanZ(Transform parent, string name, float zMin, float zMax, float x, float y, float h, float d, string room)
        {
            Box($"{name}_{room}", parent, new Vector3(x, y, (zMin + zMax) * 0.5f), new Vector3(d, h, zMax - zMin), _darkMetal);
        }

        private static void BuildIBeamColumn(Transform parent, string name, Vector3 basePos, float height)
        {
            Transform g = Group(name, parent).transform;
            g.position = basePos;
            Box("Web", g, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.22f, height, 0.22f), _rust);
            Box("BasePlate", g, new Vector3(0f, 0.04f, 0f), new Vector3(0.38f, 0.08f, 0.38f), _darkMetal);
            Box("TopBracket", g, new Vector3(0f, height - 0.10f, 0f), new Vector3(0.36f, 0.20f, 0.36f), _darkMetal);
        }

        private static void BuildDoorFrame(Transform parent, string name, Vector3 pos, float rotY, float clearWidth, Material beaconMat)
        {
            Transform g = Group(name, parent).transform;
            g.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));
            float halfW = clearWidth * 0.5f;

            // Side jambs outside clearWidth
            Box("Jamb_L", g, new Vector3(-halfW - 0.10f, 1.32f, 0f), new Vector3(0.20f, 2.64f, 0.42f), _rust);
            Box("Jamb_R", g, new Vector3(halfW + 0.10f, 1.32f, 0f), new Vector3(0.20f, 2.64f, 0.42f), _rust);
            // Bolted header above 2.5m clear height
            Box("Header", g, new Vector3(0f, 2.62f, 0f), new Vector3(clearWidth + 0.44f, 0.24f, 0.46f), _darkMetal);
            // Worn hazard stripe floor threshold plate (flush, 0.015m high)
            Box("HazardThreshold", g, new Vector3(0f, 0.008f, 0f), new Vector3(clearWidth + 0.12f, 0.016f, 0.48f), _hazard);
            // Overhead warning beacon housing (positioned cleanly above header lintel so signage stays unobstructed)
            Box("BeaconBox", g, new Vector3(0f, 3.22f, -0.22f), new Vector3(0.28f, 0.12f, 0.14f), _darkMetal);
            Cyl("BeaconLens", g, new Vector3(0f, 3.22f, -0.28f), new Vector3(0.11f, 0.04f, 0.11f), Quaternion.Euler(90f, 0f, 0f), beaconMat);
        }

        private static void BuildVentFrame(Transform parent, Vector3 pos)
        {
            Transform g = Group("Frame_CrowbarVent", parent).transform;
            g.position = pos;
            Box("Vent_TrimL", g, new Vector3(-0.75f, 0.65f, 0f), new Vector3(0.10f, 1.35f, 0.16f), _hazard);
            Box("Vent_TrimR", g, new Vector3(0.75f, 0.65f, 0f), new Vector3(0.10f, 1.35f, 0.16f), _hazard);
            Box("Vent_TrimTop", g, new Vector3(0f, 1.30f, 0f), new Vector3(1.60f, 0.12f, 0.18f), _rust);
        }

        private static void BuildOverheadInfra(Transform parent)
        {
            // Main Hub -> North Storage overhead HVAC duct & coolant pipes
            Box("HVAC_Hub_to_Storage", parent, new Vector3(1.1f, 3.30f, 6.5f), new Vector3(0.62f, 0.36f, 23.5f), _duct);
            BuildPipeRun(parent, "Pipe_Hub_N1", new Vector3(-1.15f, 3.22f, -5.8f), new Vector3(-1.15f, 3.22f, 18.8f), 0.10f, _copper);
            BuildPipeRun(parent, "Pipe_Hub_N2", new Vector3(-1.40f, 3.35f, -5.8f), new Vector3(-1.40f, 3.35f, 18.8f), 0.07f, _rust);
            // Valve wheel on Hub north entry
            BuildValveWheel(parent, "Valve_HubN", new Vector3(-1.15f, 3.05f, 4.4f));

            // West -> East main coolant trunk
            Box("HVAC_West_to_East", parent, new Vector3(0f, 3.28f, -1.0f), new Vector3(36.0f, 0.34f, 0.54f), _duct);
            BuildPipeRun(parent, "Pipe_WE_1", new Vector3(-18.8f, 3.22f, 1.05f), new Vector3(18.8f, 3.22f, 1.05f), 0.09f, _rust);
            BuildPipeRun(parent, "Pipe_WE_2", new Vector3(-18.8f, 3.36f, 1.25f), new Vector3(18.8f, 3.36f, 1.25f), 0.06f, _copper);
            BuildValveWheel(parent, "Valve_MedbayE", new Vector3(-11.2f, 3.04f, 1.05f));

            // Cable trays along Hub walls (Y = 3.16m)
            Box("CableTray_Hub_N", parent, new Vector3(0f, 3.16f, 5.75f), new Vector3(11.4f, 0.06f, 0.28f), _darkMetal);
            Box("CableTray_Hub_E", parent, new Vector3(5.75f, 3.16f, 0f), new Vector3(0.28f, 0.06f, 11.4f), _darkMetal);
            Box("CableTray_Hub_W", parent, new Vector3(-5.75f, 3.16f, 0f), new Vector3(0.28f, 0.06f, 11.4f), _darkMetal);

            // NW & NE loop overhead pipes
            BuildPipeRun(parent, "Pipe_NWLoop_V", new Vector3(-15.5f, 3.28f, 5.2f), new Vector3(-15.5f, 3.28f, 15.8f), 0.09f, _rust);
            BuildPipeRun(parent, "Pipe_NWLoop_H", new Vector3(-15.5f, 3.28f, 15.5f), new Vector3(-6.2f, 3.28f, 15.5f), 0.09f, _rust);
            BuildPipeRun(parent, "Pipe_NELoop_V", new Vector3(15.5f, 3.28f, 5.2f), new Vector3(15.5f, 3.28f, 15.8f), 0.09f, _copper);
            BuildPipeRun(parent, "Pipe_NELoop_H", new Vector3(6.2f, 3.28f, 15.5f), new Vector3(15.5f, 3.28f, 15.5f), 0.09f, _copper);
        }

        private static void BuildPipeRun(Transform parent, string name, Vector3 start, Vector3 end, float radius, Material mat)
        {
            Vector3 delta = end - start;
            float len = delta.magnitude;
            if (len < 0.05f) return;
            Vector3 mid = (start + end) * 0.5f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            Cyl(name, parent, mid, new Vector3(radius * 2f, len * 0.5f, radius * 2f), rot, mat);

            // Flanged joints every ~4.5m
            int joints = Mathf.FloorToInt(len / 4.5f);
            for (int i = 1; i <= joints; i++)
            {
                Vector3 jp = Vector3.Lerp(start, end, (float)i / (joints + 1));
                Cyl($"{name}_Flange{i}", parent, jp, new Vector3(radius * 2.9f, 0.06f, radius * 2.9f), rot, _darkMetal);
            }
        }

        private static void BuildValveWheel(Transform parent, string name, Vector3 pos)
        {
            Transform g = Group(name, parent).transform;
            g.position = pos;
            Cyl("Stem", g, new Vector3(0f, 0.08f, 0f), new Vector3(0.05f, 0.09f, 0.05f), Quaternion.identity, _darkMetal);
            Cyl("WheelRim", g, Vector3.zero, new Vector3(0.28f, 0.025f, 0.28f), Quaternion.Euler(90f, 0f, 0f), _extRed);
            Cyl("WheelHub", g, Vector3.zero, new Vector3(0.08f, 0.04f, 0.08f), Quaternion.Euler(90f, 0f, 0f), _darkMetal);
        }

        private static int BuildLightCages(Transform parent)
        {
            GameObject lighting = GameObject.Find("Level_Lighting");
            if (lighting == null) return 0;

            int built = 0;
            foreach (Transform lt in lighting.transform)
            {
                Light l = lt.GetComponent<Light>();
                if (l == null) continue;

                bool isGreenExit = lt.name == "Light_ExitAirlock_Green";
                bool isWarm = l.color.r > l.color.b * 1.15f;
                Material tubeMat = isGreenExit ? _green : (lt.name.Contains("EastCorridor") ? _crimson : (lt.name.Contains("EastLab") ? _cyan : (isWarm ? _fluoWarm : _fluoCool)));

                GameObject fixture = Group($"Fixture_{lt.name}", parent);
                fixture.transform.position = new Vector3(lt.position.x, Mathf.Min(3.52f, lt.position.y + 0.16f), lt.position.z);

                // Heavy steel housing backplate
                Box("Housing", fixture.transform, new Vector3(0f, 0.06f, 0f), new Vector3(1.18f, 0.08f, 0.30f), _darkMetal);
                // Emissive fluorescent tube
                GameObject tube = Cyl("Tube", fixture.transform, new Vector3(0f, -0.02f, 0f), new Vector3(0.08f, 0.50f, 0.08f), Quaternion.Euler(0f, 0f, 90f), tubeMat);
                // Protective wire cage bars
                Box("CageBar_F", fixture.transform, new Vector3(0f, -0.07f, 0.11f), new Vector3(1.12f, 0.02f, 0.02f), _rust);
                Box("CageBar_B", fixture.transform, new Vector3(0f, -0.07f, -0.11f), new Vector3(1.12f, 0.02f, 0.02f), _rust);
                Box("CageRib_L", fixture.transform, new Vector3(-0.36f, -0.05f, 0f), new Vector3(0.03f, 0.08f, 0.24f), _rust);
                Box("CageRib_M", fixture.transform, new Vector3(0f, -0.05f, 0f), new Vector3(0.03f, 0.08f, 0.24f), _rust);
                Box("CageRib_R", fixture.transform, new Vector3(0.36f, -0.05f, 0f), new Vector3(0.03f, 0.08f, 0.24f), _rust);

                // Sync tube emission to LightFlicker (if attached!)
                LightFlicker lf = lt.GetComponent<LightFlicker>();
                if (lf != null)
                {
                    SerializedObject so = new SerializedObject(lf);
                    SerializedProperty arr = so.FindProperty("syncedEmissiveRenderers");
                    arr.arraySize = 1;
                    arr.GetArrayElementAtIndex(0).objectReferenceValue = tube.GetComponent<Renderer>();
                    so.FindProperty("syncedEmissionColor").colorValue = l.color;
                    so.FindProperty("syncedEmissionIntensity").floatValue = 2.8f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                built++;
            }
            return built;
        }

        private static void BuildHubProps(Transform parent)
        {
            // Central steel floor grating ring
            Box("Hub_FloorGrate", parent, new Vector3(0f, 0.009f, 0.4f), new Vector3(3.2f, 0.018f, 3.2f), _grate);
            // Heavy conduits rising from Power Panel into ceiling cable tray
            BuildPipeRun(parent, "PowerPanel_Conduit1", new Vector3(2.55f, 1.85f, -5.85f), new Vector3(2.55f, 3.55f, -5.85f), 0.055f, _darkMetal);
            BuildPipeRun(parent, "PowerPanel_Conduit2", new Vector3(3.05f, 1.85f, -5.85f), new Vector3(3.05f, 3.55f, -5.85f), 0.055f, _copper);
            // Coiled floor cable snaking from Power Panel toward Exit Door
            BuildPipeRun(parent, "FloorCable_Hub1", new Vector3(2.4f, 0.028f, -5.5f), new Vector3(0.75f, 0.028f, -5.85f), 0.028f, _darkMetal);
            BuildPipeRun(parent, "FloorCable_Hub2", new Vector3(2.6f, 0.028f, -5.2f), new Vector3(0.85f, 0.028f, -5.45f), 0.022f, _hazard);

            // Stacked strapped supply crates tucked in SW Hub corner (well clear of NavMesh)
            BuildCrate(parent, "Crate_Hub_SW1", new Vector3(-5.2f, 0.35f, -5.2f), new Vector3(0.95f, 0.70f, 0.95f), 8f);
            BuildCrate(parent, "Crate_Hub_SW2", new Vector3(-5.15f, 0.98f, -5.18f), new Vector3(0.70f, 0.56f, 0.70f), -14f);
            // Oil drum cluster in SE corner
            BuildOilDrum(parent, "Drum_Hub_SE1", new Vector3(5.2f, 0.45f, -5.1f));
            BuildOilDrum(parent, "Drum_Hub_SE2", new Vector3(4.5f, 0.45f, -5.2f));
            // Knocked-over hazard cone near Hub NW pillar
            Cyl("HazardCone_Tipped", parent, new Vector3(-2.1f, 0.14f, 1.9f), new Vector3(0.28f, 0.24f, 0.28f), Quaternion.Euler(78f, 32f, 0f), _hazard);
        }

        private static void BuildMedbayProps(Transform parent)
        {
            // Detailed gurney overlays on existing Prop_Medbay_Bed1 & Bed2 footprints
            BuildGurneyDetail(parent, "Gurney_Detail_1", new Vector3(-13.7f, 0f, 1.65f));
            BuildGurneyDetail(parent, "Gurney_Detail_2", new Vector3(-13.7f, 0f, -1.95f));
            // Rolling stainless instrument cart tucked by south wall
            Transform cart = Group("Medbay_InstrumentCart", parent).transform;
            cart.position = new Vector3(-11.4f, 0f, -4.2f);
            Box("Cart_Top", cart, new Vector3(0f, 0.86f, 0f), new Vector3(0.76f, 0.04f, 0.50f), _locker);
            Box("Cart_Mid", cart, new Vector3(0f, 0.48f, 0f), new Vector3(0.72f, 0.03f, 0.46f), _locker);
            Box("Tray", cart, new Vector3(-0.14f, 0.90f, 0.04f), new Vector3(0.32f, 0.04f, 0.24f), _darkMetal);
            for (int i = 0; i < 4; i++)
            {
                float lx = (i % 2 == 0) ? -0.34f : 0.34f;
                float lz = (i < 2) ? -0.21f : 0.21f;
                Cyl($"Leg_{i}", cart, new Vector3(lx, 0.43f, lz), new Vector3(0.035f, 0.43f, 0.035f), Quaternion.identity, _darkMetal);
            }
            // Wall-mounted flickering vitals monitor near desk
            Transform mon = Group("Medbay_VitalsMonitor", parent).transform;
            mon.position = new Vector3(-18.88f, 1.75f, 2.5f);
            Box("Mon_Frame", mon, Vector3.zero, new Vector3(0.12f, 0.62f, 0.96f), _darkMetal);
            Box("Mon_Screen", mon, new Vector3(0.065f, 0f, 0f), new Vector3(0.02f, 0.48f, 0.82f), _cyan);
            // Red bio-drum & scattered tray debris
            BuildOilDrum(parent, "Medbay_BioDrum", new Vector3(-18.2f, 0.45f, -4.1f), _extRed);
            Box("Medbay_DebrisTray", parent, new Vector3(-12.2f, 0.025f, -3.5f), new Vector3(0.34f, 0.03f, 0.22f), _darkMetal);
        }

        private static void BuildGurneyDetail(Transform parent, string name, Vector3 pos)
        {
            Transform g = Group(name, parent).transform;
            g.position = pos;
            Box("Mattress", g, new Vector3(0f, 0.90f, 0f), new Vector3(2.08f, 0.12f, 0.80f), _sheet);
            Box("Pillow", g, new Vector3(-0.78f, 0.99f, 0f), new Vector3(0.42f, 0.09f, 0.54f), _sheet);
            Box("Rail_N", g, new Vector3(0f, 1.06f, 0.41f), new Vector3(1.55f, 0.03f, 0.03f), _locker);
            Box("Rail_S", g, new Vector3(0f, 1.06f, -0.41f), new Vector3(1.55f, 0.03f, 0.03f), _locker);
            // IV drip stand beside bed
            Cyl("IV_Pole", g, new Vector3(-1.15f, 0.98f, 0.48f), new Vector3(0.03f, 0.98f, 0.03f), Quaternion.identity, _locker);
            Box("IV_Base", g, new Vector3(-1.15f, 0.04f, 0.48f), new Vector3(0.34f, 0.04f, 0.34f), _darkMetal);
            Box("IV_Bag", g, new Vector3(-1.15f, 1.72f, 0.56f), new Vector3(0.10f, 0.20f, 0.06f), _cyan);
        }

        private static void BuildStorageProps(Transform parent)
        {
            // Pallet rack uprights framing shelves + varied cargo tucked neatly ON top of existing shelves
            float[] shelfX = { -1.75f, 1.50f, 4.35f };
            float[] shelfZ = { 14.0f, 12.8f, 14.0f };
            float[] shelfLen = { 4.4f, 2.0f, 4.4f };

            for (int r = 0; r < shelfX.Length; r++)
            {
                BuildCrate(parent, $"RackCrate_{r}_A", new Vector3(shelfX[r], 2.45f, shelfZ[r] - shelfLen[r] * 0.28f), new Vector3(0.46f, 0.48f, 0.62f), 4f);
                BuildCrate(parent, $"RackCrate_{r}_B", new Vector3(shelfX[r], 2.42f, shelfZ[r] + shelfLen[r] * 0.25f), new Vector3(0.44f, 0.42f, 0.54f), -9f);
                // Upright steel corner posts
                Box($"RackPost_{r}_L", parent, new Vector3(shelfX[r], 1.3f, shelfZ[r] - shelfLen[r] * 0.48f), new Vector3(0.08f, 2.6f, 0.08f), _hazard);
                Box($"RackPost_{r}_R", parent, new Vector3(shelfX[r], 1.3f, shelfZ[r] + shelfLen[r] * 0.48f), new Vector3(0.08f, 2.6f, 0.08f), _hazard);
            }

            // Overhead chain hoist rail across North Storage
            Box("Hoist_Rail", parent, new Vector3(0f, 3.22f, 14.8f), new Vector3(11.2f, 0.14f, 0.16f), _hazard);
            Box("Hoist_Trolley", parent, new Vector3(-0.6f, 3.06f, 14.8f), new Vector3(0.36f, 0.22f, 0.28f), _darkMetal);
            Cyl("Hoist_Chain", parent, new Vector3(-0.6f, 2.55f, 14.8f), new Vector3(0.025f, 0.45f, 0.025f), Quaternion.identity, _darkMetal);

            // Tool pegboard backdrop behind Crowbar workbench (-4.5, 0.9, 15.5)
            Box("Workbench_Pegboard", parent, new Vector3(-4.5f, 1.52f, 16.05f), new Vector3(1.35f, 0.95f, 0.05f), _grate);
            // Oil drums & jerrycans tucked against North wall corners
            BuildOilDrum(parent, "Storage_Drum_NE1", new Vector3(5.2f, 0.45f, 18.2f));
            BuildOilDrum(parent, "Storage_Drum_NE2", new Vector3(4.5f, 0.45f, 18.3f), _extRed);
            BuildOilDrum(parent, "Storage_Drum_NW1", new Vector3(-5.2f, 0.45f, 18.2f));
        }

        private static void BuildEastLabProps(Transform parent)
        {
            // Dramatic cylindrical containment pod behind Power Cell 3 pedestal!
            Transform pod = Group("EastLab_ContainmentPod", parent).transform;
            pod.position = new Vector3(17.75f, 0f, -2.5f);
            Cyl("Pod_Base", pod, new Vector3(0f, 0.28f, 0f), new Vector3(1.85f, 0.28f, 1.85f), Quaternion.identity, _darkMetal);
            Cyl("Pod_RingTop", pod, new Vector3(0f, 2.65f, 0f), new Vector3(1.90f, 0.22f, 1.90f), Quaternion.identity, _rust);
            Cyl("Pod_GlassCore", pod, new Vector3(0f, 1.46f, 0f), new Vector3(1.52f, 1.15f, 1.52f), Quaternion.identity, _glass);
            Cyl("Pod_InnerPillar", pod, new Vector3(0f, 1.46f, 0f), new Vector3(0.32f, 1.05f, 0.32f), Quaternion.identity, _cyan);

            // 4 vertical cage ribs
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                Vector3 rp = new Vector3(Mathf.Cos(a) * 0.84f, 1.46f, Mathf.Sin(a) * 0.84f);
                Box($"Pod_Rib_{i}", pod, rp, new Vector3(0.10f, 2.40f, 0.10f), _darkMetal);
            }
            // Overhead braided cables feeding pod
            BuildPipeRun(parent, "Pod_Cable1", new Vector3(17.75f, 2.85f, -2.5f), new Vector3(17.75f, 3.55f, -2.5f), 0.08f, _copper);

            // Steel Lab Console with glowing amber/cyan screens along South wall
            Transform con = Group("EastLab_Console", parent).transform;
            con.position = new Vector3(14.5f, 0f, -4.35f);
            Box("Con_Body", con, new Vector3(0f, 0.62f, 0f), new Vector3(2.8f, 1.24f, 0.82f), _locker);
            Box("Con_Screen1", con, new Vector3(-0.75f, 1.18f, 0.43f), new Vector3(0.78f, 0.46f, 0.05f), _cyan).transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            Box("Con_Screen2", con, new Vector3(0.75f, 1.18f, 0.43f), new Vector3(0.78f, 0.46f, 0.05f), _amber).transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            Box("Con_HazardBase", con, new Vector3(0f, 0.06f, 0.42f), new Vector3(2.8f, 0.12f, 0.04f), _hazard);
        }

        private static void BuildCorridorDetails(Transform parent)
        {
            // Fire extinguishers mounted in red wall brackets (clear of walkway!)
            BuildFireExtinguisher(parent, "Ext_Hub_W", new Vector3(-5.85f, 1.15f, -2.6f));
            BuildFireExtinguisher(parent, "Ext_NorthCorr", new Vector3(-1.35f, 1.15f, 7.6f));
            BuildFireExtinguisher(parent, "Ext_Medbay", new Vector3(-10.15f, 1.15f, -2.6f));
            BuildFireExtinguisher(parent, "Ext_EastLab", new Vector3(10.15f, 1.15f, -2.6f));

            // Recessed wall conduit junction boxes
            Box("Junction_WestCorr", parent, new Vector3(-8.0f, 1.55f, 1.44f), new Vector3(0.55f, 0.68f, 0.10f), _darkMetal);
            Box("Junction_EastCorr", parent, new Vector3(8.0f, 1.55f, -1.44f), new Vector3(0.55f, 0.68f, 0.10f), _darkMetal);
            Box("Junction_NWLoop", parent, new Vector3(-15.92f, 1.55f, 9.6f), new Vector3(0.10f, 0.68f, 0.55f), _darkMetal);
            Box("Junction_NELoop", parent, new Vector3(15.92f, 1.55f, 9.6f), new Vector3(0.10f, 0.68f, 0.55f), _darkMetal);

            // Baseboard rubble/debris patches
            Box("Rubble_Hub1", parent, new Vector3(4.9f, 0.05f, 1.9f), new Vector3(0.24f, 0.10f, 0.18f), _concrete);
            Box("Rubble_Hub2", parent, new Vector3(4.7f, 0.04f, 2.15f), new Vector3(0.16f, 0.08f, 0.14f), _rust);
            Box("Rubble_North1", parent, new Vector3(1.2f, 0.04f, 8.8f), new Vector3(0.20f, 0.08f, 0.16f), _concrete);
        }

        private static void BuildFireExtinguisher(Transform parent, string name, Vector3 pos)
        {
            Transform g = Group(name, parent).transform;
            g.position = pos;
            Cyl("Tank", g, Vector3.zero, new Vector3(0.18f, 0.28f, 0.18f), Quaternion.identity, _extRed);
            Cyl("Nozzle", g, new Vector3(0f, 0.31f, 0f), new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, _darkMetal);
        }

        private static void BuildCrate(Transform parent, string name, Vector3 pos, Vector3 scale, float rotY)
        {
            GameObject go = Box(name, parent, pos, scale, _cardboard);
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Box("Strap", go.transform, Vector3.zero, new Vector3(1.03f, 0.12f, 1.03f), _darkMetal);
        }

        private static void BuildOilDrum(Transform parent, string name, Vector3 pos, Material bodyMat = null)
        {
            Transform g = Group(name, parent).transform;
            g.position = pos;
            Cyl("Drum", g, Vector3.zero, new Vector3(0.56f, 0.45f, 0.56f), Quaternion.identity, bodyMat != null ? bodyMat : _rust);
            Cyl("RimT", g, new Vector3(0f, 0.43f, 0f), new Vector3(0.60f, 0.025f, 0.60f), Quaternion.identity, _darkMetal);
            Cyl("RimB", g, new Vector3(0f, -0.43f, 0f), new Vector3(0.60f, 0.025f, 0.60f), Quaternion.identity, _darkMetal);
        }

        private static GameObject Group(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            _meshCount++;
            return go;
        }

        private static GameObject Cyl(string name, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            _meshCount++;
            return go;
        }

        private static void LoadOrCreateMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            _rust = LoadMat("Mat_RustedMetal");
            _concrete = LoadMat("Mat_Concrete_Dark");
            _hazard = LoadMat("Mat_HazardStripe");
            _grate = LoadMat("Mat_Grate_Industrial");
            _ceiling = LoadMat("Mat_Ceiling_Dark");
            _locker = LoadMat("Mat_LockerSteel");
            _amber = LoadMat("Mat_Emissive_HazardAmber");
            _cyan = LoadMat("Mat_Emissive_PowerCellCyan");
            _crimson = LoadMat("Mat_Emissive_CrimsonAlarm");
            _green = LoadMat("Mat_Emissive_ExitGreen");

            _darkMetal = GetOrCreateLit(lit, "Mat_Prop_DarkSteel", new Color(0.11f, 0.12f, 0.135f, 1f), 0.85f, 0.48f);
            _copper = GetOrCreateLit(lit, "Mat_Prop_CopperPipe", new Color(0.45f, 0.25f, 0.16f, 1f), 0.80f, 0.52f);
            _duct = GetOrCreateLit(lit, "Mat_Prop_GalvanizedDuct", new Color(0.32f, 0.35f, 0.37f, 1f), 0.72f, 0.44f);
            _extRed = GetOrCreateLit(lit, "Mat_Prop_FireRed", new Color(0.58f, 0.10f, 0.08f, 1f), 0.35f, 0.55f);
            _cardboard = GetOrCreateLit(lit, "Mat_Prop_CrateBrown", new Color(0.30f, 0.23f, 0.16f, 1f), 0.05f, 0.20f);
            _sheet = GetOrCreateLit(lit, "Mat_Prop_MedSheet", new Color(0.54f, 0.56f, 0.52f, 1f), 0.0f, 0.16f);

            _fluoCool = GetOrCreateEmissive(lit, "Mat_Fluo_Cool", new Color(0.75f, 0.85f, 0.92f, 1f), new Color(0.78f, 0.88f, 1.0f) * 2.8f);
            _fluoWarm = GetOrCreateEmissive(lit, "Mat_Fluo_Warm", new Color(0.95f, 0.72f, 0.42f, 1f), new Color(1.0f, 0.66f, 0.30f) * 2.8f);

            string glassPath = "Assets/_Project/Materials/Mat_Prop_PodGlass.mat";
            _glass = AssetDatabase.LoadAssetAtPath<Material>(glassPath);
            if (_glass == null)
            {
                _glass = new Material(lit);
                AssetDatabase.CreateAsset(_glass, glassPath);
            }
            _glass.SetFloat("_Surface", 1f);
            _glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            _glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            _glass.SetInt("_ZWrite", 0);
            _glass.renderQueue = (int)RenderQueue.Transparent;
            _glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _glass.SetColor("_BaseColor", new Color(0.28f, 0.65f, 0.72f, 0.28f));
            _glass.SetFloat("_Metallic", 0.15f);
            _glass.SetFloat("_Smoothness", 0.92f);
            EditorUtility.SetDirty(_glass);
        }

        private static Material LoadMat(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{name}.mat");
        }

        private static Material GetOrCreateLit(Shader lit, string name, Color col, float met, float sm)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Smoothness", sm);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GetOrCreateEmissive(Shader lit, string name, Color col, Color emissive)
        {
            Material m = GetOrCreateLit(lit, name, col, 0.0f, 0.5f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissive);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
