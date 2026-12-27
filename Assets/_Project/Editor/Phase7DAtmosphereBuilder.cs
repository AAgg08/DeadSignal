using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using DeadSignal.Horror;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 7D Cinematic Lighting, Atmospheric VFX & Post-Processing:
    /// - Restores & tunes persisted URP sub-assets on DeadSignal_GlobalVolumeProfile.asset
    /// - Bakes 4 per-room ReflectionProbes for wet-puddle & bio-metal reflections
    /// - Builds soft additive Volumetric Light Shafts under key fixtures
    /// - Builds ParticleSystem dust motes, pipe steam leaks & flicker-synced spark bursts
    /// - Refines 3-point horror color separation & Exp2 fog
    /// - Upgrades Title_Panel scrim & typography framing for Steam capsule boot screen
    /// </summary>
    public static class Phase7DAtmosphereBuilder
    {
        public const string ProbesDir = "Assets/_Project/Textures/Generated/ReflectionProbes";

        [MenuItem("DeadSignal/Phase 7D - Atmosphere, Probes & Post-Processing")]
        public static string BuildAll()
        {
            ProceduralHeroAssets.AssetPack pack = ProceduralHeroAssets.EnsureAllAssets();
            if (!Directory.Exists(ProbesDir)) Directory.CreateDirectory(ProbesDir);

            RebuildGlobalVolumeProfile();
            RefineLightingAndFog();

            // Clean old Level_Atmosphere
            GameObject old = GameObject.Find("Level_Atmosphere");
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject("Level_Atmosphere");
            root.layer = 0;

            BuildVolumetricLightShafts(root.transform, pack);
            BuildAtmosphereParticles(root.transform, pack);
            BuildAndBakeReflectionProbes(root.transform);
            UpgradeTitlePanelFraming(pack);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            return "PHASE_7D_COMPLETE";
        }

        // ------------------------------------------------------------------
        // 1. Restore & Persist URP Global Volume Profile Sub-Assets!
        // ------------------------------------------------------------------
        private static void RebuildGlobalVolumeProfile()
        {
            string path = "Assets/_Project/Materials/DeadSignal_GlobalVolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            // Clear old broken/null entries and remove stale sub-assets
            profile.components.Clear();
            Object[] existingSubs = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object o in existingSubs)
            {
                if (o != null && o != profile && o is VolumeComponent)
                {
                    Object.DestroyImmediate(o, true);
                }
            }

            // 1. ACES Tonemapping
            var tonemap = ScriptableObject.CreateInstance<Tonemapping>();
            tonemap.name = "Tonemapping";
            tonemap.mode.Override(TonemappingMode.ACES);
            AddSub(profile, tonemap, path);

            // 2. Tight cinematic Bloom (only HDR emissives, optics, tubes & plasma cores glow)
            var bloom = ScriptableObject.CreateInstance<Bloom>();
            bloom.name = "Bloom";
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.34f);
            bloom.scatter.Override(0.58f);
            bloom.tint.Override(new Color(0.92f, 0.96f, 1.0f));
            AddSub(profile, bloom, path);

            // 3. Color Adjustments (rich moody horror contrast without crushing or milky shadows)
            var colorAdj = ScriptableObject.CreateInstance<ColorAdjustments>();
            colorAdj.name = "ColorAdjustments";
            colorAdj.postExposure.Override(0.42f);
            colorAdj.contrast.Override(16f);
            colorAdj.saturation.Override(-8f);
            colorAdj.colorFilter.Override(new Color(0.97f, 0.99f, 1.02f));
            AddSub(profile, colorAdj, path);

            // 4. Lift / Gamma / Gain (deep crisp shadows with subtle cool steel-blue tint, warm sodium highlights)
            var lgg = ScriptableObject.CreateInstance<LiftGammaGain>();
            lgg.name = "LiftGammaGain";
            lgg.lift.Override(new Vector4(0.95f, 0.99f, 1.05f, 0.002f));
            lgg.gamma.Override(new Vector4(1.00f, 1.00f, 1.01f, 0.0f));
            lgg.gain.Override(new Vector4(1.07f, 1.01f, 0.95f, 0.0f));
            AddSub(profile, lgg, path);

            // 5. Vignette
            var vig = ScriptableObject.CreateInstance<Vignette>();
            vig.name = "Vignette";
            vig.color.Override(new Color(0.01f, 0.015f, 0.025f));
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.50f);
            AddSub(profile, vig, path);

            // 6. Film Grain (organic gritty horror texture)
            var grain = ScriptableObject.CreateInstance<FilmGrain>();
            grain.name = "FilmGrain";
            grain.type.Override(FilmGrainLookup.Thin2);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.75f);
            AddSub(profile, grain, path);

            // 7. Subtle Chromatic Aberration
            var ca = ScriptableObject.CreateInstance<ChromaticAberration>();
            ca.name = "ChromaticAberration";
            ca.intensity.Override(0.068f);
            AddSub(profile, ca, path);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            // Verify Global_Volume points to it
            Volume vol = Object.FindFirstObjectByType<Volume>();
            if (vol != null)
            {
                vol.isGlobal = true;
                vol.priority = 10f;
                vol.sharedProfile = profile;
                EditorUtility.SetDirty(vol);
            }
        }

        private static void AddSub(VolumeProfile profile, VolumeComponent comp, string path)
        {
            comp.active = true;
            AssetDatabase.AddObjectToAsset(comp, path);
            profile.components.Add(comp);
        }

        // ------------------------------------------------------------------
        // 2. 3-Point Horror Lighting & Fog Separation
        // ------------------------------------------------------------------
        private static void RefineLightingAndFog()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.095f, 0.130f, 0.185f, 1f);
            RenderSettings.ambientIntensity = 0.56f;
            RenderSettings.skybox = null;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.022f, 0.034f, 0.052f, 1f);
            RenderSettings.fogDensity = 0.048f;

            // Tune room lights for crisp warm-amber vs cold-steel vs cyan/crimson accents
            TuneLight("Light_Hub_Center", new Color(0.72f, 0.82f, 0.95f), 19.0f, 18.0f);
            TuneLight("Light_PowerPanel_Amber", new Color(1.00f, 0.56f, 0.20f), 9.5f, 9.5f);
            TuneLight("Light_ExitAirlock_Green", new Color(0.14f, 0.96f, 0.48f), 15.0f, 11.5f);
            TuneLight("Light_WestCorridor_Door", new Color(0.95f, 0.58f, 0.24f), 9.5f, 10.5f);
            TuneLight("Light_Medbay_Main", new Color(0.58f, 0.78f, 0.92f), 18.0f, 16.0f);
            TuneLight("Light_NorthCorridor", new Color(1.00f, 0.62f, 0.24f), 10.5f, 11.0f);
            TuneLight("Light_Storage_Main", new Color(0.74f, 0.82f, 0.92f), 18.0f, 17.0f);
            TuneLight("Light_NWLoop_Corner", new Color(0.92f, 0.50f, 0.20f), 10.0f, 12.0f);
            TuneLight("Light_EastCorridor_Keycard", new Color(1.00f, 0.22f, 0.18f), 9.5f, 10.0f);
            TuneLight("Light_EastLab_Main", new Color(0.32f, 0.84f, 0.96f), 17.5f, 16.0f);
            TuneLight("Light_NELoop_Corner", new Color(0.92f, 0.50f, 0.20f), 10.0f, 12.0f);
            TuneLight("Light_CrowbarVent_Hint", new Color(1.00f, 0.58f, 0.22f), 5.0f, 6.2f);
        }

        private static void TuneLight(string name, Color color, float intensity, float range)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            Light l = go.GetComponent<Light>();
            if (l == null) return;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            EditorUtility.SetDirty(l);
        }

        // ------------------------------------------------------------------
        // 3. Soft Volumetric Light Shafts (Zero Colliders)
        // ------------------------------------------------------------------
        private static void BuildVolumetricLightShafts(Transform parent, ProceduralHeroAssets.AssetPack pack)
        {
            GameObject group = new GameObject("VolumetricShafts");
            group.layer = 0;
            group.transform.SetParent(parent, false);

            CreateShaft("Shaft_HubCenter", group.transform, pack.VolumetricCone, pack.ShaftCoolMat, new Vector3(0.0f, 3.24f, 0.0f), new Vector3(1.65f, 3.15f, 1.65f));
            CreateShaft("Shaft_NorthCorridor", group.transform, pack.VolumetricCone, pack.ShaftWarmMat, new Vector3(0.0f, 2.98f, 8.0f), new Vector3(1.15f, 2.90f, 1.15f));
            CreateShaft("Shaft_WestCorridor", group.transform, pack.VolumetricCone, pack.ShaftWarmMat, new Vector3(-7.8f, 2.98f, 0.0f), new Vector3(1.05f, 2.90f, 1.05f));
            CreateShaft("Shaft_MedbayMain", group.transform, pack.VolumetricCone, pack.ShaftCoolMat, new Vector3(-14.5f, 3.18f, 0.2f), new Vector3(1.60f, 3.10f, 1.60f));
            CreateShaft("Shaft_StorageMain", group.transform, pack.VolumetricCone, pack.ShaftCoolMat, new Vector3(0.0f, 3.18f, 14.5f), new Vector3(1.65f, 3.10f, 1.65f));
            CreateShaft("Shaft_EastLabMain", group.transform, pack.VolumetricCone, pack.ShaftCyanMat, new Vector3(14.5f, 3.18f, 0.0f), new Vector3(1.55f, 3.10f, 1.55f));
            CreateShaft("Shaft_ExitAirlock", group.transform, pack.VolumetricCone, pack.ShaftGreenMat, new Vector3(0.0f, 2.86f, -9.2f), new Vector3(1.30f, 2.80f, 1.30f));
        }

        private static void CreateShaft(string name, Transform parent, Mesh cone, Material mat, Vector3 pos, Vector3 scale)
        {
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = cone;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // ------------------------------------------------------------------
        // 4. Particles: Dust Motes, Steam Leaks & Electrical Spark Bursts
        // ------------------------------------------------------------------
        private static void BuildAtmosphereParticles(Transform parent, ProceduralHeroAssets.AssetPack pack)
        {
            GameObject group = new GameObject("Particles");
            group.layer = 0;
            group.transform.SetParent(parent, false);

            // Drifting dust motes in major rooms & corridors
            CreateDust("Dust_MainHub", group.transform, pack.DustMat, new Vector3(0f, 1.8f, 0f), new Vector3(10.5f, 2.8f, 10.5f), 55);
            CreateDust("Dust_NorthCorridor", group.transform, pack.DustMat, new Vector3(0f, 1.7f, 8.0f), new Vector3(2.4f, 2.6f, 4.0f), 20);
            CreateDust("Dust_WestMedbay", group.transform, pack.DustMat, new Vector3(-14.5f, 1.8f, 0f), new Vector3(7.6f, 2.8f, 8.4f), 40);
            CreateDust("Dust_NorthStorage", group.transform, pack.DustMat, new Vector3(0f, 1.8f, 14.5f), new Vector3(10.2f, 2.8f, 7.2f), 45);
            CreateDust("Dust_EastLab", group.transform, pack.DustMat, new Vector3(14.5f, 1.8f, 0f), new Vector3(7.6f, 2.8f, 8.4f), 42);

            // Pipe steam / coolant leaks
            CreateSteam("Steam_MedbayPipe", group.transform, pack.SteamMat, new Vector3(-16.2f, 3.02f, -1.2f), new Vector3(0f, -1f, 0.3f));
            CreateSteam("Steam_StoragePipe", group.transform, pack.SteamMat, new Vector3(-2.6f, 3.06f, 13.0f), new Vector3(0.2f, -1f, 0f));
            CreateSteam("Steam_EastLabPod", group.transform, pack.SteamMat, new Vector3(17.1f, 2.38f, -1.9f), new Vector3(-0.6f, -0.35f, 0.5f));

            // Electrical spark bursts linked to LightFlicker fixtures
            CreateSparks("Sparks_NorthCorridor", group.transform, pack.SparkMat, new Vector3(0.0f, 3.08f, 8.0f), "Light_NorthCorridor");
            CreateSparks("Sparks_HubCenter", group.transform, pack.SparkMat, new Vector3(0.25f, 3.30f, -0.15f), "Light_Hub_Center");
        }

        private static void CreateDust(string name, Transform parent, Material mat, Vector3 pos, Vector3 boxSize, int maxParticles)
        {
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.09f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.052f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.84f, 0.94f, 0.25f), new Color(1.0f, 0.84f, 0.62f, 0.22f));
            main.maxParticles = maxParticles;

            var emission = ps.emission;
            emission.rateOverTime = maxParticles / 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private static void CreateSteam(string name, Transform parent, Material mat, Vector3 pos, Vector3 dir)
        {
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
            main.startColor = new Color(0.72f, 0.80f, 0.88f, 0.16f);
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.rateOverTime = 9f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.05f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 2.2f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private static void CreateSparks(string name, Transform parent, Material mat, Vector3 pos, string targetLightName)
        {
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.90f, 0.60f, 1f), new Color(1f, 0.55f, 0.18f, 1f));
            main.gravityModifier = 1.65f;
            main.maxParticles = 40;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.08f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 3.2f;
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;

            SparkBurstController ctrl = go.AddComponent<SparkBurstController>();
            GameObject lightGo = GameObject.Find(targetLightName);
            if (lightGo != null)
            {
                LightFlicker lf = lightGo.GetComponent<LightFlicker>();
                if (lf != null)
                {
                    SerializedObject so = new SerializedObject(ctrl);
                    so.FindProperty("linkedLight").objectReferenceValue = lf;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        // ------------------------------------------------------------------
        // 5. Bake 4 Per-Room ReflectionProbes
        // ------------------------------------------------------------------
        private static void BuildAndBakeReflectionProbes(Transform parent)
        {
            GameObject group = new GameObject("ReflectionProbes");
            group.layer = 0;
            group.transform.SetParent(parent, false);

            CreateAndBakeProbe("Probe_MainHub", group.transform, new Vector3(0f, 1.65f, 0f), new Vector3(13f, 4.2f, 13f));
            CreateAndBakeProbe("Probe_WestMedbay", group.transform, new Vector3(-14.5f, 1.65f, 0f), new Vector3(10f, 4.2f, 11f));
            CreateAndBakeProbe("Probe_NorthStorage", group.transform, new Vector3(0f, 1.65f, 14.5f), new Vector3(13f, 4.2f, 10f));
            CreateAndBakeProbe("Probe_EastLab", group.transform, new Vector3(14.5f, 1.65f, 0f), new Vector3(10f, 4.2f, 11f));
        }

        private static void CreateAndBakeProbe(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            ReflectionProbe probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;
            probe.size = size;
            probe.boxProjection = true;
            probe.intensity = 1.40f;
            probe.hdr = true;
            probe.nearClipPlane = 0.2f;
            probe.farClipPlane = 24f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.03f, 0.045f, 0.07f, 1f);
            probe.cullingMask = ~(1 << 9); // Exclude Player_Rig so probe reflects room cleanly
            probe.RenderProbe();
            EditorUtility.SetDirty(probe);
        }

        // ------------------------------------------------------------------
        // 6. Upgrade Title_Panel Framing (Let the Wet Hub Scene Breathe!)
        // ------------------------------------------------------------------
        private static void UpgradeTitlePanelFraming(ProceduralHeroAssets.AssetPack pack)
        {
            GameObject tp = GameObject.Find("Title_Panel");
            if (tp == null) return;

            Image bg = tp.GetComponent<Image>();
            if (bg != null && pack.TitleScrimSprite != null)
            {
                bg.sprite = pack.TitleScrimSprite;
                bg.color = Color.white;
                bg.type = Image.Type.Simple;
                EditorUtility.SetDirty(bg);
            }

            Transform titleT = tp.transform.Find("Label_DEAD SIGNAL");
            if (titleT != null)
            {
                Text txt = titleT.GetComponent<Text>();
                if (txt != null)
                {
                    txt.text = "D E A D   S I G N A L";
                    txt.fontSize = 82;
                    txt.color = new Color(0.95f, 0.96f, 0.98f, 0.98f);
                    Shadow sh = titleT.GetComponent<Shadow>() ?? titleT.gameObject.AddComponent<Shadow>();
                    sh.effectColor = new Color(0f, 0f, 0f, 0.92f);
                    sh.effectDistance = new Vector2(3f, -4f);
                    RectTransform rt = titleT.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(1400f, 120f);
                    rt.anchoredPosition = new Vector2(0f, 225f);
                }
            }

            Transform subT = tp.transform.Find("Label_STATION KESTREL — SUB-LEVEL 4");
            if (subT != null)
            {
                Text txt = subT.GetComponent<Text>();
                if (txt != null)
                {
                    txt.color = new Color(0.92f, 0.60f, 0.26f, 0.96f);
                    txt.fontSize = 20;
                    Shadow sh = subT.GetComponent<Shadow>() ?? subT.gameObject.AddComponent<Shadow>();
                    sh.effectColor = new Color(0f, 0f, 0f, 0.92f);
                    sh.effectDistance = new Vector2(2f, -2f);
                    RectTransform rt = subT.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, 152f);
                }
            }

            StyleButton(tp.transform.Find("Btn_Play"), new Color(0.06f, 0.12f, 0.15f, 0.86f), new Color(0.28f, 0.78f, 0.80f, 0.78f), new Vector2(0f, -195f));
            StyleButton(tp.transform.Find("Btn_TitleQuit"), new Color(0.06f, 0.08f, 0.11f, 0.80f), new Color(0.42f, 0.48f, 0.54f, 0.48f), new Vector2(0f, -275f));
        }

        private static void StyleButton(Transform bt, Color bgColor, Color borderColor, Vector2 pos)
        {
            if (bt == null) return;
            Image img = bt.GetComponent<Image>();
            if (img != null) img.color = bgColor;
            Outline ol = bt.GetComponent<Outline>() ?? bt.gameObject.AddComponent<Outline>();
            ol.effectColor = borderColor;
            ol.effectDistance = new Vector2(1.5f, -1.5f);
            RectTransform rt = bt.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = pos;
        }
    }
}
