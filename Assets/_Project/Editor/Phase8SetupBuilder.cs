using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using DeadSignal.AI;
using DeadSignal.Core;
using DeadSignal.Horror;
using DeadSignal.Player;
using DeadSignal.UI;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 8 Long-Term Leverage Setup:
    /// - Bold, wide-spaced AIRLOCK stencil texture above ExitDoor
    /// - Zero-cost AudioReverbZones across Station Kestrel
    /// - ChasePostFX dynamic ChromaticAberration + Vignette pulse on Horror_Systems
    /// - 3 GameDifficultyConfig ScriptableObject presets (Story / Standard / Nightmare)
    /// - Title_Panel difficulty selector wired to MenuController (default Standard)
    /// </summary>
    public static class Phase8SetupBuilder
    {
        public const string DiffDir = "Assets/_Project/Data/Difficulty";

        [MenuItem("DeadSignal/Phase 8 - Apply Leverage Setup")]
        public static string BuildAll()
        {
            if (!Directory.Exists(DiffDir)) Directory.CreateDirectory(DiffDir);

            FixAirlockSignTexture();
            SetupReverbZones();
            SetupChasePostFX();

            GameDifficultyConfig story = CreateOrUpdatePreset(
                "Difficulty_Story", "STORY",
                1.70f, 3.00f, 4.20f, 0.25f,
                10.5f, 65f, 0.55f, 0.80f,
                0.15f, 0.40f, 0.22f, 42.0f, 30.0f, 55.0f,
                20.0f, 24.0f, false);

            GameDifficultyConfig standard = CreateOrUpdatePreset(
                "Difficulty_Standard", "STANDARD",
                2.20f, 3.80f, 5.10f, 0.35f,
                13.0f, 75f, 0.65f, 1.00f,
                0.22f, 0.55f, 0.14f, 28.0f, 22.0f, 45.0f,
                28.0f, 18.0f, false);

            GameDifficultyConfig nightmare = CreateOrUpdatePreset(
                "Difficulty_Nightmare", "NIGHTMARE",
                2.60f, 4.30f, 5.60f, 0.45f,
                15.5f, 88f, 0.72f, 1.22f,
                0.30f, 0.75f, 0.09f, 16.0f, 12.0f, 28.0f,
                36.0f, 14.0f, false);

            WireDifficultyDefaults(standard);
            WireTitleDifficultySelector(story, standard, nightmare);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            return "PHASE_8_COMPLETE";
        }

        // ------------------------------------------------------------------
        // 1. Crisp Bold Wide-Spaced AIRLOCK Sign Texture (preserves GUID)
        // ------------------------------------------------------------------
        private static void FixAirlockSignTexture()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_sign_airlock.mat");
            if (mat == null) return;
            Texture baseTex = mat.GetTexture("_BaseMap");
            if (baseTex == null) return;
            string assetPath = AssetDatabase.GetAssetPath(baseTex);
            if (string.IsNullOrEmpty(assetPath)) return;

            int w = 512, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color bg = new Color(0.055f, 0.070f, 0.068f, 1f);
            Color border = new Color(0.18f, 0.72f, 0.42f, 1f);
            Color ink = new Color(0.76f, 0.96f, 0.84f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float g = Mathf.PerlinNoise(x * 0.06f, y * 0.08f);
                    Color c = bg * Mathf.Lerp(0.75f, 1.15f, g);
                    if (x < 8 || x >= w - 8 || y < 8 || y >= h - 8) c = border * Mathf.Lerp(0.65f, 1.0f, g);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            // Bold pixel-block stencil letters: "AIRLOCK" centered cleanly with generous tracking
            string word = "AIRLOCK";
            int cell = 8; // 8px per glyph pixel -> 40x56 per letter!
            int gap = 14;
            int glyphW = 5 * cell;
            int totalW = word.Length * glyphW + (word.Length - 1) * gap;
            int startX = (w - totalW) / 2;
            int startY = (h - 7 * cell) / 2;

            for (int i = 0; i < word.Length; i++)
            {
                string[] rows = GetGlyph5x7(word[i]);
                int ox = startX + i * (glyphW + gap);
                for (int r = 0; r < 7; r++)
                {
                    int py = startY + (6 - r) * cell;
                    for (int col = 0; col < 5; col++)
                    {
                        if (rows[r][col] == '#')
                        {
                            for (int dy = 0; dy < cell; dy++)
                                for (int dx = 0; dx < cell; dx++)
                                    tex.SetPixel(ox + col * cell + dx, py + dy, ink);
                        }
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            // Slight bright cool-green emission so it reads cleanly above ExitDoor
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.55f, 0.90f, 0.68f) * 0.75f);
            EditorUtility.SetDirty(mat);
        }

        private static string[] GetGlyph5x7(char c) => c switch
        {
            'A' => new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            'I' => new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." },
            'R' => new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            'L' => new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            'O' => new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            'C' => new[] { ".####", "#....", "#....", "#....", "#....", "#....", ".####" },
            'K' => new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            _   => new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." }
        };

        // ------------------------------------------------------------------
        // 2. Zero-Cost AudioReverbZones
        // ------------------------------------------------------------------
        private static void SetupReverbZones()
        {
            GameObject atm = GameObject.Find("Level_Atmosphere");
            if (atm == null) { atm = new GameObject("Level_Atmosphere"); atm.layer = 0; }
            Transform old = atm.transform.Find("ReverbZones");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject group = new GameObject("ReverbZones");
            group.layer = 0;
            group.transform.SetParent(atm.transform, false);

            // Major rooms: subtle metallic/tile acoustic reflections
            AddReverb(group.transform, "Reverb_MainHub", new Vector3(0f, 1.8f, 0f), 3.0f, 8.5f, AudioReverbPreset.Room, -1200, 0.72f);
            AddReverb(group.transform, "Reverb_WestMedbay", new Vector3(-14.5f, 1.8f, 0f), 2.5f, 7.0f, AudioReverbPreset.Bathroom, -1500, 0.85f);
            AddReverb(group.transform, "Reverb_EastLab", new Vector3(14.5f, 1.8f, 0f), 2.5f, 7.0f, AudioReverbPreset.StoneCorridor, -1350, 0.90f);
            AddReverb(group.transform, "Reverb_NorthStorage", new Vector3(0f, 1.8f, 14.5f), 3.0f, 8.0f, AudioReverbPreset.Room, -1350, 0.65f);

            // Tighter deadened corridor/vent acoustics
            AddReverb(group.transform, "Reverb_NorthCorridor", new Vector3(0f, 1.6f, 8.0f), 1.5f, 4.2f, AudioReverbPreset.Hallway, -1650, 0.45f);
            AddReverb(group.transform, "Reverb_WestCorridor", new Vector3(-8.0f, 1.6f, 0.0f), 1.5f, 4.2f, AudioReverbPreset.Hallway, -1650, 0.45f);
            AddReverb(group.transform, "Reverb_EastCorridor", new Vector3(8.0f, 1.6f, 0.0f), 1.5f, 4.2f, AudioReverbPreset.Hallway, -1650, 0.45f);
            AddReverb(group.transform, "Reverb_CrowbarVent", new Vector3(-4.5f, 0.7f, 8.0f), 0.9f, 2.6f, AudioReverbPreset.CarpetedHallway, -1100, 0.38f);
        }

        private static void AddReverb(Transform parent, string name, Vector3 pos, float minDist, float maxDist, AudioReverbPreset preset, int roomDb, float decaySeconds)
        {
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            AudioReverbZone z = go.AddComponent<AudioReverbZone>();
            z.minDistance = minDist;
            z.maxDistance = maxDist;
            z.reverbPreset = preset;
            z.reverbPreset = AudioReverbPreset.User;
            z.room = roomDb;
            z.roomHF = -400;
            z.decayTime = decaySeconds;
            z.decayHFRatio = 0.65f;
            z.reflections = -900;
            z.reflectionsDelay = 0.015f;
            z.reverb = -700;
            z.reverbDelay = 0.025f;
            EditorUtility.SetDirty(z);
        }

        // ------------------------------------------------------------------
        // 3. Attach ChasePostFX on Horror_Systems
        // ------------------------------------------------------------------
        private static void SetupChasePostFX()
        {
            GameObject hs = GameObject.Find("Horror_Systems");
            if (hs == null) return;
            ChasePostFX fx = hs.GetComponent<ChasePostFX>() ?? hs.AddComponent<ChasePostFX>();
            Volume vol = Object.FindFirstObjectByType<Volume>();
            if (vol != null)
            {
                SerializedObject so = new SerializedObject(fx);
                so.FindProperty("globalVolume").objectReferenceValue = vol;
                so.FindProperty("idleChromaticAberration").floatValue = 0.08f;
                so.FindProperty("chasePeakChromaticAberration").floatValue = 0.28f;
                so.FindProperty("idleVignette").floatValue = 0.28f;
                so.FindProperty("chasePeakVignette").floatValue = 0.44f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(fx);
        }

        // ------------------------------------------------------------------
        // 4. Difficulty Presets & Scene Wiring
        // ------------------------------------------------------------------
        private static GameDifficultyConfig CreateOrUpdatePreset(
            string fileName, string label,
            float patrol, float inv, float chase, float esc,
            float visDist, float visFov, float crouchMult, float hearSens,
            float floorPerCell, float rise, float decay, float scareCd, float ambMin, float ambMax,
            float stamDrain, float stamRegen, bool useBat)
        {
            string path = $"{DiffDir}/{fileName}.asset";
            GameDifficultyConfig cfg = AssetDatabase.LoadAssetAtPath<GameDifficultyConfig>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameDifficultyConfig>();
                AssetDatabase.CreateAsset(cfg, path);
            }
            SerializedObject so = new SerializedObject(cfg);
            so.FindProperty("displayName").stringValue = label;
            so.FindProperty("stalkerPatrolSpeed").floatValue = patrol;
            so.FindProperty("stalkerInvestigateSpeed").floatValue = inv;
            so.FindProperty("stalkerChaseSpeed").floatValue = chase;
            so.FindProperty("speedEscalationPerCell").floatValue = esc;
            so.FindProperty("visionMaxDistance").floatValue = visDist;
            so.FindProperty("visionHorizontalFov").floatValue = visFov;
            so.FindProperty("crouchVisibilityMultiplier").floatValue = crouchMult;
            so.FindProperty("hearingSensitivity").floatValue = hearSens;
            so.FindProperty("tensionFloorPerCell").floatValue = floorPerCell;
            so.FindProperty("tensionRiseSpeed").floatValue = rise;
            so.FindProperty("tensionDecaySpeed").floatValue = decay;
            so.FindProperty("scareCooldownSeconds").floatValue = scareCd;
            so.FindProperty("ambientScareMinInterval").floatValue = ambMin;
            so.FindProperty("ambientScareMaxInterval").floatValue = ambMax;
            so.FindProperty("staminaDrainRate").floatValue = stamDrain;
            so.FindProperty("staminaRegenRate").floatValue = stamRegen;
            so.FindProperty("useFlashlightBattery").boolValue = useBat;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void WireDifficultyDefaults(GameDifficultyConfig standard)
        {
            StalkerAI ai = Object.FindFirstObjectByType<StalkerAI>();
            if (ai != null)
            {
                SerializedObject so = new SerializedObject(ai);
                so.FindProperty("difficultyConfig").objectReferenceValue = standard;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ai);
            }
            ScareDirector sd = Object.FindFirstObjectByType<ScareDirector>();
            if (sd != null)
            {
                SerializedObject so = new SerializedObject(sd);
                so.FindProperty("difficultyConfig").objectReferenceValue = standard;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sd);
            }
            FirstPersonController fpc = Object.FindFirstObjectByType<FirstPersonController>();
            if (fpc != null)
            {
                SerializedObject so = new SerializedObject(fpc);
                so.FindProperty("difficultyConfig").objectReferenceValue = standard;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(fpc);
            }
        }

        private static void WireTitleDifficultySelector(GameDifficultyConfig story, GameDifficultyConfig standard, GameDifficultyConfig nightmare)
        {
            GameObject tp = GameObject.Find("Title_Panel");
            MenuController mc = Object.FindFirstObjectByType<MenuController>();
            if (tp == null || mc == null) return;

            Transform oldRow = tp.transform.Find("Difficulty_Row");
            if (oldRow != null) Object.DestroyImmediate(oldRow.gameObject);

            GameObject row = new GameObject("Difficulty_Row", typeof(RectTransform));
            row.transform.SetParent(tp.transform, false);
            RectTransform rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowRt.sizeDelta = new Vector2(460f, 38f);
            rowRt.anchoredPosition = new Vector2(0f, -126f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            string[] labels = { "STORY", "STANDARD", "NIGHTMARE" };
            UnityEngine.Events.UnityAction[] actions =
            {
                mc.OnDifficultyStoryClicked,
                mc.OnDifficultyStandardClicked,
                mc.OnDifficultyNightmareClicked
            };
            Image[] btnImgs = new Image[3];

            for (int i = 0; i < 3; i++)
            {
                GameObject btnGo = new GameObject($"Btn_Diff_{labels[i]}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                btnGo.transform.SetParent(row.transform, false);
                RectTransform rt = btnGo.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(140f, 34f);
                rt.anchoredPosition = new Vector2((i - 1) * 154f, 0f);

                Image img = btnGo.GetComponent<Image>();
                img.color = i == 1 ? new Color(0.14f, 0.30f, 0.34f, 0.94f) : new Color(0.06f, 0.08f, 0.11f, 0.72f);
                btnImgs[i] = img;

                Outline ol = btnGo.GetComponent<Outline>();
                ol.effectColor = i == 1 ? new Color(0.28f, 0.80f, 0.82f, 0.78f) : new Color(0.36f, 0.42f, 0.48f, 0.45f);
                ol.effectDistance = new Vector2(1f, -1f);

                Button btn = btnGo.GetComponent<Button>();
                UnityEventTools.AddPersistentListener(btn.onClick, actions[i]);

                GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(btnGo.transform, false);
                RectTransform trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                Text txt = txtGo.GetComponent<Text>();
                txt.text = labels[i];
                txt.font = font;
                txt.fontSize = 15;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = new Color(0.90f, 0.94f, 0.96f, 0.95f);
            }

            SerializedObject so = new SerializedObject(mc);
            SerializedProperty presetsProp = so.FindProperty("difficultyPresets");
            presetsProp.arraySize = 3;
            presetsProp.GetArrayElementAtIndex(0).objectReferenceValue = story;
            presetsProp.GetArrayElementAtIndex(1).objectReferenceValue = standard;
            presetsProp.GetArrayElementAtIndex(2).objectReferenceValue = nightmare;

            SerializedProperty imgsProp = so.FindProperty("difficultyButtonImages");
            imgsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) imgsProp.GetArrayElementAtIndex(i).objectReferenceValue = btnImgs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mc);
        }
    }
}
