using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Core;
using DeadSignal.UI;

namespace DeadSignal.EditorTools
{
    public static class Phase16SetupBuilder
    {
        private const string BlueprintPath = "Assets/_Project/Textures/UI/station_kestrel_blueprint.png";

        [MenuItem("DeadSignal/Phase 16 - Cutscenes, Blueprint Map, Rank & Settings")]
        public static string BuildAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Sprite bpSprite = ImportBlueprintSprite();
            Font barlow = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/BarlowCondensed-Bold.ttf");
            Font barlowSemi = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/BarlowCondensed-SemiBold.ttf");
            Font mono = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/IBMPlexMono-Medium.ttf");
            Font inter = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Inter.ttf");
            if (barlow == null) barlow = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (barlowSemi == null) barlowSemi = barlow;
            if (mono == null) mono = barlow;
            if (inter == null) inter = barlow;

            GameObject gs = GameObject.Find("GameSystems");
            GameObject canvas = GameObject.Find("GameUI_Canvas");
            MenuController menu = Object.FindFirstObjectByType<MenuController>(FindObjectsInactive.Include);
            if (gs == null || canvas == null || menu == null) return "MISSING_ROOTS";

            RunStatsTracker rst = EnsureComp<RunStatsTracker>(gs);
            IntroCutsceneDirector intro = EnsureComp<IntroCutsceneDirector>(gs);
            EndingCutsceneDirector ending = EnsureComp<EndingCutsceneDirector>(gs);
            BlueprintMapUI bp = EnsureComp<BlueprintMapUI>(gs);
            SettingsMenuUI settings = EnsureComp<SettingsMenuUI>(gs);

            BuildLetterbox(canvas.transform, barlowSemi, mono, intro, ending);
            BuildBlueprintMap(canvas.transform, bpSprite, mono, bp);
            BuildSettingsAndCredits(canvas.transform, barlow, mono, inter, settings);
            WireMenuButtons(canvas.transform, mono, menu, settings);

            EditorUtility.SetDirty(rst);
            EditorUtility.SetDirty(intro);
            EditorUtility.SetDirty(ending);
            EditorUtility.SetDirty(bp);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(menu);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            return $"PHASE16_OK bp={bpSprite != null}";
        }

        private static Sprite ImportBlueprintSprite()
        {
            TextureImporter ti = AssetImporter.GetAtPath(BlueprintPath) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(BlueprintPath, ImportAssetOptions.ForceSynchronousImport);
                ti = AssetImporter.GetAtPath(BlueprintPath) as TextureImporter;
            }
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(BlueprintPath);
        }

        private static void BuildLetterbox(Transform canvas, Font semi, Font mono, IntroCutsceneDirector intro, EndingCutsceneDirector ending)
        {
            GameObject root = GetOrCreateChild(canvas, "Letterbox_Cutscene");
            StretchFull(root.GetComponent<RectTransform>());
            root.SetActive(false);

            GameObject top = GetOrCreateChild(root.transform, "Letterbox_Top");
            RectTransform tr = EnsureComp<RectTransform>(top);
            tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f); tr.anchoredPosition = Vector2.zero; tr.sizeDelta = new Vector2(0f, 130f);
            Image ti = EnsureComp<Image>(top); ti.color = Color.black; ti.raycastTarget = false;

            GameObject bot = GetOrCreateChild(root.transform, "Letterbox_Bottom");
            RectTransform br = EnsureComp<RectTransform>(bot);
            br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 0f);
            br.pivot = new Vector2(0.5f, 0f); br.anchoredPosition = Vector2.zero; br.sizeDelta = new Vector2(0f, 130f);
            Image bi = EnsureComp<Image>(bot); bi.color = Color.black; bi.raycastTarget = false;

            GameObject cap = GetOrCreateChild(bot.transform, "Cutscene_Caption");
            StretchFull(EnsureComp<RectTransform>(cap));
            Text ct = EnsureComp<Text>(cap);
            ct.font = mono; ct.fontSize = 18; ct.alignment = TextAnchor.MiddleCenter;
            ct.color = new Color(0.84f, 0.90f, 0.91f, 0.92f); ct.raycastTarget = false;

            GameObject blk = GetOrCreateChild(canvas, "Ending_Blackout");
            StretchFull(EnsureComp<RectTransform>(blk));
            Image bli = EnsureComp<Image>(blk); bli.color = Color.black; bli.raycastTarget = false;
            CanvasGroup bcg = EnsureComp<CanvasGroup>(blk); bcg.alpha = 0f; bcg.blocksRaycasts = false;
            blk.SetActive(false);

            var iSo = new SerializedObject(intro);
            iSo.FindProperty("letterboxRoot").objectReferenceValue = root;
            iSo.FindProperty("captionText").objectReferenceValue = ct;
            iSo.ApplyModifiedPropertiesWithoutUndo();

            var eSo = new SerializedObject(ending);
            eSo.FindProperty("letterboxRoot").objectReferenceValue = root;
            eSo.FindProperty("captionText").objectReferenceValue = ct;
            eSo.FindProperty("blackoutOverlay").objectReferenceValue = bcg;
            eSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildBlueprintMap(Transform canvas, Sprite bpSprite, Font mono, BlueprintMapUI bp)
        {
            GameObject panel = GetOrCreateChild(canvas, "BlueprintMap_Panel");
            StretchFull(EnsureComp<RectTransform>(panel));
            Image dim = EnsureComp<Image>(panel);
            dim.color = new Color(0.01f, 0.02f, 0.03f, 0.80f);
            dim.raycastTarget = false;

            GameObject imgGo = GetOrCreateChild(panel.transform, "Map_Image");
            RectTransform mrt = EnsureComp<RectTransform>(imgGo);
            mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.anchoredPosition = new Vector2(0f, 12f);
            mrt.sizeDelta = new Vector2(896f, 712f);
            Image mapImg = EnsureComp<Image>(imgGo);
            mapImg.sprite = bpSprite; mapImg.color = Color.white; mapImg.raycastTarget = false;

            // 7 Fog-of-War overlay rects covering normalized world bounds (-22..22 X, -13..22 Z)
            (string name, float x0, float x1, float z0, float z1)[] zones = {
                ("Fog_Hub",     -6f,   6f,  -6f,   6f),
                ("Fog_West",   -20f,  -6f,  -6f,   5.5f),
                ("Fog_NW",     -20f,  -6f,   5.5f, 20f),
                ("Fog_North",   -6f,   6f,   6f,   20f),
                ("Fog_Vent",    -5.5f,-3.5f, 5.8f, 10.2f),
                ("Fog_East",     6f,  20f,  -6f,   5.5f),
                ("Fog_NE",       6f,  20f,   5.5f, 20f),
            };
            GameObject[] fogObjs = new GameObject[zones.Length];
            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                GameObject fg = GetOrCreateChild(imgGo.transform, z.name);
                RectTransform frt = EnsureComp<RectTransform>(fg);
                frt.anchorMin = new Vector2(Mathf.InverseLerp(-22f, 22f, z.x0), Mathf.InverseLerp(-13f, 22f, z.z0));
                frt.anchorMax = new Vector2(Mathf.InverseLerp(-22f, 22f, z.x1), Mathf.InverseLerp(-13f, 22f, z.z1));
                frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                Image fi = EnsureComp<Image>(fg);
                fi.color = new Color(0.025f, 0.045f, 0.06f, i == 0 ? 0f : 0.88f);
                fi.raycastTarget = false;
                fogObjs[i] = fg;
            }

            // Exit pulsing beacon
            GameObject beacon = GetOrCreateChild(imgGo.transform, "Exit_Beacon");
            RectTransform brt = EnsureComp<RectTransform>(beacon);
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(24f, 24f);
            brt.anchoredPosition = new Vector2(0f, (Mathf.InverseLerp(-13f, 22f, -8.8f) - 0.5f) * 712f);
            Image bImg = EnsureComp<Image>(beacon); bImg.color = new Color(0.25f, 0.96f, 0.52f, 0.95f); bImg.raycastTarget = false;
            beacon.SetActive(false);

            // Live Player marker (cyan square/diamond rotated by player yaw)
            GameObject pMark = GetOrCreateChild(imgGo.transform, "Player_Marker");
            RectTransform prt = EnsureComp<RectTransform>(pMark);
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(18f, 18f);
            Image pImg = EnsureComp<Image>(pMark); pImg.color = new Color(0.28f, 0.96f, 0.98f, 1f); pImg.raycastTarget = false;

            GameObject tip = GetOrCreateChild(pMark.transform, "Heading_Pip");
            RectTransform tprt = EnsureComp<RectTransform>(tip);
            tprt.anchorMin = tprt.anchorMax = new Vector2(0.5f, 1f);
            tprt.sizeDelta = new Vector2(6f, 10f); tprt.anchoredPosition = new Vector2(0f, 6f);
            Image tpImg = EnsureComp<Image>(tip); tpImg.color = Color.white; tpImg.raycastTarget = false;

            GameObject sTxtGo = GetOrCreateChild(panel.transform, "Sectors_Text");
            RectTransform srt = EnsureComp<RectTransform>(sTxtGo);
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0f); srt.anchoredPosition = new Vector2(0f, 24f);
            srt.sizeDelta = new Vector2(720f, 34f);
            Text st = EnsureComp<Text>(sTxtGo);
            st.font = mono; st.fontSize = 16; st.alignment = TextAnchor.MiddleCenter;
            st.color = new Color(0.76f, 0.93f, 0.93f, 0.95f); st.raycastTarget = false;

            panel.SetActive(false);

            var so = new SerializedObject(bp);
            so.FindProperty("mapPanel").objectReferenceValue = panel;
            so.FindProperty("mapImageRect").objectReferenceValue = mrt;
            so.FindProperty("playerMarker").objectReferenceValue = prt;
            so.FindProperty("exitBeacon").objectReferenceValue = brt;
            so.FindProperty("sectorsText").objectReferenceValue = st;
            SerializedProperty arr = so.FindProperty("sectorFogOverlays");
            arr.arraySize = fogObjs.Length;
            for (int i = 0; i < fogObjs.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = fogObjs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildSettingsAndCredits(Transform canvas, Font barlow, Font mono, Font inter, SettingsMenuUI settings)
        {
            // SETTINGS MODAL
            GameObject sp = GetOrCreateChild(canvas, "Settings_Panel");
            StretchFull(EnsureComp<RectTransform>(sp));
            Image sbg = EnsureComp<Image>(sp); sbg.color = new Color(0.01f, 0.015f, 0.022f, 0.96f);

            GameObject card = GetOrCreateChild(sp.transform, "Settings_Card");
            RectTransform crt = EnsureComp<RectTransform>(card);
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(680f, 640f);
            Image cimg = EnsureComp<Image>(card); cimg.color = new Color(0.045f, 0.06f, 0.08f, 0.96f);

            MakeText(card.transform, "Hdr", "SETTINGS", barlow, 36, new Vector2(0, 270), new Vector2(600, 46), TextAnchor.MiddleCenter, new Color(0.90f, 0.94f, 0.95f));

            Slider sens = MakeSliderRow(card.transform, "Row_Sens", "MOUSE SENSITIVITY", mono, 200f, 0.05f, 0.60f, 0.14f, out Text sensVal);
            Toggle invY = MakeToggleRow(card.transform, "Row_InvertY", "INVERT LOOK Y", mono, 148f, false);
            Toggle bob = MakeToggleRow(card.transform, "Row_HeadBob", "CAMERA HEAD-BOB", mono, 104f, true);
            Toggle subs = MakeToggleRow(card.transform, "Row_Subs", "SUBTITLES (PA / BARKS)", mono, 60f, true);
            Slider vm = MakeSliderRow(card.transform, "Row_Master", "MASTER VOLUME", mono, 6f, 0f, 1f, 1f, out _);
            Slider va = MakeSliderRow(card.transform, "Row_Amb", "AMBIENCE & STEMS", mono, -44f, 0f, 1f, 0.85f, out _);
            Slider vv = MakeSliderRow(card.transform, "Row_Voice", "VOICE & PA LOGS", mono, -94f, 0f, 1f, 1f, out _);
            Slider vs = MakeSliderRow(card.transform, "Row_Sfx", "SFX & FOOTSTEPS", mono, -144f, 0f, 1f, 0.9f, out _);
            Slider exp = MakeSliderRow(card.transform, "Row_Exp", "EXPOSURE / BRIGHTNESS", mono, -194f, -0.8f, 0.8f, 0f, out Text expVal);

            MakeText(card.transform, "Qual_Lbl", "GRAPHICS QUALITY", mono, 14, new Vector2(-175, -242), new Vector2(240, 28), TextAnchor.MiddleLeft, new Color(0.75f, 0.82f, 0.84f));
            Button q0 = MakeButton(card.transform, "Btn_QualLow", "LOW", mono, new Vector2(18, -242), new Vector2(96, 34), new Color(0.06f, 0.08f, 0.11f, 0.9f));
            Button q1 = MakeButton(card.transform, "Btn_QualBal", "BALANCED", mono, new Vector2(124, -242), new Vector2(106, 34), new Color(0.06f, 0.08f, 0.11f, 0.9f));
            Button q2 = MakeButton(card.transform, "Btn_QualHigh", "HIGH", mono, new Vector2(230, -242), new Vector2(96, 34), new Color(0.14f, 0.34f, 0.38f, 0.95f));
            UnityEventTools.AddIntPersistentListener(q0.onClick, settings.SetQualityPreset, 0);
            UnityEventTools.AddIntPersistentListener(q1.onClick, settings.SetQualityPreset, 1);
            UnityEventTools.AddIntPersistentListener(q2.onClick, settings.SetQualityPreset, 2);

            Button bReset = MakeButton(card.transform, "Btn_Reset", "RESET DEFAULTS", mono, new Vector2(-120, -290), new Vector2(200, 38), new Color(0.16f, 0.10f, 0.09f, 0.95f));
            Button bClose = MakeButton(card.transform, "Btn_CloseSettings", "CLOSE", mono, new Vector2(120, -290), new Vector2(200, 38), new Color(0.12f, 0.28f, 0.32f, 0.95f));
            UnityEventTools.AddPersistentListener(bReset.onClick, settings.ResetDefaults);
            UnityEventTools.AddPersistentListener(bClose.onClick, settings.CloseSettings);
            sp.SetActive(false);

            // CREDITS MODAL
            GameObject cp = GetOrCreateChild(canvas, "Credits_Panel");
            StretchFull(EnsureComp<RectTransform>(cp));
            Image cpbg = EnsureComp<Image>(cp); cpbg.color = new Color(0.015f, 0.02f, 0.03f, 0.92f);

            GameObject cc = GetOrCreateChild(cp.transform, "Credits_Card");
            RectTransform ccrt = EnsureComp<RectTransform>(cc);
            ccrt.anchorMin = ccrt.anchorMax = new Vector2(0.5f, 0.5f);
            ccrt.sizeDelta = new Vector2(680f, 520f);
            Image ccimg = EnsureComp<Image>(cc); ccimg.color = new Color(0.045f, 0.06f, 0.08f, 0.97f);

            MakeText(cc.transform, "CHdr", "DEAD SIGNAL // CREDITS & LICENSES", barlow, 32, new Vector2(0, 212), new Vector2(620, 44), TextAnchor.MiddleCenter, new Color(0.90f, 0.94f, 0.95f));
            string body =
                "STATION KESTREL — DIRECTOR'S CUT (v2.0)\n" +
                "Designed & Engineered at $0.00 Spend with Open-Source & CC0 Craft\n\n" +
                "• Engine: Unity 6 URP (6000.0.85f2, ARM64 / Universal macOS)\n" +
                "• 3D Creature Base: Grab3D horror-monster (CC0 1.0 Public Domain)\n" +
                "• Rigging, Animation & Viewmodel: Blender 5.3.1 (GPL host / MIT output)\n" +
                "• 51 Props & 6×2K PBR Sets: Poly Haven (CC0 1.0 Public Domain)\n" +
                "• Local Voice Synthesis: Kokoro-ONNX v1.0 (Apache 2.0) + FFmpeg\n" +
                "• Typography: Barlow Condensed, IBM Plex Mono, Inter (SIL OFL 1.1)\n\n" +
                "All audio, textures, shaders, and code verified free for portfolio\n" +
                "distribution. Full ledger: docs/ASSET_LICENSES.md";
            MakeText(cc.transform, "CBody", body, inter, 16, new Vector2(0, 10), new Vector2(610, 320), TextAnchor.MiddleCenter, new Color(0.80f, 0.86f, 0.88f));
            Button cClose = MakeButton(cc.transform, "Btn_CloseCredits", "CLOSE", mono, new Vector2(0, -210), new Vector2(200, 40), new Color(0.12f, 0.28f, 0.32f, 0.95f));
            UnityEventTools.AddPersistentListener(cClose.onClick, settings.CloseCredits);
            cp.SetActive(false);

            var so = new SerializedObject(settings);
            so.FindProperty("settingsPanel").objectReferenceValue = sp;
            so.FindProperty("creditsPanel").objectReferenceValue = cp;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sens;
            so.FindProperty("sensitivityValueText").objectReferenceValue = sensVal;
            so.FindProperty("invertYToggle").objectReferenceValue = invY;
            so.FindProperty("headBobToggle").objectReferenceValue = bob;
            so.FindProperty("subtitlesToggle").objectReferenceValue = subs;
            so.FindProperty("masterVolSlider").objectReferenceValue = vm;
            so.FindProperty("ambienceVolSlider").objectReferenceValue = va;
            so.FindProperty("voiceVolSlider").objectReferenceValue = vv;
            so.FindProperty("sfxVolSlider").objectReferenceValue = vs;
            so.FindProperty("exposureSlider").objectReferenceValue = exp;
            so.FindProperty("exposureValueText").objectReferenceValue = expVal;
            SerializedProperty qa = so.FindProperty("qualityButtons");
            qa.arraySize = 3;
            qa.GetArrayElementAtIndex(0).objectReferenceValue = q0;
            qa.GetArrayElementAtIndex(1).objectReferenceValue = q1;
            qa.GetArrayElementAtIndex(2).objectReferenceValue = q2;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireMenuButtons(Transform canvas, Font mono, MenuController menu, SettingsMenuUI settings)
        {
            Transform title = canvas.Find("Title_Panel");
            if (title != null)
            {
                Button bSet = MakeButton(title, "Btn_TitleSettings", "SETTINGS", mono, new Vector2(-84f, -342f), new Vector2(150f, 36f), new Color(0.06f, 0.09f, 0.12f, 0.88f));
                Button bCred = MakeButton(title, "Btn_TitleCredits", "CREDITS", mono, new Vector2(84f, -342f), new Vector2(150f, 36f), new Color(0.06f, 0.09f, 0.12f, 0.88f));
                UnityEventTools.AddPersistentListener(bSet.onClick, menu.OnSettingsClicked);
                UnityEventTools.AddPersistentListener(bCred.onClick, menu.OnCreditsClicked);
            }
            Transform pause = canvas.Find("Pause_Panel");
            if (pause != null)
            {
                Button pSet = MakeButton(pause, "Btn_PauseSettings", "SETTINGS", mono, new Vector2(0f, -210f), new Vector2(220f, 40f), new Color(0.08f, 0.14f, 0.18f, 0.92f));
                UnityEventTools.AddPersistentListener(pSet.onClick, menu.OnSettingsClicked);
            }
        }

        private static T EnsureComp<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        private static GameObject GetOrCreateChild(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) return t.gameObject;
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static Text MakeText(Transform p, string name, string txt, Font f, int size, Vector2 pos, Vector2 sz, TextAnchor align, Color col)
        {
            GameObject go = GetOrCreateChild(p, name);
            RectTransform rt = EnsureComp<RectTransform>(go);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = sz;
            Text t = EnsureComp<Text>(go);
            t.text = txt; t.font = f; t.fontSize = size; t.alignment = align; t.color = col; t.raycastTarget = false;
            return t;
        }

        private static Button MakeButton(Transform p, string name, string label, Font f, Vector2 pos, Vector2 sz, Color bgCol)
        {
            GameObject go = GetOrCreateChild(p, name);
            RectTransform rt = EnsureComp<RectTransform>(go);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = sz;
            Image img = EnsureComp<Image>(go); img.color = bgCol;
            Button btn = EnsureComp<Button>(go); btn.targetGraphic = img;
            btn.onClick.RemoveAllListeners();
            Text t = MakeText(go.transform, "Label", label, f, 15, Vector2.zero, sz, TextAnchor.MiddleCenter, new Color(0.90f, 0.94f, 0.95f));
            t.raycastTarget = false;
            return btn;
        }

        private static Slider MakeSliderRow(Transform p, string name, string label, Font f, float y, float min, float max, float val, out Text valText)
        {
            GameObject row = GetOrCreateChild(p, name);
            RectTransform rrt = EnsureComp<RectTransform>(row);
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0f, y); rrt.sizeDelta = new Vector2(590f, 32f);
            MakeText(row.transform, "Lbl", label, f, 14, new Vector2(-175f, 0f), new Vector2(230f, 28f), TextAnchor.MiddleLeft, new Color(0.78f, 0.85f, 0.86f));

            GameObject slGo = GetOrCreateChild(row.transform, "Slider");
            RectTransform srt = EnsureComp<RectTransform>(slGo);
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(78f, 0f); srt.sizeDelta = new Vector2(250f, 20f);
            Image bg = EnsureComp<Image>(slGo); bg.color = new Color(0.11f, 0.15f, 0.19f, 1f);

            GameObject fillArea = GetOrCreateChild(slGo.transform, "Fill Area");
            StretchFull(EnsureComp<RectTransform>(fillArea));
            GameObject fill = GetOrCreateChild(fillArea.transform, "Fill");
            StretchFull(EnsureComp<RectTransform>(fill));
            Image fi = EnsureComp<Image>(fill); fi.color = new Color(0.24f, 0.78f, 0.80f, 0.95f);

            GameObject handleArea = GetOrCreateChild(slGo.transform, "Handle Slide Area");
            StretchFull(EnsureComp<RectTransform>(handleArea));
            GameObject handle = GetOrCreateChild(handleArea.transform, "Handle");
            RectTransform hrt = EnsureComp<RectTransform>(handle); hrt.sizeDelta = new Vector2(14f, 24f);
            Image hi = EnsureComp<Image>(handle); hi.color = new Color(0.92f, 0.96f, 0.97f, 1f);

            Slider sl = EnsureComp<Slider>(slGo);
            sl.fillRect = fill.GetComponent<RectTransform>();
            sl.handleRect = hrt;
            sl.targetGraphic = hi;
            sl.minValue = min; sl.maxValue = max; sl.value = val;

            valText = MakeText(row.transform, "Val", "", f, 13, new Vector2(250f, 0f), new Vector2(82f, 28f), TextAnchor.MiddleRight, new Color(0.75f, 0.88f, 0.88f));
            return sl;
        }

        private static Toggle MakeToggleRow(Transform p, string name, string label, Font f, float y, bool isOn)
        {
            GameObject row = GetOrCreateChild(p, name);
            RectTransform rrt = EnsureComp<RectTransform>(row);
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0f, y); rrt.sizeDelta = new Vector2(590f, 30f);
            MakeText(row.transform, "Lbl", label, f, 14, new Vector2(-175f, 0f), new Vector2(260f, 28f), TextAnchor.MiddleLeft, new Color(0.78f, 0.85f, 0.86f));

            GameObject tgGo = GetOrCreateChild(row.transform, "Toggle");
            RectTransform trt = EnsureComp<RectTransform>(tgGo);
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(22f, 0f); trt.sizeDelta = new Vector2(26f, 26f);
            Image bg = EnsureComp<Image>(tgGo); bg.color = new Color(0.11f, 0.16f, 0.20f, 1f);

            GameObject ck = GetOrCreateChild(tgGo.transform, "Check");
            RectTransform ckrt = EnsureComp<RectTransform>(ck);
            ckrt.anchorMin = ckrt.anchorMax = new Vector2(0.5f, 0.5f); ckrt.sizeDelta = new Vector2(14f, 14f);
            Image ci = EnsureComp<Image>(ck); ci.color = new Color(0.28f, 0.88f, 0.88f, 1f);

            Toggle tg = EnsureComp<Toggle>(tgGo);
            tg.targetGraphic = bg; tg.graphic = ci; tg.isOn = isOn;
            return tg;
        }
    }
}
