using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Gameplay;
using DeadSignal.Horror;
using DeadSignal.UI;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 11 polish builder ($0.00 spend, idempotent):
    /// - Wires IntroFade_Overlay & Toast_Banner into GameHUD (Barlow/IBM Plex Mono)
    /// - Wires PowerPanel.surgeLights to Hub LightFlickers
    /// - Darkens stark white power_box_01 material
    /// - Adds subtle cool right-side Hub bounce fill + pickup glints on Keycard, Crowbar, and LoreNotes
    /// - Softens any square decal edge behind Storage Locker 03
    /// </summary>
    public static class Phase11PolishBuilder
    {
        [MenuItem("DeadSignal/Phase 11 - Playable Feel & Readability Polish")]
        public static string BuildAll()
        {
            string uiLog = BuildIntroFadeAndToastUI();
            int surgeCount = WirePowerPanelSurgeLights();
            string lightLog = ApplyLightingAndGlintPolish();
            int hiddenDecals = SoftenStorageBackWallDecal();

            foreach (var pr in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
            {
                pr.RenderProbe();
                EditorUtility.SetDirty(pr);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            return $"PHASE11_OK ui=[{uiLog}] surgeLights={surgeCount} light=[{lightLog}] hiddenDecals={hiddenDecals}";
        }

        private static string BuildIntroFadeAndToastUI()
        {
            GameObject canvas = GameObject.Find("GameUI_Canvas");
            if (canvas == null) return "NO_CANVAS";
            GameHUD hud = canvas.GetComponentInChildren<GameHUD>(true);
            if (hud == null) return "NO_HUD";
            Font fMono = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/IBMPlexMono-Medium.ttf");

            // 1. IntroFade_Overlay (full-screen black, raycast-safe false, default OFF until Play clicked)
            Transform oldFade = canvas.transform.Find("IntroFade_Overlay");
            if (oldFade != null) Object.DestroyImmediate(oldFade.gameObject);
            GameObject fadeGO = new GameObject("IntroFade_Overlay", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fadeGO.transform.SetParent(canvas.transform, false);
            fadeGO.transform.SetAsLastSibling();
            RectTransform frt = fadeGO.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            Image fImg = fadeGO.GetComponent<Image>();
            fImg.color = Color.black;
            fImg.raycastTarget = false;
            CanvasGroup fcg = fadeGO.GetComponent<CanvasGroup>();
            fcg.alpha = 0f;
            fcg.blocksRaycasts = false;
            fcg.interactable = false;
            fadeGO.SetActive(false);

            // 2. Toast_Banner (top-center subtle notification pill under Inventory line)
            Transform hudRoot = canvas.transform.Find("HUD_Root");
            Transform toastParent = hudRoot != null ? hudRoot : canvas.transform;
            Transform oldToast = toastParent.Find("Toast_Banner");
            if (oldToast != null) Object.DestroyImmediate(oldToast.gameObject);

            GameObject toastGO = new GameObject("Toast_Banner", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Outline));
            toastGO.transform.SetParent(toastParent, false);
            RectTransform trt = toastGO.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -54f);
            trt.sizeDelta = new Vector2(460f, 40f);
            Image tBg = toastGO.GetComponent<Image>();
            tBg.color = new Color(0.03f, 0.05f, 0.07f, 0.84f);
            tBg.raycastTarget = false;
            Outline ol = toastGO.GetComponent<Outline>();
            ol.effectColor = new Color(0.28f, 0.86f, 0.88f, 0.62f);
            ol.effectDistance = new Vector2(1f, -1f);
            CanvasGroup tcg = toastGO.GetComponent<CanvasGroup>();
            tcg.alpha = 0f;
            tcg.blocksRaycasts = false;
            tcg.interactable = false;

            GameObject textGO = new GameObject("Toast_Text", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(toastGO.transform, false);
            RectTransform txtRt = textGO.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(14f, 0f);
            txtRt.offsetMax = new Vector2(-14f, 0f);
            Text tt = textGO.GetComponent<Text>();
            if (fMono != null) tt.font = fMono;
            tt.fontSize = 18;
            tt.alignment = TextAnchor.MiddleCenter;
            tt.color = new Color(0.86f, 0.96f, 0.98f, 0.96f);
            tt.text = "";
            tt.raycastTarget = false;
            toastGO.SetActive(false);

            SerializedObject hso = new SerializedObject(hud);
            hso.FindProperty("introFadeGroup").objectReferenceValue = fcg;
            hso.FindProperty("toastGroup").objectReferenceValue = tcg;
            hso.FindProperty("toastText").objectReferenceValue = tt;
            hso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);
            return "fade+toast_wired";
        }

        private static int WirePowerPanelSurgeLights()
        {
            PowerPanel panel = Object.FindFirstObjectByType<PowerPanel>();
            if (panel == null) return 0;
            var list = new List<LightFlicker>();
            foreach (string n in new[] { "Light_Hub_Center", "Light_PowerPanel_Amber", "Light_NorthCorridor", "Light_WestCorridor_Door" })
            {
                GameObject go = GameObject.Find(n);
                if (go == null) continue;
                LightFlicker lf = go.GetComponent<LightFlicker>();
                if (lf != null) list.Add(lf);
            }
            SerializedObject so = new SerializedObject(panel);
            SerializedProperty arr = so.FindProperty("surgeLights");
            arr.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(panel);
            return list.Count;
        }

        private static string ApplyLightingAndGlintPolish()
        {
            // 1. Darken stark white CC0 power_box_01 so it blends into Hub/Medbay/East Lab walls!
            Material pbMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Phase10_CC0/Mat_CC0_power_box_01.mat");
            bool darkenedBox = false;
            if (pbMat != null)
            {
                pbMat.SetColor("_BaseColor", new Color(0.42f, 0.45f, 0.48f, 1f));
                pbMat.SetFloat("_Smoothness", 0.36f);
                EditorUtility.SetDirty(pbMat);
                darkenedBox = true;
            }

            // 2. Soft zero-shadow Hub right-side bounce fill so Locker 01 & foreground puddles read cleanly
            GameObject atm = GameObject.Find("Level_Atmosphere");
            Transform parent = atm != null ? atm.transform : null;
            GameObject oldFill = GameObject.Find("Light_Hub_RightFill");
            if (oldFill != null) Object.DestroyImmediate(oldFill);
            GameObject fillGO = new GameObject("Light_Hub_RightFill");
            if (parent != null) fillGO.transform.SetParent(parent, false);
            fillGO.layer = 0;
            fillGO.transform.position = new Vector3(3.15f, 2.35f, 1.95f);
            Light fl = fillGO.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(0.50f, 0.69f, 0.90f);
            fl.intensity = 4.2f;
            fl.range = 10.5f;
            fl.shadows = LightShadows.None;

            // 3. Subtle non-arcade glint point lights on Keycard, Crowbar & 3 LoreNotes
            int glints = 0;
            glints += EnsureGlint("KeyItem_Keycard_Medbay", new Color(0.40f, 0.90f, 1.00f), 0.90f, 2.0f, new Vector3(0f, 0.16f, 0f));
            glints += EnsureGlint("KeyItem_Crowbar_Storage", new Color(1.00f, 0.56f, 0.34f), 1.05f, 2.2f, new Vector3(0f, 0.22f, 0f));
            glints += EnsureGlint("LoreNote_1_Hub", new Color(1.00f, 0.85f, 0.62f), 0.65f, 1.6f, new Vector3(0f, 0.18f, 0f));
            glints += EnsureGlint("LoreNote_2_Medbay", new Color(1.00f, 0.85f, 0.62f), 0.65f, 1.6f, new Vector3(0f, 0.18f, 0f));
            glints += EnsureGlint("LoreNote_3_Storage", new Color(1.00f, 0.85f, 0.62f), 0.65f, 1.6f, new Vector3(0f, 0.18f, 0f));

            // 4. Gently brighten North Storage back-wall ambient reach so Crowbar bench reads organically
            GameObject ls = GameObject.Find("Light_Storage_Main");
            if (ls != null && ls.GetComponent<Light>() != null)
            {
                ls.GetComponent<Light>().range = 16.5f;
                EditorUtility.SetDirty(ls.GetComponent<Light>());
            }

            return $"darkBox={darkenedBox} hubFill=True glints={glints}";
        }

        private static int EnsureGlint(string targetName, Color col, float intensity, float range, Vector3 localOffset)
        {
            GameObject target = GameObject.Find(targetName);
            if (target == null) return 0;
            Transform old = target.transform.Find("Pickup_Glint");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject g = new GameObject("Pickup_Glint");
            g.transform.SetParent(target.transform, false);
            g.transform.localPosition = localOffset;
            g.layer = 0;
            Light l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return 1;
        }

        private static int SoftenStorageBackWallDecal()
        {
            int count = 0;
            GameObject signRoot = GameObject.Find("Level_SignageAndDecals");
            if (signRoot == null) return 0;
            foreach (Renderer r in signRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.position.z > 16.5f && Mathf.Abs(r.transform.position.x) < 2.2f && r.transform.position.y > 0.4f)
                {
                    r.gameObject.SetActive(false);
                    count++;
                }
            }
            return count;
        }
    }
}
