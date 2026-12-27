using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using DeadSignal.Audio;
using DeadSignal.UI;

namespace DeadSignal.EditorTools
{
    public static class Phase15SetupBuilder
    {
        [MenuItem("DeadSignal/Phase 15 - Audio Drama, Footsteps & 5-Stems")]
        public static string BuildAll()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            GameObject gs = GameObject.Find("GameSystems");
            if (gs == null) return "NO_GAMESYSTEMS";

            SurfaceFootstepSystem sfs = gs.GetComponent<SurfaceFootstepSystem>();
            if (sfs == null) sfs = gs.AddComponent<SurfaceFootstepSystem>();
            SerializedObject sSo = new SerializedObject(sfs);
            int steps = 0;
            steps += FillClips(sSo, "wetConcreteClips", "Assets/_Project/Audio/Footsteps", "wet_concrete");
            steps += FillClips(sSo, "steelGrateClips", "Assets/_Project/Audio/Footsteps", "steel_grate");
            steps += FillClips(sSo, "labTileClips", "Assets/_Project/Audio/Footsteps", "lab_tile");
            steps += FillClips(sSo, "ventDuctClips", "Assets/_Project/Audio/Footsteps", "vent_duct");
            sSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sfs);

            AdaptiveAudioMixer mix = gs.GetComponent<AdaptiveAudioMixer>();
            if (mix == null) mix = gs.AddComponent<AdaptiveAudioMixer>();
            SerializedObject mSo = new SerializedObject(mix);
            int stems = 0, pas = 0, barks = 0;
            bool Wire(string prop, string path, bool loop)
            {
                AudioClip c = ImportWav(path, loop);
                if (c != null) { mSo.FindProperty(prop).objectReferenceValue = c; return true; }
                return false;
            }
            if (Wire("stemSubDrone", "Assets/_Project/Audio/Stems/stem_subdrone.wav", true)) stems++;
            if (Wire("stemMetallicBed", "Assets/_Project/Audio/Stems/stem_metallicbed.wav", true)) stems++;
            if (Wire("stemTensionStrings", "Assets/_Project/Audio/Stems/stem_tensionstrings.wav", true)) stems++;
            if (Wire("stemChasePulse", "Assets/_Project/Audio/Stems/stem_chasepulse.wav", true)) stems++;
            if (Wire("stemAirlockHum", "Assets/_Project/Audio/Stems/stem_airlockhum.wav", true)) stems++;
            if (Wire("paCell1", "Assets/_Project/Audio/PA/pa_cell1.wav", false)) pas++;
            if (Wire("paCell2", "Assets/_Project/Audio/PA/pa_cell2.wav", false)) pas++;
            if (Wire("paCell3", "Assets/_Project/Audio/PA/pa_cell3.wav", false)) pas++;
            if (Wire("paEpilogue", "Assets/_Project/Audio/PA/pa_epilogue.wav", false)) pas++;
            if (Wire("barkFirstSight", "Assets/_Project/Audio/Barks/mara_first_sight.wav", false)) barks++;
            if (Wire("barkCrowbar", "Assets/_Project/Audio/Barks/mara_crowbar.wav", false)) barks++;
            if (Wire("barkLockerNear", "Assets/_Project/Audio/Barks/mara_locker_near.wav", false)) barks++;
            if (Wire("barkCellFull", "Assets/_Project/Audio/Barks/mara_cell_full.wav", false)) barks++;
            mSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mix);

            bool subtitleOk = WireSubtitleBanner();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            return $"PHASE15_OK steps={steps}/12 stems={stems}/5 pa={pas}/4 barks={barks}/4 subtitle={subtitleOk}";
        }

        private static bool WireSubtitleBanner()
        {
            GameHUD hud = Object.FindFirstObjectByType<GameHUD>(FindObjectsInactive.Include);
            GameObject canvas = GameObject.Find("GameUI_Canvas");
            if (hud == null || canvas == null) return false;

            Font interFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Inter.ttf");
            if (interFont == null) interFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Transform existing = canvas.transform.Find("Subtitle_Banner");
            GameObject banner = existing != null ? existing.gameObject : new GameObject("Subtitle_Banner");
            if (existing == null) banner.transform.SetParent(canvas.transform, false);

            RectTransform brt = banner.GetComponent<RectTransform>();
            if (brt == null) brt = banner.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 88f);
            brt.sizeDelta = new Vector2(860f, 56f);

            Image bg = banner.GetComponent<Image>();
            if (bg == null) bg = banner.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.04f, 0.055f, 0.78f);
            bg.raycastTarget = false;

            CanvasGroup cg = banner.GetComponent<CanvasGroup>();
            if (cg == null) cg = banner.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Transform txtT = banner.transform.Find("Subtitle_Text");
            GameObject txtGo = txtT != null ? txtT.gameObject : new GameObject("Subtitle_Text");
            if (txtT == null) txtGo.transform.SetParent(banner.transform, false);

            RectTransform trt = txtGo.GetComponent<RectTransform>();
            if (trt == null) trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18f, 6f);
            trt.offsetMax = new Vector2(-18f, -6f);

            Text txt = txtGo.GetComponent<Text>();
            if (txt == null) txt = txtGo.AddComponent<Text>();
            txt.font = interFont;
            txt.fontSize = 20;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.92f, 0.94f, 0.95f, 0.96f);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            txt.text = string.Empty;

            Shadow sh = txtGo.GetComponent<Shadow>();
            if (sh == null) sh = txtGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
            sh.effectDistance = new Vector2(1f, -1f);

            banner.SetActive(false);

            SerializedObject hSo = new SerializedObject(hud);
            hSo.FindProperty("subtitleGroup").objectReferenceValue = cg;
            hSo.FindProperty("subtitleText").objectReferenceValue = txt;
            hSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);
            return true;
        }

        private static int FillClips(SerializedObject so, string prop, string dir, string prefix)
        {
            SerializedProperty arr = so.FindProperty(prop);
            arr.arraySize = 3;
            int ok = 0;
            for (int i = 1; i <= 3; i++)
            {
                AudioClip c = ImportWav($"{dir}/{prefix}_{i}.wav", false);
                arr.GetArrayElementAtIndex(i - 1).objectReferenceValue = c;
                if (c != null) ok++;
            }
            return ok;
        }

        private static AudioClip ImportWav(string path, bool loop)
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
                var s = imp.defaultSampleSettings;
                s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.85f;
                imp.defaultSampleSettings = s;
                imp.forceToMono = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
