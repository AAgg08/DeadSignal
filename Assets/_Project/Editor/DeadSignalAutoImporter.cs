using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using DeadSignal.Gameplay;
using DeadSignal.UI;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Repeatable Dead Signal Auto-Importer:
    /// - Converts imported Standard materials under Assets/_Project/Imports/ to URP Lit
    /// - Wires subject_04_stalker mesh into Stalker_AI.prefab when present
    /// - Wires power_cell_canister mesh into PowerCell.prefab when present
    /// - Wires voice logs (log_01_hub, log_02_medbay, log_03_storage) into LoreNotePickup items
    /// - Wires CutscenePlayer VideoPlayer canvas hooks for optional intro/ending MP4 drops
    /// </summary>
    public static class DeadSignalAutoImporter
    {
        private const string ImportsRoot = "Assets/_Project/Imports";
        private const string IncomingRoot = "Assets/_Project/Imports/Incoming";
        private const string ScenePath = "Assets/_Project/Scenes/DeadSignal_Main.unity";
        private const string StalkerPrefabPath = "Assets/_Project/Prefabs/Stalker_AI.prefab";
        private const string PowerCellPrefabPath = "Assets/_Project/Prefabs/PowerCell.prefab";

        [MenuItem("DeadSignal/Import & Wire All Assets")]
        public static string RunImportAndWire()
        {
            var log = new List<string>();
            Directory.CreateDirectory(ImportsRoot);
            Directory.CreateDirectory(IncomingRoot);
            AssetDatabase.Refresh();

            // 1. Convert any imported Standard materials to URP Lit & flag normal maps
            int convertedMats = UpgradeImportedMaterials();
            log.Add($"Converted imported materials to URP Lit: {convertedMats}");

            // 2. Wire optional 3D model replacements (safe no-op if files not present yet)
            log.Add(TryWireStalkerModel());
            log.Add(TryWirePowerCellModel());

            // 3. Open scene and wire voice logs + CutscenePlayer hooks
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int logsWired = WireVoiceLogs();
            log.Add($"Voice logs wired into LoreNotePickup items: {logsWired}");

            string cutsceneResult = EnsureCutscenePlayerHooks();
            log.Add(cutsceneResult);

            // 4. Verify PBR textures/materials exist on scene (Phase 7A intact)
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Floor_Damp.mat");
            bool wetFloorOk = floorMat != null && floorMat.GetTexture("_BaseMap") != null && floorMat.GetTexture("_MetallicGlossMap") != null;
            log.Add($"Phase 7A PBR wet floor active: {wetFloorOk}");

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);

            return string.Join("\n", log);
        }

        private static int UpgradeImportedMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return 0;

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { ImportsRoot });
            int count = 0;
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == urpLit) continue;

                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Texture bumpTex = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;

                mat.shader = urpLit;
                if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
                mat.SetColor("_BaseColor", col);
                if (bumpTex != null)
                {
                    string bumpPath = AssetDatabase.GetAssetPath(bumpTex);
                    TextureImporter imp = AssetImporter.GetAtPath(bumpPath) as TextureImporter;
                    if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                    {
                        imp.textureType = TextureImporterType.NormalMap;
                        imp.sRGBTexture = false;
                        imp.SaveAndReimport();
                    }
                    mat.SetTexture("_BumpMap", bumpTex);
                    mat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(mat);
                count++;
            }
            return count;
        }

        private static string TryWireStalkerModel()
        {
            GameObject modelAsset = FindImportedModel("subject_04_stalker");
            if (modelAsset == null)
            {
                return "Stalker model: awaiting subject_04_stalker.{glb,fbx} in Imports/ (keeping existing Stalker silhouette).";
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(StalkerPrefabPath);
            Transform visRoot = prefabRoot.transform.Find("Visual_Root");
            if (visRoot != null)
            {
                Transform eyeOrigin = visRoot.Find("EyeOrigin");
                for (int i = visRoot.childCount - 1; i >= 0; i--)
                {
                    Transform ch = visRoot.GetChild(i);
                    if (ch != eyeOrigin)
                    {
                        Object.DestroyImmediate(ch.gameObject);
                    }
                }

                GameObject meshInst = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, visRoot);
                meshInst.name = "Subject04_Mesh";
                foreach (var c in meshInst.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                }
                ScaleAndGround(meshInst, 2.1f);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, StalkerPrefabPath);
            }
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return "Stalker model: wired subject_04_stalker into Stalker_AI.prefab (scaled to 2.1m, grounded, zero child colliders).";
        }

        private static string TryWirePowerCellModel()
        {
            GameObject modelAsset = FindImportedModel("power_cell_canister");
            if (modelAsset == null)
            {
                return "PowerCell model: awaiting power_cell_canister.{glb,fbx} in Imports/ (keeping existing PowerCell prefab).";
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PowerCellPrefabPath);
            for (int i = prefabRoot.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(prefabRoot.transform.GetChild(i).gameObject);
            }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, prefabRoot.transform);
            inst.name = "PowerCell_Mesh";
            foreach (var c in inst.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
            ScaleAndGround(inst, 0.48f, centerVertically: true);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PowerCellPrefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return "PowerCell model: wired power_cell_canister into PowerCell.prefab.";
        }

        private static int WireVoiceLogs()
        {
            var mapping = new Dictionary<string, string>
            {
                { "LoreNote_1_Hub", "log_01_hub" },
                { "LoreNote_2_Medbay", "log_02_medbay" },
                { "LoreNote_3_Storage", "log_03_storage" }
            };

            int wired = 0;
            foreach (var kv in mapping)
            {
                GameObject noteObj = GameObject.Find(kv.Key);
                AudioClip clip = FindImportedAudio(kv.Value);
                if (noteObj != null && clip != null)
                {
                    LoreNotePickup note = noteObj.GetComponent<LoreNotePickup>();
                    if (note != null)
                    {
                        SerializedObject so = new SerializedObject(note);
                        so.FindProperty("voiceLogClip").objectReferenceValue = clip;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        wired++;
                    }
                }
            }
            return wired;
        }

        private static string EnsureCutscenePlayerHooks()
        {
            GameObject canvas = GameObject.Find("GameUI_Canvas");
            if (canvas == null)
            {
                return "CutscenePlayer: GameUI_Canvas not found.";
            }

            CutscenePlayer cp = canvas.GetComponent<CutscenePlayer>();
            if (cp == null)
            {
                cp = canvas.AddComponent<CutscenePlayer>();
            }

            Transform existingOverlay = canvas.transform.Find("Cutscene_Overlay");
            GameObject overlay;
            RawImage rawImg;
            if (existingOverlay == null)
            {
                overlay = new GameObject("Cutscene_Overlay");
                overlay.transform.SetParent(canvas.transform, false);
                RectTransform rt = overlay.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rawImg = overlay.AddComponent<RawImage>();
                rawImg.color = Color.white;
                rawImg.raycastTarget = true;

                GameObject skipHint = new GameObject("Skip_Hint");
                skipHint.transform.SetParent(overlay.transform, false);
                Text txt = skipHint.AddComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.text = "[SPACE] SKIP";
                txt.fontSize = 20;
                txt.color = new Color(0.85f, 0.88f, 0.90f, 0.8f);
                txt.alignment = TextAnchor.LowerRight;
                RectTransform srt = txt.rectTransform;
                srt.anchorMin = new Vector2(1f, 0f);
                srt.anchorMax = new Vector2(1f, 0f);
                srt.pivot = new Vector2(1f, 0f);
                srt.anchoredPosition = new Vector2(-32f, 24f);
                srt.sizeDelta = new Vector2(220f, 36f);
            }
            else
            {
                overlay = existingOverlay.gameObject;
                rawImg = overlay.GetComponent<RawImage>();
            }
            overlay.SetActive(false);

            VideoPlayer vp = canvas.GetComponent<VideoPlayer>();
            if (vp == null)
            {
                vp = canvas.AddComponent<VideoPlayer>();
            }
            vp.playOnAwake = false;
            vp.renderMode = VideoRenderMode.RenderTexture;

            VideoClip intro = FindImportedVideo("intro_cutscene");
            VideoClip ending = FindImportedVideo("ending_cutscene");

            SerializedObject cpSo = new SerializedObject(cp);
            cpSo.FindProperty("videoPlayer").objectReferenceValue = vp;
            cpSo.FindProperty("overlayRoot").objectReferenceValue = overlay;
            cpSo.FindProperty("targetImage").objectReferenceValue = rawImg;
            cpSo.FindProperty("introCutscene").objectReferenceValue = intro;
            cpSo.FindProperty("endingCutscene").objectReferenceValue = ending;
            cpSo.ApplyModifiedPropertiesWithoutUndo();

            return $"CutscenePlayer wired (intro={(intro != null ? intro.name : "none")}, ending={(ending != null ? ending.name : "none")}).";
        }

        private static GameObject FindImportedModel(string baseName)
        {
            string[] guids = AssetDatabase.FindAssets($"{baseName} t:GameObject", new[] { ImportsRoot });
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static AudioClip FindImportedAudio(string baseName)
        {
            string[] guids = AssetDatabase.FindAssets($"{baseName} t:AudioClip", new[] { ImportsRoot });
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static VideoClip FindImportedVideo(string baseName)
        {
            string[] guids = AssetDatabase.FindAssets($"{baseName} t:VideoClip", new[] { ImportsRoot });
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<VideoClip>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static void ScaleAndGround(GameObject target, float targetHeight, bool centerVertically = false)
        {
            Renderer[] rends = target.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            if (b.size.y > 0.001f)
            {
                float s = targetHeight / b.size.y;
                target.transform.localScale = Vector3.one * s;
            }
            // Recompute bounds and ground cleanly
            b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float offsetY = centerVertically ? -b.center.y : -b.min.y;
            target.transform.localPosition += new Vector3(0f, offsetY, 0f);
        }
    }
}
