using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Horror;

namespace DeadSignal.EditorTools
{
    public static class Phase17SetupBuilder
    {
        private const string MatDir = "Assets/_Project/Materials/Phase17";

        [MenuItem("DeadSignal/Phase 17 - Custom URP Shaders & GPU Instancing")]
        public static string BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(MatDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "Phase17");
            }

            Shader rippleSh = Shader.Find("DeadSignal/WetFloorRipples");
            Shader glassSh = Shader.Find("DeadSignal/ContainmentGlass");
            Shader staticSh = Shader.Find("DeadSignal/HorrorStaticVignette");
            if (rippleSh == null || glassSh == null || staticSh == null)
            {
                return $"SHADER_MISSING ripple={rippleSh != null} glass={glassSh != null} static={staticSh != null}";
            }

            Material matRipple = GetOrCreateMat($"{MatDir}/Mat_WetFloorRipples.mat", rippleSh);
            matRipple.SetColor("_Tint", new Color(0.02f, 0.035f, 0.045f, 0.14f));
            matRipple.SetColor("_RippleColor", new Color(0.28f, 0.44f, 0.48f, 0.28f));
            matRipple.enableInstancing = true;

            Material matGlass = GetOrCreateMat($"{MatDir}/Mat_ContainmentGlass.mat", glassSh);
            matGlass.SetColor("_BaseColor", new Color(0.07f, 0.30f, 0.34f, 0.22f));
            matGlass.SetColor("_RimColor", new Color(0.30f, 0.90f, 0.98f, 0.80f));

            Material matStatic = GetOrCreateMat($"{MatDir}/Mat_HorrorStaticVignette.mat", staticSh);
            matStatic.SetFloat("_StaticIntensity", 0.0f);
            matStatic.SetColor("_Tint", new Color(0.45f, 0.06f, 0.06f, 1.0f));

            // 1. Place 6 collider-free animated drip-ripple puddles under pipes
            GameObject atmo = GameObject.Find("Level_Atmosphere");
            if (atmo == null) atmo = new GameObject("Level_Atmosphere");
            Transform oldRipples = atmo.transform.Find("Phase17_WetRipples");
            if (oldRipples != null) Object.DestroyImmediate(oldRipples.gameObject);
            GameObject ripRoot = new GameObject("Phase17_WetRipples");
            ripRoot.transform.SetParent(atmo.transform, false);

            (Vector3 pos, float sz)[] puddles = {
                (new Vector3(-1.3f, 0.008f,  2.6f), 2.1f),
                (new Vector3( 2.2f, 0.008f, -1.6f), 1.8f),
                (new Vector3(-13.8f,0.008f,  1.2f), 2.0f),
                (new Vector3( 1.0f, 0.008f, 13.4f), 2.2f),
                (new Vector3(13.6f, 0.008f, -0.8f), 2.1f),
                (new Vector3(15.6f, 0.008f,  1.6f), 1.6f),
            };
            for (int i = 0; i < puddles.Length; i++)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"RipplePuddle_{i + 1}";
                q.transform.SetParent(ripRoot.transform, false);
                q.transform.position = puddles[i].pos;
                q.transform.rotation = Quaternion.Euler(90f, i * 47f, 0f);
                q.transform.localScale = Vector3.one * puddles[i].sz;
                Collider col = q.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
                Renderer r = q.GetComponent<Renderer>();
                r.sharedMaterial = matRipple;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // 2. Apply ContainmentGlass shader to East Lab containment chamber glass cylinder
            int glassHits = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if ((n.Contains("containment") || n.Contains("pod_glass") || (n.Contains("glass") && n.Contains("lab"))) &&
                    !n.Contains("shard") && r.gameObject.layer != LayerMask.NameToLayer("Environment"))
                {
                    r.sharedMaterial = matGlass;
                    glassHits++;
                }
            }

            // 3. Create StaticVignette_Overlay inside HUD_Root (drives shader property live)
            GameObject hudRoot = GameObject.Find("GameUI_Canvas/HUD_Root");
            if (hudRoot != null)
            {
                Transform ex = hudRoot.transform.Find("StaticVignette_Overlay");
                GameObject ov = ex != null ? ex.gameObject : new GameObject("StaticVignette_Overlay", typeof(RectTransform));
                if (ex == null) { ov.transform.SetParent(hudRoot.transform, false); ov.transform.SetAsFirstSibling(); }
                RectTransform rt = ov.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                Image img = ov.GetComponent<Image>();
                if (img == null) img = ov.AddComponent<Image>();
                img.material = matStatic;
                img.color = new Color(1f, 1f, 1f, 0.35f);
                img.raycastTarget = false;
            }
            ProximityGlitchEffect pge = Object.FindFirstObjectByType<ProximityGlitchEffect>(FindObjectsInactive.Include);
            if (pge != null)
            {
                SerializedObject pSo = new SerializedObject(pge);
                pSo.FindProperty("_staticOverlayMat").objectReferenceValue = matStatic;
                pSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pge);
            }
            GameObject scCard = GameObject.Find("GameUI_Canvas/Settings_Panel/Settings_Card");
            if (scCard != null)
            {
                Image sci = scCard.GetComponent<Image>();
                if (sci != null) { sci.color = new Color(0.038f, 0.052f, 0.070f, 1.0f); EditorUtility.SetDirty(sci); }
            }

            // 4. Enable GPU instancing on all repeated Lit prop materials
            int instanced = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Materials" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m != null && m.shader != null && m.shader.name.Contains("Lit") && !m.enableInstancing)
                {
                    m.enableInstancing = true;
                    EditorUtility.SetDirty(m);
                    instanced++;
                }
            }

            // 5. Update Title footer version label v1.0 -> v2.0
            GameObject footer = GameObject.Find("GameUI_Canvas/Title_Panel/Credits_Footer");
            if (footer != null)
            {
                Text ft = footer.GetComponent<Text>();
                if (ft != null)
                {
                    ft.text = "UNITY 6 URP   •   C#   •   BLENDER   •   CC0 POLY HAVEN & GRAB3D   •   LOCAL KOKORO AUDIO   •   DIRECTOR'S CUT v2.0";
                    EditorUtility.SetDirty(ft);
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            return $"PHASE17_OK ripples={puddles.Length} glass={glassHits} instanced={instanced}";
        }

        private static Material GetOrCreateMat(string path, Shader sh)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = sh;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
