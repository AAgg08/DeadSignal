using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Horror;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 12 scene wiring:
    /// - Wires player_breath_loop.wav on AudioManager
    /// - Adds & wires FacilityShiftController on Horror_Systems
    /// - Adds non-colliding Shift2_DoorwayDebris prop (hidden at 0/3, revealed at 2/3)
    /// - Shifts Scare_NorthCorridor_Silhouette slightly off-center (+0.48m) for veiled edge-of-light restraint
    /// </summary>
    public static class Phase12SetupBuilder
    {
        [MenuItem("DeadSignal/Phase 12 - Psychological Dread & Wrongness")]
        public static string BuildAll()
        {
            // 1. Import & wire player_breath_loop.wav
            string breathPath = "Assets/_Project/Audio/SFX/player_breath_loop.wav";
            AssetDatabase.ImportAsset(breathPath, ImportAssetOptions.ForceSynchronousImport);
            AudioImporter imp = AssetImporter.GetAtPath(breathPath) as AudioImporter;
            if (imp != null)
            {
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.85f;
                imp.defaultSampleSettings = s;
                imp.forceToMono = true;
                imp.SaveAndReimport();
            }
            AudioClip breathClip = AssetDatabase.LoadAssetAtPath<AudioClip>(breathPath);
            AudioManager am = Object.FindFirstObjectByType<AudioManager>();
            if (am != null && breathClip != null)
            {
                SerializedObject amSo = new SerializedObject(am);
                amSo.FindProperty("playerBreathLoop").objectReferenceValue = breathClip;
                amSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(am);
            }

            // 2. Non-colliding debris prop revealed behind doorway at 2/3 cells
            Transform p12Parent = GameObject.Find("Level_Phase10_Props")?.transform;
            GameObject debris = GameObject.Find("Shift2_DoorwayDebris");
            if (debris != null) Object.DestroyImmediate(debris);
            debris = new GameObject("Shift2_DoorwayDebris");
            if (p12Parent != null) debris.transform.SetParent(p12Parent, false);
            debris.transform.position = new Vector3(0.92f, 0f, 4.92f);
            debris.layer = 0;
            Material rust = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
            for (int i = 0; i < 4; i++)
            {
                GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = $"Debris_{i}";
                Object.DestroyImmediate(chunk.GetComponent<Collider>());
                chunk.layer = 0;
                chunk.transform.SetParent(debris.transform, false);
                chunk.transform.localPosition = new Vector3((i - 1.5f) * 0.14f, 0.03f, (i % 2) * 0.11f);
                chunk.transform.localRotation = Quaternion.Euler(Random.Range(-8f, 8f), i * 37f, Random.Range(-6f, 6f));
                chunk.transform.localScale = new Vector3(0.16f, 0.04f, 0.12f);
                if (rust != null) chunk.GetComponent<Renderer>().sharedMaterial = rust;
            }
            debris.SetActive(false);

            // 3. Attach & wire FacilityShiftController
            GameObject hs = GameObject.Find("Horror_Systems");
            if (hs == null) hs = GameObject.Find("GameSystems");
            FacilityShiftController fsc = null;
            if (hs != null)
            {
                fsc = hs.GetComponent<FacilityShiftController>();
                if (fsc == null) fsc = hs.AddComponent<FacilityShiftController>();
                SerializedObject so = new SerializedObject(fsc);
                so.FindProperty("shiftPropSign").objectReferenceValue = GameObject.Find("Hub_WetFloorSign")?.transform;
                so.FindProperty("shiftPropBarrel").objectReferenceValue = GameObject.Find("Hub_Barrel_SE2")?.transform;
                so.FindProperty("stage1Lamp").objectReferenceValue = GameObject.Find("Light_WestCorridor_Door")?.GetComponent<LightFlicker>();
                so.FindProperty("stage2DebrisProp").objectReferenceValue = debris;
                so.FindProperty("powerPanelAmberLight").objectReferenceValue = GameObject.Find("Light_PowerPanel_Amber")?.GetComponent<LightFlicker>();
                so.FindProperty("exitGreenBeacon").objectReferenceValue = GameObject.Find("Light_ExitAirlock_Green")?.GetComponent<Light>();
                so.FindProperty("powerPanelTransform").objectReferenceValue = GameObject.Find("PowerPanel")?.transform;
                so.FindProperty("keycardDoorTransform").objectReferenceValue = GameObject.Find("KeycardDoor")?.transform;

                var ripple = new List<LightFlicker>();
                foreach (string n in new[] { "Light_Storage_Main", "Light_NorthCorridor", "Light_Hub_Center" })
                {
                    var lf = GameObject.Find(n)?.GetComponent<LightFlicker>();
                    if (lf != null) ripple.Add(lf);
                }
                SerializedProperty rArr = so.FindProperty("stage2RippleLights");
                rArr.arraySize = ripple.Count;
                for (int i = 0; i < ripple.Count; i++) rArr.GetArrayElementAtIndex(i).objectReferenceValue = ripple[i];

                var alarm = new List<LightFlicker>();
                foreach (string n in new[] { "Light_Hub_Center", "Light_NorthCorridor", "Light_WestCorridor_Door", "Light_PowerPanel_Amber" })
                {
                    var lf = GameObject.Find(n)?.GetComponent<LightFlicker>();
                    if (lf != null) alarm.Add(lf);
                }
                SerializedProperty aArr = so.FindProperty("stage3AlarmLights");
                aArr.arraySize = alarm.Count;
                for (int i = 0; i < alarm.Count; i++) aArr.GetArrayElementAtIndex(i).objectReferenceValue = alarm[i];

                var steams = new List<ParticleSystem>();
                GameObject ptRoot = GameObject.Find("Level_Atmosphere/Particles");
                if (ptRoot != null)
                {
                    foreach (var ps in ptRoot.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        if (ps.name.ToLowerInvariant().Contains("steam")) steams.Add(ps);
                    }
                }
                SerializedProperty sArr = so.FindProperty("steamSystems");
                sArr.arraySize = steams.Count;
                for (int i = 0; i < steams.Count; i++) sArr.GetArrayElementAtIndex(i).objectReferenceValue = steams[i];

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(fsc);
            }

            // 4. Restraint polish: nudge Scare_NorthCorridor_Silhouette subtly off-center (+0.48m)
            GameObject nScare = GameObject.Find("Scare_NorthCorridor_Silhouette");
            if (nScare != null)
            {
                nScare.transform.position = new Vector3(0.48f, 0f, 9.60f);
                EditorUtility.SetDirty(nScare.transform);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            return $"PHASE12_OK breath={(breathClip != null)} shiftWired={(fsc != null)}";
        }
    }
}
