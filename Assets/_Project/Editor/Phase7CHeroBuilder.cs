using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using DeadSignal.AI;
using DeadSignal.Gameplay;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 7C Hero Asset Overhaul:
    /// - Recessed East Lab Con_Screen1/2 console housing + crisp ECG Medbay monitor
    /// - Sculpted articulated bio-mechanical Subject-04 (Stalker_AI.prefab)
    /// - Matching sculpted GazeScare_Trigger.prefab with crisp rim backlight
    /// - Upgraded PowerCell, HidingLocker (01-04 stencils), PowerPanel, Blast Doors,
    ///   CrowbarVent, CrowbarCabinet, Crowbar, Keycard, and LoreNote clipboards.
    /// Zero new colliders on visuals; root colliders, layers, tags & NavMesh untouched.
    /// </summary>
    public static class Phase7CHeroBuilder
    {
        private static ProceduralHeroAssets.AssetPack _pack;
        private static Material _rust;
        private static Material _hazard;
        private static Material _locker;
        private static Material _cyan;
        private static Material _crimson;
        private static Material _green;
        private static Material _amber;
        private static Material _darkSteel;

        [MenuItem("DeadSignal/Phase 7C - Upgrade Hero Props & Subject-04")]
        public static string BuildAll()
        {
            _pack = ProceduralHeroAssets.EnsureAllAssets();
            _rust = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
            _hazard = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_HazardStripe.mat");
            _locker = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_LockerSteel.mat");
            _cyan = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Emissive_PowerCellCyan.mat");
            _crimson = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Emissive_CrimsonAlarm.mat");
            _green = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Emissive_ExitGreen.mat");
            _amber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Emissive_HazardAmber.mat");
            _darkSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Prop_DarkSteel.mat");

            UpgradeStalkerPrefab();
            UpgradeGazeScarePrefab();
            UpgradePowerCellPrefab();
            UpgradeHidingLockerPrefab();

            FixEastLabConsoleAndMedbayMonitor();
            UpgradePowerPanel();
            UpgradeBlastDoor("ExitDoor", 1.80f, 2.50f, 0.16f, true, false);
            UpgradeBlastDoor("KeycardDoor", 0.16f, 2.50f, 1.80f, false, false);
            UpgradeBlastDoor("OneWayLatchDoor", 1.80f, 2.50f, 0.16f, false, true);
            UpgradeCrowbarVent();
            UpgradeCrowbarCabinet();
            UpgradeCrowbarItem();
            UpgradeKeycardItem();
            UpgradeLoreNotes();
            ApplyLockerStencilNumbers();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            return "PHASE_7C_COMPLETE";
        }

        // ------------------------------------------------------------------
        // A. Articulated Bio-Mechanical Subject-04 (Stalker_AI.prefab)
        // ------------------------------------------------------------------
        private static void UpgradeStalkerPrefab()
        {
            string path = "Assets/_Project/Prefabs/Stalker_AI.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform oldVis = root.transform.Find("Visual_Root");
                if (oldVis != null) Object.DestroyImmediate(oldVis.gameObject);

                GameObject vis = BuildSculptedCreature("Visual_Root", root.transform, 10, false, out Transform headPiv, out Transform chestPiv, out Transform armLPiv, out Transform armRPiv, out Renderer emberRend);

                // Exact EyeOrigin preservation for StalkerVision & CaughtSequence
                GameObject eye = new GameObject("EyeOrigin");
                eye.layer = 0;
                eye.transform.SetParent(vis.transform, false);
                eye.transform.localPosition = new Vector3(0f, 1.82f, 0.22f);
                eye.transform.localRotation = Quaternion.identity;

                // Wire StalkerAI serialized hooks cleanly
                StalkerAI ai = root.GetComponent<StalkerAI>();
                if (ai != null)
                {
                    SerializedObject so = new SerializedObject(ai);
                    so.FindProperty("visualRoot").objectReferenceValue = vis.transform;
                    so.FindProperty("headPivot").objectReferenceValue = headPiv;
                    so.FindProperty("chestPivot").objectReferenceValue = chestPiv;
                    so.FindProperty("armLeftPivot").objectReferenceValue = armLPiv;
                    so.FindProperty("armRightPivot").objectReferenceValue = armRPiv;
                    so.FindProperty("chestEmberRenderer").objectReferenceValue = emberRend;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                // Wire StalkerVision eyeOrigin to new EyeOrigin
                StalkerVision vision = root.GetComponent<StalkerVision>();
                if (vision != null)
                {
                    SerializedObject so = new SerializedObject(vision);
                    so.FindProperty("eyeOrigin").objectReferenceValue = eye.transform;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeGazeScarePrefab()
        {
            string path = "Assets/_Project/Prefabs/GazeScare_Trigger.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform oldVis = root.transform.Find("ScareVisual");
                if (oldVis != null) Object.DestroyImmediate(oldVis.gameObject);

                GameObject vis = BuildSculptedCreature("ScareVisual", root.transform, 0, true, out _, out _, out _, out _, out _);

                // Crisp dual rim backlight behind silhouette so it pops unmistakably during the 0.60s flash
                GameObject rimGo = new GameObject("Scare_RimLight_Back");
                rimGo.layer = 0;
                rimGo.transform.SetParent(vis.transform, false);
                rimGo.transform.localPosition = new Vector3(0f, 1.92f, -0.58f);
                Light rim = rimGo.AddComponent<Light>();
                rim.type = LightType.Point;
                rim.color = new Color(1.0f, 0.18f, 0.14f);
                rim.intensity = 10.5f;
                rim.range = 4.6f;
                rim.shadows = LightShadows.None;

                GameObject fillGo = new GameObject("Scare_ColdGlint");
                fillGo.layer = 0;
                fillGo.transform.SetParent(vis.transform, false);
                fillGo.transform.localPosition = new Vector3(0.28f, 1.45f, 0.55f);
                Light fill = fillGo.AddComponent<Light>();
                fill.type = LightType.Point;
                fill.color = new Color(0.55f, 0.72f, 0.90f);
                fill.intensity = 2.4f;
                fill.range = 3.2f;
                fill.shadows = LightShadows.None;

                vis.SetActive(false);

                // Wire GazeJumpscare scareVisual ref
                DeadSignal.Horror.GazeJumpscare gj = root.GetComponent<DeadSignal.Horror.GazeJumpscare>();
                if (gj != null)
                {
                    SerializedObject so = new SerializedObject(gj);
                    so.FindProperty("scareVisual").objectReferenceValue = vis;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject BuildSculptedCreature(
            string rootName, Transform parent, int layer, bool isGazeClone,
            out Transform headPivot, out Transform chestPivot,
            out Transform armLPivot, out Transform armRPivot,
            out Renderer emberRenderer)
        {
            GameObject vis = Empty(rootName, parent, layer);

            // --- Pelvis / Gaunt Hips ---
            Box("Pelvis", vis.transform, layer, new Vector3(0f, 0.92f, 0.00f), new Vector3(0.32f, 0.16f, 0.22f), Quaternion.Euler(4f, 0f, 0f), _pack.BioFlesh);
            Box("Belt_Harness", vis.transform, layer, new Vector3(0f, 0.95f, 0.01f), new Vector3(0.35f, 0.055f, 0.24f), Quaternion.identity, _pack.StalkerArmor);

            // --- Legs & Heavy Iron Shackles (grounded at Y = 0) ---
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * 0.145f;
                // Slightly bent reverse-knee horror stance with thicker bio-mass thighs
                MeshPart($"Thigh_{tag}", vis.transform, layer, _pack.TaperedLimb, new Vector3(x, 0.72f, 0.03f), new Vector3(1.52f, 0.48f, 1.60f), Quaternion.Euler(-11f, 0f, side * 3f), _pack.BioFlesh);
                Box($"KneeJoint_{tag}", vis.transform, layer, new Vector3(x, 0.50f, 0.07f), new Vector3(0.095f, 0.095f, 0.105f), Quaternion.identity, _pack.BioBone);
                MeshPart($"Shin_{tag}", vis.transform, layer, _pack.TaperedLimb, new Vector3(x, 0.28f, 0.02f), new Vector3(1.18f, 0.48f, 1.25f), Quaternion.Euler(12f, 0f, 0f), _pack.BioFlesh);

                // Heavy rusted ankle shackle
                Cyl($"AnkleShackle_{tag}", vis.transform, layer, new Vector3(x, 0.14f, -0.01f), new Vector3(0.115f, 0.035f, 0.115f), Quaternion.identity, _pack.StalkerArmor);
                Box($"ShackleLug_{tag}", vis.transform, layer, new Vector3(x + side * 0.06f, 0.14f, 0.0f), new Vector3(0.03f, 0.03f, 0.05f), Quaternion.identity, _pack.StalkerDarkMetal);

                // Grounded containment boot (bottom exactly Y = 0.00)
                Box($"BootSole_{tag}", vis.transform, layer, new Vector3(x, 0.03f, 0.035f), new Vector3(0.135f, 0.06f, 0.26f), Quaternion.identity, _pack.StalkerDarkMetal);
                Box($"BootToe_{tag}", vis.transform, layer, new Vector3(x, 0.065f, 0.11f), new Vector3(0.12f, 0.045f, 0.10f), Quaternion.Euler(12f, 0f, 0f), _pack.StalkerArmor);
            }

            // --- Chest & Segmented Ribcage Pivot ---
            GameObject chestGo = Empty("Chest_Pivot", vis.transform, layer);
            chestGo.transform.localPosition = new Vector3(0f, 1.00f, 0.02f);
            chestPivot = chestGo.transform;

            // Fuller gaunt waist abdomen + hunched upper torso bio-mass (no stick-figure gap!)
            MeshPart("Abdomen", chestGo.transform, layer, _pack.TaperedLimb, new Vector3(0f, 0.12f, 0.0f), new Vector3(2.45f, 0.34f, 1.95f), Quaternion.Euler(8f, 0f, 0f), _pack.BioFlesh);
            // Upper ribcage dark core mass + hunched trapezius carapace connecting shoulders to skull
            MeshPart("RibCore", chestGo.transform, layer, _pack.TaperedLimb, new Vector3(0f, 0.35f, 0.03f), new Vector3(3.45f, 0.42f, 2.55f), Quaternion.Euler(10f, 0f, 0f), _pack.BioFlesh);
            Sphere("HunchMass_Back", chestGo.transform, layer, new Vector3(0f, 0.52f, -0.02f), new Vector3(0.42f, 0.30f, 0.34f), _pack.BioFlesh);
            Sphere("Deltoid_L", chestGo.transform, layer, new Vector3(-0.30f, 0.51f, 0.06f), new Vector3(0.22f, 0.22f, 0.22f), _pack.BioFlesh);
            Sphere("Deltoid_R", chestGo.transform, layer, new Vector3(0.30f, 0.51f, 0.06f), new Vector3(0.22f, 0.22f, 0.22f), _pack.BioFlesh);

            // Inner glowing crimson-amber chest core ember visible between ribs
            GameObject ember = Box("Chest_CoreEmber", chestGo.transform, layer, new Vector3(0f, 0.32f, 0.105f), new Vector3(0.055f, 0.19f, 0.03f), Quaternion.Euler(8f, 0f, 0f), _pack.CoreEmber);
            emberRenderer = ember.GetComponent<Renderer>();

            // 5 pairs of sculpted curved ribs framing the hollow cavity
            for (int r = 0; r < 5; r++)
            {
                float ry = 0.21f + r * 0.062f;
                float rScale = Mathf.Lerp(0.86f, 1.08f, Mathf.Sin((r / 4f) * Mathf.PI));
                MeshPart($"Rib_R_{r}", chestGo.transform, layer, _pack.RibArc, new Vector3(0f, ry, 0.01f), new Vector3(rScale, 1.0f, rScale), Quaternion.Euler(8f, 0f, 0f), _pack.BioBone);
                MeshPart($"Rib_L_{r}", chestGo.transform, layer, _pack.RibArc, new Vector3(0f, ry, 0.01f), new Vector3(-rScale, 1.0f, rScale), Quaternion.Euler(8f, 0f, 0f), _pack.BioBone);
            }

            // Sternum containment bar
            Box("SternumBar", chestGo.transform, layer, new Vector3(0f, 0.35f, 0.155f), new Vector3(0.045f, 0.28f, 0.025f), Quaternion.Euler(8f, 0f, 0f), _pack.StalkerDarkMetal);

            // 7 exposed hunched spine vertebrae running up the back
            for (int v = 0; v < 7; v++)
            {
                float vt = v / 6f;
                Vector3 vPos = new Vector3(0f, 0.08f + vt * 0.62f, -0.095f + Mathf.Sin(vt * Mathf.PI) * -0.035f + vt * 0.04f);
                MeshPart($"Spine_{v}", chestGo.transform, layer, _pack.Vertebra, vPos, Vector3.one * Mathf.Lerp(1.05f, 0.85f, vt), Quaternion.Euler(12f + vt * 18f, 0f, 0f), _pack.BioBone);
            }

            // Asymmetric bolted scrap-steel shoulder harness & collar
            Box("Harness_CrossBar", chestGo.transform, layer, new Vector3(0f, 0.52f, 0.07f), new Vector3(0.68f, 0.09f, 0.24f), Quaternion.Euler(8f, 0f, 0f), _pack.StalkerDarkMetal);
            // Heavy rusted containment collar
            Cyl("Collar_Ring", chestGo.transform, layer, new Vector3(0f, 0.61f, 0.10f), new Vector3(0.28f, 0.045f, 0.26f), Quaternion.Euler(12f, 0f, 0f), _pack.StalkerArmor);
            for (int b = 0; b < 4; b++)
            {
                float ang = b * 90f * Mathf.Deg2Rad + 0.4f;
                Box($"CollarBolt_{b}", chestGo.transform, layer, new Vector3(Mathf.Cos(ang) * 0.132f, 0.61f, 0.10f + Mathf.Sin(ang) * 0.125f), new Vector3(0.024f, 0.024f, 0.024f), Quaternion.identity, _pack.StalkerDarkMetal);
            }

            // Mismatched asymmetric shoulder pauldrons (larger bolted plate on left, torn jagged bracket on right)
            Box("Pauldron_L_Big", chestGo.transform, layer, new Vector3(-0.34f, 0.55f, 0.06f), new Vector3(0.24f, 0.14f, 0.29f), Quaternion.Euler(10f, -8f, 22f), _pack.StalkerArmor);
            Box("Pauldron_L_Rim", chestGo.transform, layer, new Vector3(-0.38f, 0.60f, 0.06f), new Vector3(0.16f, 0.03f, 0.30f), Quaternion.Euler(10f, -8f, 26f), _pack.StalkerDarkMetal);
            Box("Pauldron_R_Frame", chestGo.transform, layer, new Vector3(0.32f, 0.53f, 0.07f), new Vector3(0.16f, 0.08f, 0.21f), Quaternion.Euler(14f, 10f, -18f), _pack.StalkerDarkMetal);
            Box("Harness_Pack", chestGo.transform, layer, new Vector3(0f, 0.44f, -0.14f), new Vector3(0.26f, 0.26f, 0.12f), Quaternion.Euler(10f, 0f, 0f), _pack.StalkerArmor);

            // Snapped hanging hydraulic hoses / trailing dark cables
            MeshPart("Hose_L1", chestGo.transform, layer, _pack.TubeArc, new Vector3(-0.22f, 0.54f, -0.08f), Vector3.one, Quaternion.Euler(6f, 24f, 14f), _pack.RubberCable);
            MeshPart("Hose_R1", chestGo.transform, layer, _pack.TubeArc, new Vector3(0.21f, 0.52f, -0.09f), Vector3.one * 0.92f, Quaternion.Euler(10f, -20f, -12f), _pack.RubberCable);
            MeshPart("Hose_Shoulder", chestGo.transform, layer, _pack.TubeArcShort, new Vector3(-0.30f, 0.52f, 0.12f), Vector3.one, Quaternion.Euler(4f, 140f, 8f), _pack.RubberCable);

            // --- Articulated Arms + Multi-Digit Razor Claws ---
            armLPivot = BuildClawedArm("Arm_L_Pivot", vis.transform, layer, -1, new Vector3(-0.38f, 1.50f, 0.07f), isGazeClone);
            armRPivot = BuildClawedArm("Arm_R_Pivot", vis.transform, layer, 1, new Vector3(0.38f, 1.50f, 0.07f), isGazeClone);

            // --- Elongated Skull / Respirator Head Pivot ---
            GameObject headGo = Empty("Head_Pivot", vis.transform, layer);
            headGo.transform.localPosition = new Vector3(0f, 1.66f, 0.12f);
            headPivot = headGo.transform;

            MeshPart("Neck", headGo.transform, layer, _pack.TaperedLimb, new Vector3(0f, 0.04f, -0.01f), new Vector3(1.1f, 0.15f, 1.2f), Quaternion.Euler(18f, 0f, 0f), _pack.BioFlesh);
            MeshPart("Skull", headGo.transform, layer, _pack.SkullCranium, new Vector3(0f, 0.18f, 0.04f), Vector3.one * 1.05f, Quaternion.Euler(4f, 0f, 0f), _pack.BioFlesh);

            // Corroded steel brow plate + respirator jaw grille
            Box("BrowPlate", headGo.transform, layer, new Vector3(0f, 0.255f, 0.13f), new Vector3(0.155f, 0.032f, 0.07f), Quaternion.Euler(14f, 0f, 0f), _pack.StalkerArmor);
            Box("JawCasing", headGo.transform, layer, new Vector3(0f, 0.095f, 0.125f), new Vector3(0.11f, 0.095f, 0.095f), Quaternion.Euler(8f, 0f, 0f), _pack.StalkerDarkMetal);
            for (int g = -1; g <= 1; g++)
            {
                Box($"JawSlit_{g}", headGo.transform, layer, new Vector3(g * 0.028f, 0.095f, 0.175f), new Vector3(0.012f, 0.07f, 0.012f), Quaternion.Euler(8f, 0f, 0f), _pack.BioBone);
            }
            // Side respirator canister stub
            Cyl("RespFilter_L", headGo.transform, layer, new Vector3(-0.088f, 0.11f, 0.10f), new Vector3(0.055f, 0.035f, 0.055f), Quaternion.Euler(0f, 0f, 90f), _pack.StalkerArmor);

            // Deep recessed eye sockets + tiny piercing pinpoint crimson optic lenses
            Box("Socket_L", headGo.transform, layer, new Vector3(-0.048f, 0.195f, 0.158f), new Vector3(0.044f, 0.034f, 0.024f), Quaternion.identity, _pack.RubberCable);
            Box("Socket_R", headGo.transform, layer, new Vector3(0.048f, 0.195f, 0.158f), new Vector3(0.044f, 0.034f, 0.024f), Quaternion.identity, _pack.RubberCable);
            Sphere("Optic_L", headGo.transform, layer, new Vector3(-0.046f, 0.195f, 0.172f), new Vector3(0.022f, 0.017f, 0.016f), _pack.OpticRed);
            Sphere("Optic_R", headGo.transform, layer, new Vector3(0.046f, 0.195f, 0.172f), new Vector3(0.022f, 0.017f, 0.016f), _pack.OpticRed);

            // Head antenna / fractured neural bolt sticking asymmetrically from right temple
            Cyl("NeuralPin", headGo.transform, layer, new Vector3(0.095f, 0.25f, 0.01f), new Vector3(0.014f, 0.11f, 0.014f), Quaternion.Euler(-12f, 0f, -24f), _pack.ForgedSteel);

            return vis;
        }

        private static Transform BuildClawedArm(string pivotName, Transform parent, int layer, int side, Vector3 localPos, bool spreadOut)
        {
            GameObject piv = Empty(pivotName, parent, layer);
            piv.transform.localPosition = localPos;
            piv.transform.localRotation = Quaternion.Euler(spreadOut ? -20f : -10f, 0f, side * (spreadOut ? 18f : 11f));

            // Crooked predatory arm: upper arm angled slightly out/back, forearm bent forward & inward with splayed claws
            MeshPart("UpperArm", piv.transform, layer, _pack.TaperedLimb, new Vector3(side * 0.03f, -0.21f, -0.01f), new Vector3(1.38f, 0.46f, 1.42f), Quaternion.Euler(10f, 0f, side * 12f), _pack.BioFlesh);
            Box("ElbowCap", piv.transform, layer, new Vector3(side * 0.07f, -0.42f, -0.04f), new Vector3(0.088f, 0.082f, 0.095f), Quaternion.identity, _pack.StalkerArmor);

            // Jointed bent forearm reaching menacingly forward
            GameObject fore = Empty("Forearm_Joint", piv.transform, layer);
            fore.transform.localPosition = new Vector3(side * 0.065f, -0.43f, -0.03f);
            fore.transform.localRotation = Quaternion.Euler(-44f, side * -12f, side * -14f);

            MeshPart("Forearm", fore.transform, layer, _pack.TaperedLimb, new Vector3(0f, -0.24f, 0.0f), new Vector3(1.18f, 0.50f, 1.22f), Quaternion.identity, _pack.BioFlesh);
            Cyl("WristClamp", fore.transform, layer, new Vector3(0f, -0.46f, 0.0f), new Vector3(0.090f, 0.030f, 0.090f), Quaternion.identity, _pack.StalkerDarkMetal);

            // Palm + 4 jagged elongated claw fingers
            Box("Palm", fore.transform, layer, new Vector3(0f, -0.52f, 0.01f), new Vector3(0.085f, 0.10f, 0.050f), Quaternion.identity, _pack.BioFlesh);
            for (int f = 0; f < 4; f++)
            {
                float fx = (f - 1.5f) * 0.025f;
                float clawScale = (f == 1 || f == 2) ? 1.22f : 0.96f;
                MeshPart($"Claw_{f}", fore.transform, layer, _pack.ClawFinger, new Vector3(fx, -0.55f, 0.015f), new Vector3(1.08f, clawScale, 1.08f), Quaternion.Euler(-12f, (f - 1.5f) * 14f, (f - 1.5f) * 4f), _pack.BioBone);
            }
            return piv.transform;
        }

        // ------------------------------------------------------------------
        // B. PowerCell.prefab (Industrial Plasma Canister + Cyan Reflection Fill)
        // ------------------------------------------------------------------
        private static void UpgradePowerCellPrefab()
        {
            string path = "Assets/_Project/Prefabs/PowerCell.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                // Preserve root CapsuleCollider & PowerCellPickup; replace visual children
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                }

                GameObject vis = Empty("Visual_Root", root.transform, 0);
                // Bright cyan plasma core tube
                Cyl("Core_Plasma", vis.transform, 0, Vector3.zero, new Vector3(0.155f, 0.165f, 0.155f), Quaternion.identity, _cyan);
                // Ribbed cooling fins hugging core
                for (int r = -1; r <= 1; r++)
                {
                    Cyl($"CoolingFin_{r}", vis.transform, 0, new Vector3(0f, r * 0.075f, 0f), new Vector3(0.195f, 0.014f, 0.195f), Quaternion.identity, _darkSteel);
                }
                // Heavy bolted steel endcaps
                Cyl("Cap_Top", vis.transform, 0, new Vector3(0f, 0.185f, 0f), new Vector3(0.24f, 0.036f, 0.24f), Quaternion.identity, _rust);
                Cyl("Cap_TopRim", vis.transform, 0, new Vector3(0f, 0.215f, 0f), new Vector3(0.18f, 0.014f, 0.18f), Quaternion.identity, _pack.ForgedSteel);
                Cyl("Cap_Bot", vis.transform, 0, new Vector3(0f, -0.185f, 0f), new Vector3(0.24f, 0.036f, 0.24f), Quaternion.identity, _rust);
                Cyl("Cap_BotBase", vis.transform, 0, new Vector3(0f, -0.215f, 0f), new Vector3(0.21f, 0.014f, 0.21f), Quaternion.identity, _darkSteel);

                // 4 vertical protective cage bars + top grab handles
                for (int i = 0; i < 4; i++)
                {
                    float ang = i * 90f * Mathf.Deg2Rad + Mathf.PI * 0.25f;
                    Cyl($"CageBar_{i}", vis.transform, 0, new Vector3(Mathf.Cos(ang) * 0.106f, 0f, Mathf.Sin(ang) * 0.106f), new Vector3(0.018f, 0.18f, 0.018f), Quaternion.identity, _pack.ForgedSteel);
                    Box($"BoltT_{i}", vis.transform, 0, new Vector3(Mathf.Cos(ang) * 0.095f, 0.222f, Mathf.Sin(ang) * 0.095f), new Vector3(0.022f, 0.018f, 0.022f), Quaternion.identity, _pack.BrassBronze);
                }
                Box("GrabHandle_Bar", vis.transform, 0, new Vector3(0f, 0.255f, 0f), new Vector3(0.16f, 0.018f, 0.022f), Quaternion.identity, _hazard);
                Box("GrabHandle_PostL", vis.transform, 0, new Vector3(-0.072f, 0.232f, 0f), new Vector3(0.018f, 0.042f, 0.022f), Quaternion.identity, _darkSteel);
                Box("GrabHandle_PostR", vis.transform, 0, new Vector3(0.072f, 0.232f, 0f), new Vector3(0.018f, 0.042f, 0.022f), Quaternion.identity, _darkSteel);

                // Subtle coiled side conduit
                MeshPart("SideConduit", vis.transform, 0, _pack.TubeArcShort, new Vector3(0.115f, 0.14f, 0f), Vector3.one * 0.85f, Quaternion.Euler(0f, 90f, 0f), _pack.RubberCable);

                // Small short-range cyan fill light casting crisp wet-puddle reflections nearby
                GameObject lg = new GameObject("Cell_CyanGlow");
                lg.layer = 0;
                lg.transform.SetParent(vis.transform, false);
                lg.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                Light l = lg.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.18f, 0.88f, 1.0f);
                l.intensity = 1.6f;
                l.range = 3.6f;
                l.shadows = LightShadows.None;

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------------
        // C. HidingLocker.prefab (Riveted Industrial Steel + Louvers + Peek Slit)
        // ------------------------------------------------------------------
        private static void UpgradeHidingLockerPrefab()
        {
            string path = "Assets/_Project/Prefabs/HidingLocker.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform door = root.transform.Find("Locker_DoorSlit");
                if (door != null)
                {
                    // Remove old detail group if re-running
                    Transform oldDet = door.Find("Door_HeroDetails");
                    if (oldDet != null) Object.DestroyImmediate(oldDet.gameObject);

                    GameObject det = Empty("Door_HeroDetails", door, 0);
                    // Side riveted door trim frames
                    Box("Trim_L", det.transform, 0, new Vector3(-0.405f, 1.05f, 0.398f), new Vector3(0.045f, 2.04f, 0.035f), Quaternion.identity, _darkSteel);
                    Box("Trim_R", det.transform, 0, new Vector3(0.405f, 1.05f, 0.398f), new Vector3(0.045f, 2.04f, 0.035f), Quaternion.identity, _darkSteel);
                    Box("Trim_Top", det.transform, 0, new Vector3(0f, 2.06f, 0.398f), new Vector3(0.86f, 0.048f, 0.035f), Quaternion.identity, _darkSteel);
                    Box("Trim_Bot", det.transform, 0, new Vector3(0f, 0.04f, 0.398f), new Vector3(0.86f, 0.055f, 0.035f), Quaternion.identity, _hazard);

                    // Beveled interior & exterior framing around eye-height peek slit (Y ~ 1.52..1.66)
                    Box("SlitFrame_Top", det.transform, 0, new Vector3(0f, 1.668f, 0.378f), new Vector3(0.82f, 0.026f, 0.072f), Quaternion.identity, _darkSteel);
                    Box("SlitFrame_Bot", det.transform, 0, new Vector3(0f, 1.522f, 0.378f), new Vector3(0.82f, 0.026f, 0.072f), Quaternion.identity, _darkSteel);
                    Box("SlitFrame_L", det.transform, 0, new Vector3(-0.37f, 1.595f, 0.378f), new Vector3(0.08f, 0.125f, 0.072f), Quaternion.identity, _darkSteel);
                    Box("SlitFrame_R", det.transform, 0, new Vector3(0.37f, 1.595f, 0.378f), new Vector3(0.08f, 0.125f, 0.072f), Quaternion.identity, _darkSteel);

                    // Lower louvered vent slats
                    for (int i = 0; i < 6; i++)
                    {
                        Box($"LouverBot_{i}", det.transform, 0, new Vector3(0f, 0.28f + i * 0.068f, 0.402f), new Vector3(0.56f, 0.022f, 0.025f), Quaternion.Euler(28f, 0f, 0f), _darkSteel);
                    }
                    // Upper louvered vent slats
                    for (int i = 0; i < 3; i++)
                    {
                        Box($"LouverTop_{i}", det.transform, 0, new Vector3(0f, 1.80f + i * 0.062f, 0.402f), new Vector3(0.56f, 0.022f, 0.025f), Quaternion.Euler(28f, 0f, 0f), _darkSteel);
                    }

                    // Recessed latch handle + padlock hasp
                    Box("Handle_Plate", det.transform, 0, new Vector3(-0.30f, 1.06f, 0.402f), new Vector3(0.095f, 0.24f, 0.024f), Quaternion.identity, _darkSteel);
                    Box("Handle_Grip", det.transform, 0, new Vector3(-0.30f, 1.06f, 0.425f), new Vector3(0.032f, 0.16f, 0.024f), Quaternion.identity, _pack.ForgedSteel);
                    Box("Padlock_Body", det.transform, 0, new Vector3(-0.23f, 1.01f, 0.425f), new Vector3(0.048f, 0.056f, 0.028f), Quaternion.identity, _pack.BrassBronze);

                    // Side hinges
                    for (int h = 0; h < 3; h++)
                    {
                        Cyl($"Hinge_{h}", det.transform, 0, new Vector3(0.418f, 0.35f + h * 0.68f, 0.398f), new Vector3(0.028f, 0.055f, 0.028f), Quaternion.identity, _rust);
                    }
                }

                // Interior corner framing ribs visible when peeking from inside
                Transform oldInt = root.transform.Find("Interior_Trim");
                if (oldInt != null) Object.DestroyImmediate(oldInt.gameObject);
                GameObject intr = Empty("Interior_Trim", root.transform, 0);
                Box("IntRib_L", intr.transform, 0, new Vector3(-0.38f, 1.05f, 0.22f), new Vector3(0.03f, 1.98f, 0.03f), Quaternion.identity, _darkSteel);
                Box("IntRib_R", intr.transform, 0, new Vector3(0.38f, 1.05f, 0.22f), new Vector3(0.03f, 1.98f, 0.03f), Quaternion.identity, _darkSteel);
                Box("IntShelf", intr.transform, 0, new Vector3(0f, 1.90f, -0.18f), new Vector3(0.76f, 0.028f, 0.36f), Quaternion.identity, _rust);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplyLockerStencilNumbers()
        {
            string[] names = { "HidingLocker_1_Hub", "HidingLocker_2_Medbay", "HidingLocker_3_Storage", "HidingLocker_4_EastLab" };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject go = GameObject.Find(names[i]);
                if (go == null) continue;
                Transform old = go.transform.Find("Stencil_UnitNumber");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Stencil_UnitNumber";
                quad.layer = 0;
                quad.transform.SetParent(go.transform, false);
                quad.transform.localPosition = new Vector3(0.04f, 1.24f, 0.405f);
                quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                quad.transform.localScale = new Vector3(0.36f, 0.27f, 1f);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.GetComponent<MeshRenderer>().sharedMaterial = _pack.LockerNums[i];
            }
        }

        // ------------------------------------------------------------------
        // D. Fix East Lab Console (Recessed Screens!) + West Medbay ECG
        // ------------------------------------------------------------------
        private static void FixEastLabConsoleAndMedbayMonitor()
        {
            GameObject eastCon = GameObject.Find("Dressing_EastLabProps/EastLab_Console");
            if (eastCon != null)
            {
                // Rebuild console cleanly with properly recessed tilted display bays, keyboard deck & LEDs
                for (int i = eastCon.transform.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(eastCon.transform.GetChild(i).gameObject);

                // Heavy base pedestal + hazard kickplate
                Box("Con_Base", eastCon.transform, 0, new Vector3(0f, 0.44f, 0f), new Vector3(2.84f, 0.88f, 0.84f), Quaternion.identity, _locker);
                Box("Con_HazardBase", eastCon.transform, 0, new Vector3(0f, 0.07f, 0.425f), new Vector3(2.84f, 0.14f, 0.03f), Quaternion.identity, _hazard);
                Box("Con_DeckLip", eastCon.transform, 0, new Vector3(0f, 0.895f, 0.08f), new Vector3(2.88f, 0.06f, 0.96f), Quaternion.identity, _darkSteel);

                // Sloped rear upper hood housing screens (deep enough so -18 deg screen is 100% flush/recessed!)
                Box("Con_UpperHood", eastCon.transform, 0, new Vector3(0f, 1.18f, -0.04f), new Vector3(2.82f, 0.56f, 0.68f), Quaternion.identity, _darkSteel);
                Box("Con_TopCap", eastCon.transform, 0, new Vector3(0f, 1.48f, -0.06f), new Vector3(2.86f, 0.055f, 0.72f), Quaternion.identity, _rust);

                // Two properly recessed angled bezel displays on the +Z front face of the upper hood
                BuildRecessedConsoleScreen("Bay_Amber", eastCon.transform, new Vector3(-0.72f, 1.19f, 0.305f), _pack.ScreenEastAmber, _amber);
                BuildRecessedConsoleScreen("Bay_Cyan", eastCon.transform, new Vector3(0.72f, 1.19f, 0.305f), _pack.ScreenEastCyan, _cyan);

                // Center status plate + lever switches + LED strip
                Box("Con_WarnPlate", eastCon.transform, 0, new Vector3(0f, 1.24f, 0.308f), new Vector3(0.46f, 0.24f, 0.02f), Quaternion.identity, _pack.PanelWarning);
                for (int i = -2; i <= 2; i++)
                {
                    Material led = i == 0 ? _crimson : (i < 0 ? _amber : _cyan);
                    Box($"LED_{i}", eastCon.transform, 0, new Vector3(i * 0.075f, 1.04f, 0.312f), new Vector3(0.032f, 0.022f, 0.022f), Quaternion.identity, led);
                }
                // Keyboard/switch deck resting flush on deck lip
                Box("KeyDeck_L", eastCon.transform, 0, new Vector3(-0.72f, 0.935f, 0.39f), new Vector3(0.68f, 0.032f, 0.24f), Quaternion.Euler(8f, 0f, 0f), _pack.RubberCable);
                Box("KeyDeck_R", eastCon.transform, 0, new Vector3(0.72f, 0.935f, 0.39f), new Vector3(0.68f, 0.032f, 0.24f), Quaternion.Euler(8f, 0f, 0f), _pack.RubberCable);
                // Side cable feed rising straight to ceiling
                Cyl("Con_CableFeed", eastCon.transform, 0, new Vector3(1.18f, 2.48f, -0.18f), new Vector3(0.085f, 1.02f, 0.085f), Quaternion.identity, _pack.RubberCable);
            }

            // Upgrade West Medbay vitals monitor screen texture
            GameObject med = GameObject.Find("Dressing_MedbayProps");
            if (med != null)
            {
                foreach (Transform t in med.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Contains("Vitals") && t.name.Contains("Screen"))
                    {
                        MeshRenderer mr = t.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = _pack.ScreenMedbayEcg;
                    }
                }
            }
        }

        private static void BuildRecessedConsoleScreen(string name, Transform parent, Vector3 localPos, Material screenMat, Material accentMat)
        {
            // Outer chamfered steel bezel slightly tilted UP toward standing player (normal points +Z/+Y)
            GameObject bay = Empty(name, parent, 0);
            bay.transform.localPosition = localPos;
            bay.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            // Recessed dark backplate sitting inside hood (bottom stays strictly behind +0.39 deck lip!)
            Box("Bezel_Top", bay.transform, 0, new Vector3(0f, 0.21f, 0.028f), new Vector3(0.84f, 0.042f, 0.075f), Quaternion.identity, _darkSteel);
            Box("Bezel_Bot", bay.transform, 0, new Vector3(0f, -0.21f, 0.028f), new Vector3(0.84f, 0.042f, 0.075f), Quaternion.identity, _darkSteel);
            Box("Bezel_L", bay.transform, 0, new Vector3(-0.395f, 0f, 0.028f), new Vector3(0.052f, 0.46f, 0.075f), Quaternion.identity, _darkSteel);
            Box("Bezel_R", bay.transform, 0, new Vector3(0.395f, 0f, 0.028f), new Vector3(0.052f, 0.46f, 0.075f), Quaternion.identity, _darkSteel);
            // Screen recessed inside bezel facing +Z (outward toward room!)
            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Screen_Face";
            screen.layer = 0;
            screen.transform.SetParent(bay.transform, false);
            screen.transform.localPosition = new Vector3(0f, 0f, 0.036f);
            screen.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            screen.transform.localScale = new Vector3(0.75f, 0.39f, 1f);
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.GetComponent<MeshRenderer>().sharedMaterial = screenMat;

            // Tiny power indicator LED on bezel corner
            Box("Bezel_LED", bay.transform, 0, new Vector3(0.34f, -0.21f, 0.068f), new Vector3(0.032f, 0.016f, 0.012f), Quaternion.identity, accentMat);
        }

        // ------------------------------------------------------------------
        // E. Hero Interactive Props (Counter-scaled Visual_Roots)
        // ------------------------------------------------------------------
        private static void UpgradePowerPanel()
        {
            GameObject go = GameObject.Find("PowerPanel");
            if (go == null) return;

            DisableRootRenderer(go);
            Transform vis = ResetCounterScaledVisual(go);

            // Thick bolted steel breaker cabinet
            Box("Cabinet_Body", vis, 0, new Vector3(0f, 0f, -0.02f), new Vector3(0.98f, 1.18f, 0.24f), Quaternion.identity, _darkSteel);
            Box("Cabinet_TrimTop", vis, 0, new Vector3(0f, 0.61f, 0.02f), new Vector3(1.04f, 0.06f, 0.30f), Quaternion.identity, _rust);
            Box("Cabinet_TrimBot", vis, 0, new Vector3(0f, -0.61f, 0.02f), new Vector3(1.04f, 0.06f, 0.30f), Quaternion.identity, _hazard);
            Box("Cabinet_RimL", vis, 0, new Vector3(-0.50f, 0f, 0.03f), new Vector3(0.05f, 1.24f, 0.28f), Quaternion.identity, _rust);
            Box("Cabinet_RimR", vis, 0, new Vector3(0.50f, 0f, 0.03f), new Vector3(0.05f, 1.24f, 0.28f), Quaternion.identity, _rust);

            // Warning stencil plate & analog dial gauges
            Box("Warn_Plate", vis, 0, new Vector3(0f, -0.02f, 0.11f), new Vector3(0.62f, 0.26f, 0.02f), Quaternion.identity, _pack.PanelWarning);
            for (int i = 0; i < 2; i++)
            {
                float gx = i == 0 ? -0.26f : 0.26f;
                Cyl($"GaugeRim_{i}", vis, 0, new Vector3(gx, -0.34f, 0.10f), new Vector3(0.20f, 0.028f, 0.20f), Quaternion.Euler(90f, 0f, 0f), _pack.BrassBronze);
                Cyl($"GaugeFace_{i}", vis, 0, new Vector3(gx, -0.34f, 0.118f), new Vector3(0.165f, 0.014f, 0.165f), Quaternion.Euler(90f, 0f, 0f), _pack.PanelGauge);
            }

            // Heavy throw-lever breaker switches
            for (int s = 0; s < 3; s++)
            {
                float sx = (s - 1) * 0.265f;
                // Caged bracket framing existing Bulb_1/2/3 at local y=+0.30, z=+0.125
                Box($"BulbCageT_{s}", vis, 0, new Vector3(sx, 0.42f, 0.135f), new Vector3(0.20f, 0.024f, 0.11f), Quaternion.identity, _darkSteel);
                Box($"BulbCageB_{s}", vis, 0, new Vector3(sx, 0.18f, 0.135f), new Vector3(0.20f, 0.024f, 0.11f), Quaternion.identity, _darkSteel);
                Box($"BulbCageL_{s}", vis, 0, new Vector3(sx - 0.092f, 0.30f, 0.155f), new Vector3(0.018f, 0.22f, 0.06f), Quaternion.identity, _pack.ForgedSteel);
                Box($"BulbCageR_{s}", vis, 0, new Vector3(sx + 0.092f, 0.30f, 0.155f), new Vector3(0.018f, 0.22f, 0.06f), Quaternion.identity, _pack.ForgedSteel);
                Box($"LeverBase_{s}", vis, 0, new Vector3(sx, -0.50f, 0.11f), new Vector3(0.08f, 0.12f, 0.04f), Quaternion.identity, _darkSteel);
                Cyl($"LeverArm_{s}", vis, 0, new Vector3(sx, -0.47f, 0.15f), new Vector3(0.018f, 0.06f, 0.018f), Quaternion.Euler(55f, 0f, 0f), _pack.CrowbarRed);
            }

            // Thick steel conduits feeding cleanly from floor to ceiling
            Cyl("Conduit_FloorL", vis, 0, new Vector3(-0.34f, -0.96f, -0.02f), new Vector3(0.08f, 0.38f, 0.08f), Quaternion.identity, _pack.ForgedSteel);
            Cyl("Conduit_FloorR", vis, 0, new Vector3(0.34f, -0.96f, -0.02f), new Vector3(0.08f, 0.38f, 0.08f), Quaternion.identity, _pack.ForgedSteel);
            Cyl("Conduit_CeilL", vis, 0, new Vector3(-0.30f, 1.44f, -0.04f), new Vector3(0.09f, 0.86f, 0.09f), Quaternion.identity, _rust);
            Cyl("Conduit_CeilR", vis, 0, new Vector3(0.30f, 1.44f, -0.04f), new Vector3(0.09f, 0.86f, 0.09f), Quaternion.identity, _rust);
        }

        private static void UpgradeBlastDoor(string name, float worldW, float worldH, float worldD, bool isExitWireGlass, bool isLatch)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;

            DisableRootRenderer(go);
            Transform vis = ResetCounterScaledVisual(go);

            // Rotate internal coordinates so thin dimension is always local Z
            bool thinX = worldW < worldD;
            float w = thinX ? worldD : worldW;
            float t = thinX ? worldW : worldD;
            if (thinX) vis.localRotation = Quaternion.Euler(0f, 90f, 0f);

            if (isExitWireGlass)
            {
                // Split bulkhead around recessed barred wire-glass viewport (Y = +0.18 .. +0.62) so you SEE green Airlock glow!
                Box("Leaf_Bot", vis, 0, new Vector3(0f, -0.54f, 0f), new Vector3(w, 1.42f, t), Quaternion.identity, _darkSteel);
                Box("Leaf_Top", vis, 0, new Vector3(0f, 0.94f, 0f), new Vector3(w, 0.62f, t), Quaternion.identity, _darkSteel);
                Box("Leaf_SideL", vis, 0, new Vector3(-0.62f, 0.40f, 0f), new Vector3(0.56f, 0.46f, t), Quaternion.identity, _darkSteel);
                Box("Leaf_SideR", vis, 0, new Vector3(0.62f, 0.40f, 0f), new Vector3(0.56f, 0.46f, t), Quaternion.identity, _darkSteel);
                // Green-tinted wire-glass pane + vertical security bars
                Box("Viewport_Glass", vis, 0, new Vector3(0f, 0.40f, 0f), new Vector3(0.68f, 0.46f, 0.02f), Quaternion.identity, _pack.WireGlass);
                for (int b = -1; b <= 1; b++)
                    Cyl($"ViewBar_{b}", vis, 0, new Vector3(b * 0.17f, 0.40f, 0f), new Vector3(0.024f, 0.24f, 0.024f), Quaternion.identity, _pack.ForgedSteel);
                // Beveled viewport collar
                Box("ViewTrimT", vis, 0, new Vector3(0f, 0.635f, 0f), new Vector3(0.76f, 0.05f, t + 0.05f), Quaternion.identity, _rust);
                Box("ViewTrimB", vis, 0, new Vector3(0f, 0.165f, 0f), new Vector3(0.76f, 0.05f, t + 0.05f), Quaternion.identity, _rust);
            }
            else
            {
                Box("Leaf_Main", vis, 0, Vector3.zero, new Vector3(w, worldH, t), Quaternion.identity, isLatch ? _rust : _darkSteel);
            }

            // Thick hazard kickplate & top header strip
            Box("Kickplate", vis, 0, new Vector3(0f, -worldH * 0.5f + 0.16f, 0f), new Vector3(w + 0.01f, 0.30f, t + 0.03f), Quaternion.identity, _hazard);
            Box("HeaderBar", vis, 0, new Vector3(0f, worldH * 0.5f - 0.12f, 0f), new Vector3(w + 0.01f, 0.22f, t + 0.03f), Quaternion.identity, _rust);

            // Ribbed reinforcement cross-bars on both faces
            for (int r = 0; r < 2; r++)
            {
                float ry = r == 0 ? -0.35f : -0.78f;
                Box($"Rib_{r}", vis, 0, new Vector3(0f, ry, 0f), new Vector3(w - 0.16f, 0.09f, t + 0.05f), Quaternion.identity, _rust);
            }
            // Hydraulic piston cylinders flanking sides
            Cyl("Piston_L", vis, 0, new Vector3(-w * 0.44f, 0.55f, 0f), new Vector3(0.065f, 0.42f, 0.065f), Quaternion.identity, _pack.ForgedSteel);
            Cyl("Piston_R", vis, 0, new Vector3(w * 0.44f, 0.55f, 0f), new Vector3(0.065f, 0.42f, 0.065f), Quaternion.identity, _pack.ForgedSteel);

            // Status LED beacon strips (both sides) wired into statusIndicatorRenderers!
            List<Renderer> leds = new List<Renderer>();
            Material startMat = isExitWireGlass ? _amber : _crimson;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject led = Box($"StatusBar_{(side > 0 ? "F" : "B")}", vis, 0, new Vector3(0f, isExitWireGlass ? 0.77f : 0.84f, side * (t * 0.5f + 0.022f)), new Vector3(0.62f, 0.06f, 0.032f), Quaternion.identity, startMat);
                leds.Add(led.GetComponent<Renderer>());
            }

            if (isLatch)
            {
                // Prominent physical latch bar on the East Lab (+Z forward!) unlatchable side
                Box("LatchBar", vis, 0, new Vector3(0f, -0.10f, t * 0.5f + 0.055f), new Vector3(1.18f, 0.09f, 0.06f), Quaternion.identity, _pack.CrowbarRed);
                Box("LatchPlate", vis, 0, new Vector3(0.45f, -0.10f, t * 0.5f + 0.03f), new Vector3(0.22f, 0.28f, 0.035f), Quaternion.identity, _darkSteel);
            }

            // Wire status bars to door component cleanly
            MonoBehaviour doorScript = (MonoBehaviour)go.GetComponent<ExitDoor>() ?? (MonoBehaviour)go.GetComponent<KeycardDoor>() ?? go.GetComponent<OneWayLatchDoor>();
            if (doorScript != null)
            {
                SerializedObject so = new SerializedObject(doorScript);
                SerializedProperty arr = so.FindProperty("statusIndicatorRenderers");
                if (arr != null)
                {
                    arr.arraySize = leds.Count;
                    for (int i = 0; i < leds.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = leds[i];
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void UpgradeCrowbarVent()
        {
            GameObject go = GameObject.Find("CrowbarVent_Grate");
            if (go == null) return;
            DisableRootRenderer(go);
            Transform vis = ResetCounterScaledVisual(go);

            // Recessed bolted duct frame
            Box("FrameT", vis, 0, new Vector3(0f, 0.58f, 0f), new Vector3(1.40f, 0.09f, 0.11f), Quaternion.identity, _rust);
            Box("FrameB", vis, 0, new Vector3(0f, -0.58f, 0f), new Vector3(1.40f, 0.09f, 0.11f), Quaternion.identity, _rust);
            Box("FrameL", vis, 0, new Vector3(-0.655f, 0f, 0f), new Vector3(0.09f, 1.25f, 0.11f), Quaternion.identity, _rust);
            Box("FrameR", vis, 0, new Vector3(0.655f, 0f, 0f), new Vector3(0.09f, 1.25f, 0.11f), Quaternion.identity, _rust);
            // Slightly pried/crooked louver bars
            for (int i = 0; i < 6; i++)
            {
                float y = -0.44f + i * 0.176f;
                float tilt = (i == 2 || i == 3) ? -3f : 0f;
                Box($"Louver_{i}", vis, 0, new Vector3(0f, y, 0.01f), new Vector3(1.24f, 0.055f, 0.045f), Quaternion.Euler(28f, 0f, tilt), _darkSteel);
            }
            Box("CenterMullion", vis, 0, new Vector3(0f, 0f, 0.02f), new Vector3(0.055f, 1.16f, 0.07f), Quaternion.identity, _rust);
            Box("HazardCorner", vis, 0, new Vector3(0.56f, -0.52f, 0.06f), new Vector3(0.24f, 0.10f, 0.02f), Quaternion.identity, _hazard);
        }

        private static void UpgradeCrowbarCabinet()
        {
            GameObject go = GameObject.Find("CrowbarCabinet");
            if (go == null) return;
            Transform doorLeaf = go.transform.Find("Cab_DoorPivot/Cab_DoorLeaf");
            if (doorLeaf != null)
            {
                Transform old = doorLeaf.Find("Cab_HeroDetails");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                GameObject det = Empty("Cab_HeroDetails", doorLeaf, 0);
                // Counter-scale leaf (0.06, 1.88, 1.08) so details keep clean proportions
                det.transform.localScale = new Vector3(1f / 0.06f, 1f / 1.88f, 1f / 1.08f);
                Box("Trim_Top", det.transform, 0, new Vector3(0.04f, 0.88f, 0f), new Vector3(0.03f, 0.11f, 1.06f), Quaternion.identity, _hazard);
                Box("Trim_Bot", det.transform, 0, new Vector3(0.04f, -0.88f, 0f), new Vector3(0.03f, 0.11f, 1.06f), Quaternion.identity, _hazard);
                Box("JamBar", det.transform, 0, new Vector3(0.055f, 0.02f, 0f), new Vector3(0.045f, 0.08f, 1.02f), Quaternion.Euler(4f, 0f, 0f), _pack.ForgedSteel);
                Box("LockBody", det.transform, 0, new Vector3(0.075f, 0.02f, 0.36f), new Vector3(0.045f, 0.16f, 0.14f), Quaternion.identity, _rust);
                Box("WarnSign", det.transform, 0, new Vector3(0.045f, 0.44f, 0f), new Vector3(0.02f, 0.24f, 0.48f), Quaternion.identity, _pack.PanelWarning);
            }
        }

        private static void UpgradeCrowbarItem()
        {
            GameObject go = GameObject.Find("KeyItem_Crowbar_Storage");
            if (go == null) return;
            DisableRootRenderer(go);
            Transform vis = ResetCounterScaledVisual(go);
            MeshPart("ForgedCrowbar", vis, 0, _pack.CrowbarMesh, new Vector3(0f, 0.00f, 0f), Vector3.one, Quaternion.Euler(0f, 18f, 0f), _pack.CrowbarRed);
            Box("SteelTip", vis, 0, new Vector3(-0.34f, 0.006f, 0.11f), new Vector3(0.09f, 0.012f, 0.032f), Quaternion.Euler(0f, 18f, 0f), _pack.ForgedSteel);
            Box("ClawTip", vis, 0, new Vector3(0.27f, 0.145f, -0.09f), new Vector3(0.042f, 0.014f, 0.032f), Quaternion.Euler(0f, 18f, 38f), _pack.ForgedSteel);
        }

        private static void UpgradeKeycardItem()
        {
            GameObject go = GameObject.Find("KeyItem_Keycard_Medbay");
            if (go == null) return;
            DisableRootRenderer(go);
            Transform vis = ResetCounterScaledVisual(go);
            Box("Card_Body", vis, 0, new Vector3(0f, 0.00f, 0f), new Vector3(0.21f, 0.012f, 0.135f), Quaternion.Euler(0f, -14f, 0f), _pack.KeycardBody);
            Box("Card_Stripe", vis, 0, new Vector3(0f, 0.008f, -0.032f), new Vector3(0.205f, 0.004f, 0.028f), Quaternion.Euler(0f, -14f, 0f), _pack.KeycardStripe);
            Box("Card_Chip", vis, 0, new Vector3(-0.055f, 0.008f, 0.018f), new Vector3(0.036f, 0.004f, 0.028f), Quaternion.Euler(0f, -14f, 0f), _pack.BrassBronze);
            Box("Card_Clip", vis, 0, new Vector3(0.11f, 0.006f, 0.03f), new Vector3(0.032f, 0.014f, 0.022f), Quaternion.Euler(0f, -14f, 0f), _pack.ForgedSteel);
        }

        private static void UpgradeLoreNotes()
        {
            string[] names = { "LoreNote_1_Hub", "LoreNote_2_Medbay", "LoreNote_3_Storage" };
            float[] yaws = { -16f, 12f, 22f };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject go = GameObject.Find(names[i]);
                if (go == null) continue;
                DisableRootRenderer(go);
                Transform vis = ResetCounterScaledVisual(go);
                vis.localRotation = Quaternion.Euler(0f, yaws[i], 0f);

                // Weathered wooden clipboard + metal spring clip + aged readable document sheet
                Box("Board", vis, 0, new Vector3(0f, -0.006f, 0f), new Vector3(0.25f, 0.016f, 0.34f), Quaternion.identity, _pack.ClipboardWood);
                GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Quad);
                paper.name = "Paper_Sheet";
                paper.layer = 0;
                paper.transform.SetParent(vis, false);
                paper.transform.localPosition = new Vector3(0f, 0.006f, -0.012f);
                paper.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                paper.transform.localScale = new Vector3(0.22f, 0.285f, 1f);
                Object.DestroyImmediate(paper.GetComponent<Collider>());
                paper.GetComponent<MeshRenderer>().sharedMaterial = _pack.LorePaper;
                Box("SpringClip", vis, 0, new Vector3(0f, 0.014f, 0.142f), new Vector3(0.11f, 0.022f, 0.038f), Quaternion.identity, _pack.ForgedSteel);
            }
        }

        // ------------------------------------------------------------------
        // Primitive Helpers (Zero Colliders Guaranteed)
        // ------------------------------------------------------------------
        private static void DisableRootRenderer(GameObject go)
        {
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        private static Transform ResetCounterScaledVisual(GameObject root)
        {
            Transform old = root.transform.Find("Visual_Root");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject vis = Empty("Visual_Root", root.transform, 0);
            Vector3 s = root.transform.localScale;
            vis.transform.localScale = new Vector3(
                Mathf.Abs(s.x) > 0.0001f ? 1f / s.x : 1f,
                Mathf.Abs(s.y) > 0.0001f ? 1f / s.y : 1f,
                Mathf.Abs(s.z) > 0.0001f ? 1f / s.z : 1f);
            return vis.transform;
        }

        private static GameObject Empty(string name, Transform parent, int layer)
        {
            GameObject go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject Box(string name, Transform parent, int layer, Vector3 pos, Vector3 scl, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scl;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject Cyl(string name, Transform parent, int layer, Vector3 pos, Vector3 scl, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scl;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject Sphere(string name, Transform parent, int layer, Vector3 pos, Vector3 scl, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scl;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MeshPart(string name, Transform parent, int layer, Mesh mesh, Vector3 pos, Vector3 scl, Quaternion rot, Material mat)
        {
            GameObject go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scl;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }
    }
}
