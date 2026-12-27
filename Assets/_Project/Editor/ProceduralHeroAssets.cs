using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Generates $0 procedural sculpted 3D meshes, crisp prop/UI/VFX PNG textures,
    /// and specialized URP materials for Dead Signal Phase 7C & 7D.
    /// </summary>
    public static class ProceduralHeroAssets
    {
        public const string ModelsDir = "Assets/_Project/Models/Generated";
        public const string TexturesDir = "Assets/_Project/Textures/Generated/UI_And_Props";
        public const string MatsDir = "Assets/_Project/Materials/Hero";

        public class AssetPack
        {
            // Meshes
            public Mesh RibArc;
            public Mesh Vertebra;
            public Mesh SkullCranium;
            public Mesh TaperedLimb;
            public Mesh ClawFinger;
            public Mesh TubeArc;
            public Mesh TubeArcShort;
            public Mesh CrowbarMesh;
            public Mesh VolumetricCone;

            // Materials
            public Material BioFlesh;
            public Material BioBone;
            public Material StalkerArmor;
            public Material StalkerDarkMetal;
            public Material OpticRed;
            public Material CoreEmber;
            public Material CrowbarRed;
            public Material ForgedSteel;
            public Material KeycardBody;
            public Material KeycardStripe;
            public Material BrassBronze;
            public Material WireGlass;
            public Material RubberCable;
            public Material ClipboardWood;
            public Material LorePaper;
            public Material PanelWarning;
            public Material PanelGauge;
            public Material ScreenEastAmber;
            public Material ScreenEastCyan;
            public Material ScreenMedbayEcg;
            public Material[] LockerNums = new Material[4];
            public Material DustMat;
            public Material SteamMat;
            public Material SparkMat;
            public Material ShaftCoolMat;
            public Material ShaftWarmMat;
            public Material ShaftCyanMat;
            public Material ShaftGreenMat;

            // Sprites
            public Sprite TitleScrimSprite;
        }

        public static AssetPack EnsureAllAssets()
        {
            EnsureDir(ModelsDir);
            EnsureDir(TexturesDir);
            EnsureDir(MatsDir);

            AssetPack p = new AssetPack();

            // 1. Procedural sculpted meshes
            p.RibArc = SaveOrReplaceMesh("Mesh_RibArc", BuildRibArcMesh());
            p.Vertebra = SaveOrReplaceMesh("Mesh_Vertebra", BuildVertebraMesh());
            p.SkullCranium = SaveOrReplaceMesh("Mesh_SkullCranium", BuildSkullCraniumMesh());
            p.TaperedLimb = SaveOrReplaceMesh("Mesh_TaperedLimb", BuildTaperedLimbMesh());
            p.ClawFinger = SaveOrReplaceMesh("Mesh_ClawFinger", BuildClawFingerMesh());
            p.TubeArc = SaveOrReplaceMesh("Mesh_TubeArc", BuildTubeArcMesh(0.36f, 0.24f, 0.015f, 16));
            p.TubeArcShort = SaveOrReplaceMesh("Mesh_TubeArcShort", BuildTubeArcMesh(0.22f, 0.14f, 0.012f, 12));
            p.CrowbarMesh = SaveOrReplaceMesh("Mesh_Crowbar", BuildCrowbarMesh());
            p.VolumetricCone = SaveOrReplaceMesh("Mesh_VolumetricCone", BuildVolumetricConeMesh(0.38f, 1.35f, 1.0f, 12));

            // 2. Procedural crisp PNG textures
            Texture2D tEastAmber = WriteTexture("tex_screen_eastlab_amber.png", GenOscilloscopeTex(256, 160, new Color(1.0f, 0.62f, 0.16f), 0.18f, 3.2f), true, false);
            Texture2D tEastCyan = WriteTexture("tex_screen_eastlab_cyan.png", GenOscilloscopeTex(256, 160, new Color(0.18f, 0.90f, 0.95f), 0.22f, 4.8f), true, false);
            Texture2D tMedEcg = WriteTexture("tex_screen_medbay_ecg.png", GenEcgTex(256, 160), true, false);
            Texture2D tPanelWarn = WriteTexture("tex_panel_warning.png", GenWarningPlateTex(256, 128), true, false);
            Texture2D tPanelGauge = WriteTexture("tex_panel_gauge.png", GenGaugeTex(128), true, false);
            Texture2D tLorePaper = WriteTexture("tex_lore_paper.png", GenLorePaperTex(256, 320), true, false);
            Texture2D tDust = WriteTexture("tex_vfx_dust.png", GenRadialSoftTex(64, 1.9f), true, false);
            Texture2D tSteam = WriteTexture("tex_vfx_steam.png", GenSteamPuffTex(128), true, false);
            Texture2D tSpark = WriteTexture("tex_vfx_spark.png", GenSparkTex(64, 16), true, false);
            Texture2D tShaft = WriteTexture("tex_volumetric_shaft.png", GenVolumetricShaftTex(128, 256), true, true);
            Texture2D tScrim = WriteTexture("tex_title_scrim.png", GenTitleScrimTex(512, 288), true, true);

            Texture2D[] tLockers = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                tLockers[i] = WriteTexture($"tex_locker_num_0{i + 1}.png", GenStencilNumberTex(128, 96, i + 1), true, true);
            }

            // Re-import title scrim as Sprite
            string scrimPath = $"{TexturesDir}/tex_title_scrim.png";
            TextureImporter scrimImp = AssetImporter.GetAtPath(scrimPath) as TextureImporter;
            if (scrimImp != null && scrimImp.textureType != TextureImporterType.Sprite)
            {
                scrimImp.textureType = TextureImporterType.Sprite;
                scrimImp.spriteImportMode = SpriteImportMode.Single;
                scrimImp.alphaIsTransparency = true;
                scrimImp.wrapMode = TextureWrapMode.Clamp;
                scrimImp.SaveAndReimport();
            }
            p.TitleScrimSprite = AssetDatabase.LoadAssetAtPath<Sprite>(scrimPath);

            // 3. Specialized URP Materials
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader pUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (pUnlit == null) pUnlit = unlit;

            Material rustedBase = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_RustedMetal.mat");
            Material bioBase = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Stalker_BioMetal.mat");

            // Wet charred bio-flesh glistening under flashlight (readable dark burgundy-charcoal, not crushed black)
            p.BioFlesh = CreateOrUpdateLit(lit, "Mat_Stalker_BioFlesh", new Color(0.16f, 0.095f, 0.085f, 1f), 0.36f, 0.78f);
            if (bioBase != null && bioBase.HasProperty("_BumpMap"))
            {
                p.BioFlesh.SetTexture("_BumpMap", bioBase.GetTexture("_BumpMap"));
                p.BioFlesh.SetFloat("_BumpScale", 1.45f);
                p.BioFlesh.EnableKeyword("_NORMALMAP");
                p.BioFlesh.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
            }
            EditorUtility.SetDirty(p.BioFlesh);

            // Calcified charred bone ribs/vertebrae/skull jaw
            p.BioBone = CreateOrUpdateLit(lit, "Mat_Stalker_BioBone", new Color(0.40f, 0.36f, 0.29f, 1f), 0.14f, 0.56f);
            if (bioBase != null && bioBase.HasProperty("_BumpMap"))
            {
                p.BioBone.SetTexture("_BumpMap", bioBase.GetTexture("_BumpMap"));
                p.BioBone.SetFloat("_BumpScale", 0.7f);
                p.BioBone.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(p.BioBone);

            // Asymmetric bolted rusted harness armor
            p.StalkerArmor = CreateOrUpdateLit(lit, "Mat_Stalker_Armor", new Color(0.30f, 0.17f, 0.12f, 1f), 0.78f, 0.48f);
            if (rustedBase != null && rustedBase.HasProperty("_BaseMap"))
            {
                p.StalkerArmor.SetTexture("_BaseMap", rustedBase.GetTexture("_BaseMap"));
                p.StalkerArmor.SetTexture("_BumpMap", rustedBase.GetTexture("_BumpMap"));
                p.StalkerArmor.SetFloat("_BumpScale", 1.2f);
                p.StalkerArmor.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(p.StalkerArmor);

            p.StalkerDarkMetal = CreateOrUpdateLit(lit, "Mat_Stalker_DarkSteel", new Color(0.11f, 0.115f, 0.13f, 1f), 0.85f, 0.58f);
            p.OpticRed = CreateOrUpdateEmissive(lit, "Mat_Stalker_OpticRed", new Color(1.0f, 0.10f, 0.06f, 1f), new Color(1.0f, 0.10f, 0.04f) * 5.8f);
            p.CoreEmber = CreateOrUpdateEmissive(lit, "Mat_Stalker_CoreEmber", new Color(0.65f, 0.09f, 0.03f, 1f), new Color(1.0f, 0.24f, 0.06f) * 2.1f);

            p.CrowbarRed = CreateOrUpdateLit(lit, "Mat_Hero_CrowbarRed", new Color(0.58f, 0.10f, 0.08f, 1f), 0.36f, 0.48f);
            p.ForgedSteel = CreateOrUpdateLit(lit, "Mat_Hero_ForgedSteel", new Color(0.28f, 0.30f, 0.33f, 1f), 0.86f, 0.50f);
            p.KeycardBody = CreateOrUpdateLit(lit, "Mat_Hero_KeycardBody", new Color(0.11f, 0.13f, 0.16f, 1f), 0.25f, 0.62f);
            p.KeycardStripe = CreateOrUpdateEmissive(lit, "Mat_Hero_KeycardStripe", new Color(0.15f, 0.82f, 0.86f, 1f), new Color(0.18f, 0.88f, 0.92f) * 2.1f);
            p.BrassBronze = CreateOrUpdateLit(lit, "Mat_Hero_Brass", new Color(0.52f, 0.38f, 0.18f, 1f), 0.88f, 0.56f);
            p.RubberCable = CreateOrUpdateLit(lit, "Mat_Hero_RubberCable", new Color(0.055f, 0.055f, 0.06f, 1f), 0.12f, 0.36f);
            p.ClipboardWood = CreateOrUpdateLit(lit, "Mat_Hero_Clipboard", new Color(0.24f, 0.17f, 0.11f, 1f), 0.02f, 0.22f);

            p.WireGlass = CreateOrUpdateTransparentLit(lit, "Mat_Hero_WireGlass", new Color(0.26f, 0.72f, 0.48f, 0.24f), 0.18f, 0.90f);

            p.LorePaper = CreateOrUpdateTexturedLit(lit, "Mat_Hero_LorePaper", tLorePaper, Color.white, 0f, 0.18f, Color.clear);
            p.PanelWarning = CreateOrUpdateTexturedLit(lit, "Mat_Hero_PanelWarning", tPanelWarn, Color.white, 0.25f, 0.42f, Color.clear);
            p.PanelGauge = CreateOrUpdateTexturedLit(lit, "Mat_Hero_PanelGauge", tPanelGauge, Color.white, 0.1f, 0.75f, new Color(0.25f, 0.20f, 0.10f) * 0.6f);

            p.ScreenEastAmber = CreateOrUpdateTexturedLit(lit, "Mat_Screen_EastAmber", tEastAmber, Color.white, 0.0f, 0.82f, new Color(1.0f, 0.65f, 0.22f) * 1.45f, tEastAmber);
            p.ScreenEastCyan = CreateOrUpdateTexturedLit(lit, "Mat_Screen_EastCyan", tEastCyan, Color.white, 0.0f, 0.82f, new Color(0.20f, 0.90f, 0.98f) * 1.45f, tEastCyan);
            p.ScreenMedbayEcg = CreateOrUpdateTexturedLit(lit, "Mat_Screen_MedbayEcg", tMedEcg, Color.white, 0.0f, 0.82f, new Color(0.22f, 0.95f, 0.62f) * 1.55f, tMedEcg);

            for (int i = 0; i < 4; i++)
            {
                p.LockerNums[i] = CreateOrUpdateTransparentUnlit(unlit, $"Mat_LockerNum_0{i + 1}", tLockers[i], new Color(0.84f, 0.86f, 0.78f, 0.92f));
            }

            // VFX Materials
            p.DustMat = CreateOrUpdateParticleMat(pUnlit, "Mat_VFX_Dust", tDust, new Color(0.75f, 0.82f, 0.90f, 0.26f), true);
            p.SteamMat = CreateOrUpdateParticleMat(pUnlit, "Mat_VFX_Steam", tSteam, new Color(0.68f, 0.76f, 0.82f, 0.16f), false);
            p.SparkMat = CreateOrUpdateParticleMat(pUnlit, "Mat_VFX_Spark", tSpark, new Color(1.0f, 0.78f, 0.35f, 1.0f), true);

            Shader shaftShader = Shader.Find("DeadSignal/VolumetricLightShaft") ?? unlit;
            p.ShaftCoolMat = CreateOrUpdateShaftMat(shaftShader, "Mat_Shaft_Cool", tShaft, new Color(0.58f, 0.76f, 0.96f, 0.055f));
            p.ShaftWarmMat = CreateOrUpdateShaftMat(shaftShader, "Mat_Shaft_Warm", tShaft, new Color(1.0f, 0.66f, 0.30f, 0.068f));
            p.ShaftCyanMat = CreateOrUpdateShaftMat(shaftShader, "Mat_Shaft_Cyan", tShaft, new Color(0.24f, 0.88f, 0.96f, 0.065f));
            p.ShaftGreenMat = CreateOrUpdateShaftMat(shaftShader, "Mat_Shaft_Green", tShaft, new Color(0.18f, 0.96f, 0.52f, 0.080f));

            AssetDatabase.SaveAssets();
            return p;
        }

        // ------------------------------------------------------------------
        // Procedural Sculpted Meshes
        // ------------------------------------------------------------------

        private static Mesh BuildRibArcMesh()
        {
            // Half-rib curving from back-center (0, 0, -0.07) outward to side (+0.19, -0.01, +0.02) and wrapping to front (+0.07, -0.02, +0.10)
            Vector3[] pts = new Vector3[11];
            float[] rads = new float[11];
            for (int i = 0; i < pts.Length; i++)
            {
                float t = i / (float)(pts.Length - 1);
                float ang = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.40f, t);
                float rx = 0.21f;
                float rz = 0.145f;
                pts[i] = new Vector3(Mathf.Cos(ang) * rx, -t * 0.032f, Mathf.Sin(ang) * rz);
                rads[i] = Mathf.Lerp(0.017f, 0.011f, Mathf.Abs(t - 0.35f));
            }
            return BuildLoftedTube(pts, rads, 8, true);
        }

        private static Mesh BuildVertebraMesh()
        {
            // Tapered spiny ridge pointing backward (-Z)
            Vector3[] pts =
            {
                new Vector3(0f, 0f, 0.03f),
                new Vector3(0f, 0.005f, -0.015f),
                new Vector3(0f, -0.015f, -0.075f)
            };
            float[] rads = { 0.032f, 0.022f, 0.008f };
            return BuildLoftedTube(pts, rads, 6, true);
        }

        private static Mesh BuildSkullCraniumMesh()
        {
            // Elongated eerie bio-mechanical skull/respirator cranium
            int rings = 12;
            int segs = 14;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                float sinP = Mathf.Sin(phi);
                float cosP = Mathf.Cos(phi);

                float y = cosP * 0.145f;
                // Narrower jaw on lower half, gaunt cheekbones, elongated cranium back
                float widthScale = v > 0.55f ? Mathf.Lerp(1.0f, 0.56f, (v - 0.55f) / 0.45f) : 1.0f;
                float depthBias = v < 0.48f ? -0.045f * (0.48f - v) * 2f : 0.03f * (v - 0.48f) * 2f;

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float theta = u * Mathf.PI * 2f;
                    float x = Mathf.Cos(theta) * sinP * 0.105f * widthScale;
                    float z = Mathf.Sin(theta) * sinP * 0.145f + depthBias;

                    // Slight recessed socket indentations at eyes
                    if (z > 0.05f && y > 0.0f && y < 0.06f && Mathf.Abs(x) > 0.02f && Mathf.Abs(x) < 0.078f)
                    {
                        z -= 0.025f;
                    }
                    // Ridge along crown center
                    if (Mathf.Abs(x) < 0.022f && y > 0.06f)
                    {
                        y += 0.015f;
                    }

                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = (r + 1) * stride + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            Mesh m = new Mesh { name = "Mesh_SkullCranium" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildTaperedLimbMesh()
        {
            // Vertical limb segment Y: -0.5 .. +0.5, thicker near joint/shoulder, gaunt pinched middle
            Vector3[] pts = new Vector3[9];
            float[] rads = { 0.042f, 0.036f, 0.028f, 0.030f, 0.039f, 0.035f, 0.031f, 0.044f, 0.052f };
            for (int i = 0; i < pts.Length; i++)
            {
                float t = i / (float)(pts.Length - 1);
                pts[i] = new Vector3(0f, Mathf.Lerp(-0.5f, 0.5f, t), Mathf.Sin(t * Mathf.PI) * 0.025f);
            }
            return BuildLoftedTube(pts, rads, 10, true);
        }

        private static Mesh BuildClawFingerMesh()
        {
            // Curved sharp claw extending downward-forward along -Y/+Z
            Vector3[] pts =
            {
                new Vector3(0f, 0.00f, 0.000f),
                new Vector3(0f, -0.045f, 0.012f),
                new Vector3(0f, -0.095f, 0.032f),
                new Vector3(0f, -0.145f, 0.038f),
                new Vector3(0f, -0.185f, 0.022f)
            };
            float[] rads = { 0.013f, 0.010f, 0.0075f, 0.0045f, 0.0012f };
            return BuildLoftedTube(pts, rads, 6, true);
        }

        private static Mesh BuildTubeArcMesh(float dropY, float bulgeZ, float radius, int steps)
        {
            Vector3[] pts = new Vector3[steps];
            float[] rads = new float[steps];
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)(steps - 1);
                float x = Mathf.Sin(t * Mathf.PI) * bulgeZ * 0.35f;
                float y = -t * dropY - Mathf.Sin(t * Mathf.PI) * dropY * 0.25f;
                float z = -Mathf.Sin(t * Mathf.PI) * bulgeZ;
                pts[i] = new Vector3(x, y, z);
                rads[i] = radius;
            }
            return BuildLoftedTube(pts, rads, 8, true);
        }

        private static Mesh BuildCrowbarMesh()
        {
            // Iconic forged crowbar ~0.72 m long lying along +X with curved claw hook at +X end and chisel tip at -X end
            List<Vector3> pts = new List<Vector3>
            {
                new Vector3(-0.36f, 0.005f, 0.0f),
                new Vector3(-0.28f, 0.000f, 0.0f),
                new Vector3(-0.12f, 0.000f, 0.0f),
                new Vector3(0.08f,  0.000f, 0.0f),
                new Vector3(0.24f,  0.002f, 0.0f),
                new Vector3(0.31f,  0.020f, 0.0f),
                new Vector3(0.345f, 0.065f, 0.0f),
                new Vector3(0.325f, 0.115f, 0.0f),
                new Vector3(0.285f, 0.145f, 0.0f)
            };
            float[] rads = { 0.011f, 0.015f, 0.016f, 0.016f, 0.016f, 0.015f, 0.014f, 0.011f, 0.006f };
            return BuildLoftedTube(pts.ToArray(), rads, 6, true);
        }

        private static Mesh BuildVolumetricConeMesh(float topRadius, float bottomRadius, float height, int segs)
        {
            // 3 crossed soft Gaussian-bell trapezoid beam cards rotated 0, 60, 120 deg!
            // Zero normals, zero seams, zero Fresnel banding, silky volumetric glow from every angle.
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float[] angles = { 0f, 60f, 120f };
            int idx = 0;
            foreach (float deg in angles)
            {
                float rad = deg * Mathf.Deg2Rad;
                Vector3 right = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                verts.Add(-right * topRadius);
                verts.Add( right * topRadius);
                verts.Add(-right * bottomRadius + Vector3.down * height);
                verts.Add( right * bottomRadius + Vector3.down * height);

                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));

                tris.Add(idx + 0); tris.Add(idx + 2); tris.Add(idx + 1);
                tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
                idx += 4;
            }

            Mesh m = new Mesh { name = "Mesh_VolumetricCone" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildLoftedTube(Vector3[] pts, float[] rads, int segs, bool capEnds)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            Vector3 prevUp = Vector3.up;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 fwd;
                if (i == 0) fwd = (pts[1] - pts[0]).normalized;
                else if (i == pts.Length - 1) fwd = (pts[i] - pts[i - 1]).normalized;
                else fwd = (pts[i + 1] - pts[i - 1]).normalized;
                if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.up;

                if (Mathf.Abs(Vector3.Dot(fwd, prevUp)) > 0.92f) prevUp = Vector3.right;
                Vector3 right = Vector3.Cross(prevUp, fwd).normalized;
                Vector3 up = Vector3.Cross(fwd, right).normalized;
                prevUp = up;

                float v = i / (float)(pts.Length - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    Vector3 offset = (Mathf.Cos(ang) * right + Mathf.Sin(ang) * up) * rads[i];
                    verts.Add(pts[i] + offset);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = segs + 1;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = i * stride + s;
                    int b = a + 1;
                    int c = (i + 1) * stride + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            if (capEnds)
            {
                int startCenter = verts.Count;
                verts.Add(pts[0]); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int s = 0; s < segs; s++)
                {
                    tris.Add(startCenter); tris.Add(s + 1); tris.Add(s);
                }
                int lastRing = (pts.Length - 1) * stride;
                int endCenter = verts.Count;
                verts.Add(pts[pts.Length - 1]); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int s = 0; s < segs; s++)
                {
                    tris.Add(endCenter); tris.Add(lastRing + s); tris.Add(lastRing + s + 1);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------
        // Procedural Crisp PNG Textures
        // ------------------------------------------------------------------

        private static Texture2D GenOscilloscopeTex(int w, int h, Color traceColor, float freqA, float freqB)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color bg = new Color(0.025f, 0.038f, 0.045f, 1f);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                float scan = (y % 4 == 0) ? 0.78f : 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    Color c = bg;
                    // Grid
                    if (x % 32 == 0 || y % 32 == 0) c += traceColor * 0.14f;
                    // Border
                    if (x < 4 || x >= w - 4 || y < 4 || y >= h - 4) c = traceColor * 0.55f;
                    // Status header bar blocks
                    if (ny > 0.80f && ny < 0.90f && nx > 0.06f && nx < 0.62f && (x / 12) % 2 == 0) c = traceColor * 0.72f;
                    if (ny > 0.80f && ny < 0.90f && nx > 0.74f && nx < 0.94f) c = new Color(0.95f, 0.22f, 0.14f);
                    // Side telemetry bars
                    if (nx > 0.06f && nx < 0.22f && ny > 0.14f && ny < 0.70f && (y % 14) < 8)
                    {
                        float barLen = 0.06f + 0.14f * Mathf.Abs(Mathf.Sin((y / 14) * 1.9f + freqB));
                        if (nx < barLen) c = traceColor * 0.75f;
                    }
                    // Main waveform
                    if (nx > 0.26f && nx < 0.94f)
                    {
                        float wt = (nx - 0.26f) / 0.68f;
                        float waveY = 0.44f + Mathf.Sin(wt * Mathf.PI * 2f * freqB) * (0.12f + 0.10f * Mathf.Sin(wt * Mathf.PI * 3f)) * Mathf.Sin(wt * Mathf.PI);
                        float d = Mathf.Abs(ny - waveY);
                        if (d < 0.025f) c += traceColor * Mathf.Lerp(1.1f, 0f, d / 0.025f);
                        float waveY2 = 0.44f + Mathf.Cos(wt * Mathf.PI * 2f * (freqB * 0.5f + freqA * 8f)) * 0.06f;
                        float d2 = Mathf.Abs(ny - waveY2);
                        if (d2 < 0.014f) c += traceColor * 0.45f * (1f - d2 / 0.014f);
                    }
                    c *= scan;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenEcgTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color bg = new Color(0.02f, 0.04f, 0.035f, 1f);
            Color ecg = new Color(0.22f, 0.96f, 0.58f, 1f);
            Color warn = new Color(0.96f, 0.25f, 0.16f, 1f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                float scan = (y % 3 == 0) ? 0.80f : 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    Color c = bg;
                    if (x % 24 == 0 || y % 24 == 0) c += ecg * 0.09f;
                    if (x < 4 || x >= w - 4 || y < 4 || y >= h - 4) c = ecg * 0.48f;

                    float phase = (nx * 2.5f) % 1f;
                    float targetY = 0.45f;
                    if (phase > 0.40f && phase < 0.44f) targetY = 0.52f;
                    else if (phase >= 0.44f && phase < 0.47f) targetY = 0.36f;
                    else if (phase >= 0.47f && phase < 0.51f) targetY = 0.82f;
                    else if (phase >= 0.51f && phase < 0.55f) targetY = 0.22f;
                    else if (phase >= 0.55f && phase < 0.60f) targetY = 0.56f;

                    float d = Mathf.Abs(ny - targetY);
                    if (d < 0.024f) c += ecg * (1f - d / 0.024f) * 1.15f;

                    // Bottom red vitals bar
                    if (ny > 0.09f && ny < 0.16f && nx > 0.06f && nx < 0.45f) c = warn * 0.90f;
                    if (ny > 0.82f && ny < 0.90f && nx > 0.72f && nx < 0.93f) c = ecg * 0.85f;
                    c *= scan;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenWarningPlateTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color amber = new Color(0.84f, 0.58f, 0.12f, 1f);
            Color dark = new Color(0.09f, 0.09f, 0.10f, 1f);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    float grime = Mathf.PerlinNoise(nx * 14f, ny * 10f);
                    Color c = dark;
                    // Hazard top/bottom stripes
                    if (ny < 0.22f || ny > 0.78f)
                    {
                        bool stripe = ((x + y) / 16) % 2 == 0;
                        c = stripe ? amber : dark;
                    }
                    else if (x > 10 && x < w - 10)
                    {
                        // Fake crisp warning text bars
                        if (ny > 0.54f && ny < 0.66f && nx > 0.18f && nx < 0.82f && (x / 10) % 3 != 0) c = amber * 0.92f;
                        if (ny > 0.34f && ny < 0.44f && nx > 0.12f && nx < 0.88f && (x / 8) % 2 == 0) c = new Color(0.76f, 0.76f, 0.72f);
                    }
                    c *= Mathf.Lerp(0.55f, 1.0f, grime);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenGaugeTex(int sz)
        {
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Vector2 ctr = new Vector2(sz * 0.5f, sz * 0.5f);
            float rad = sz * 0.46f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    Vector2 d = new Vector2(x, y) - ctr;
                    float dist = d.magnitude;
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    Color c = new Color(0.08f, 0.08f, 0.09f, 1f);
                    if (dist < rad)
                    {
                        c = new Color(0.76f, 0.73f, 0.64f, 1f) * Mathf.Lerp(0.65f, 1.0f, 1f - dist / rad * 0.3f);
                        // Red danger zone arc
                        if (dist > rad * 0.72f && dist < rad * 0.86f && ang > -30f && ang < 45f)
                            c = new Color(0.78f, 0.14f, 0.10f, 1f);
                        // Tick marks
                        if (dist > rad * 0.76f && dist < rad * 0.90f && Mathf.Abs(Mathf.Repeat(ang + 180f, 30f) - 15f) > 12f)
                            c = Color.black;
                        // Needle pointing into red zone
                        Vector2 nDir = new Vector2(Mathf.Cos(28f * Mathf.Deg2Rad), Mathf.Sin(28f * Mathf.Deg2Rad));
                        float proj = Vector2.Dot(d, nDir);
                        float perp = Mathf.Abs(d.x * (-nDir.y) + d.y * nDir.x);
                        if (proj > -6f && proj < rad * 0.78f && perp < 2.2f) c = new Color(0.75f, 0.08f, 0.06f, 1f);
                        if (dist < 6f) c = new Color(0.15f, 0.15f, 0.16f, 1f);
                    }
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenLorePaperTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    float n = Mathf.PerlinNoise(nx * 9f, ny * 11f);
                    Color c = Color.Lerp(new Color(0.68f, 0.64f, 0.54f), new Color(0.84f, 0.80f, 0.70f), n);
                    float edge = Mathf.Min(Mathf.Min(nx, 1f - nx), Mathf.Min(ny, 1f - ny));
                    if (edge < 0.08f) c *= Mathf.Lerp(0.62f, 1f, edge / 0.08f);
                    // Header band
                    if (ny > 0.84f && ny < 0.90f && nx > 0.12f && nx < 0.68f) c = new Color(0.20f, 0.16f, 0.14f);
                    // Text rows
                    if (ny > 0.18f && ny < 0.78f && (y % 20) > 12 && nx > 0.12f && nx < 0.86f)
                    {
                        float gap = Mathf.PerlinNoise(nx * 24f, (y / 20) * 3.7f);
                        if (gap > 0.28f) c = new Color(0.24f, 0.23f, 0.21f);
                    }
                    // Redacted block
                    if (ny > 0.36f && ny < 0.42f && nx > 0.35f && nx < 0.76f) c = new Color(0.08f, 0.08f, 0.09f);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenStencilNumberTex(int w, int h, int number)
        {
            // Minimalist crisp 7-segment stencil rendering for "01" .. "04"
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int i = 0; i < w * h; i++) tex.SetPixel(i % w, i / w, Color.clear);

            DrawStencilDigit(tex, 18, 16, 36, 64, 0);
            DrawStencilDigit(tex, 72, 16, 36, 64, number);

            // Weathering chips
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = tex.GetPixel(x, y);
                    if (c.a > 0.1f && Mathf.PerlinNoise(x * 0.24f + number * 7f, y * 0.24f) < 0.22f)
                    {
                        c.a *= 0.2f;
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static void DrawStencilDigit(Texture2D tex, int ox, int oy, int dw, int dh, int digit)
        {
            // Segments: a(top), b(tr), c(br), d(bot), e(bl), f(tl), g(mid)
            bool[] seg = digit switch
            {
                0 => new[] { true, true, true, true, true, true, false },
                1 => new[] { false, true, true, false, false, false, false },
                2 => new[] { true, true, false, true, true, false, true },
                3 => new[] { true, true, true, true, false, false, true },
                4 => new[] { false, true, true, false, false, true, true },
                _ => new[] { true, true, true, true, true, true, false }
            };
            int t = 8;
            int half = dh / 2;
            Color ink = new Color(0.88f, 0.90f, 0.84f, 0.95f);
            if (seg[0]) FillRect(tex, ox + 2, oy + dh - t, dw - 4, t, ink);
            if (seg[1]) FillRect(tex, ox + dw - t, oy + half + 2, t, half - 4, ink);
            if (seg[2]) FillRect(tex, ox + dw - t, oy + 2, t, half - 4, ink);
            if (seg[3]) FillRect(tex, ox + 2, oy, dw - 4, t, ink);
            if (seg[4]) FillRect(tex, ox, oy + 2, t, half - 4, ink);
            if (seg[5]) FillRect(tex, ox, oy + half + 2, t, half - 4, ink);
            if (seg[6]) FillRect(tex, ox + 2, oy + half - t / 2, dw - 4, t, ink);
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int rw, int rh, Color col)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(tex.height, y0 + rh); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(tex.width, x0 + rw); x++)
                    tex.SetPixel(x, y, col);
        }

        private static Texture2D GenRadialSoftTex(int sz, float falloff)
        {
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half);
                    float a = Mathf.Pow(1f - d, falloff);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenSteamPuffTex(int sz)
        {
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = x / (float)sz;
                    float ny = y / (float)sz;
                    float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half);
                    float fbm = Mathf.PerlinNoise(nx * 5f, ny * 5f) * 0.65f + Mathf.PerlinNoise(nx * 11f + 3f, ny * 11f + 7f) * 0.35f;
                    float a = Mathf.Pow(1f - d, 1.8f) * Mathf.Clamp01(fbm * 1.25f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenSparkTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - dx), 1.4f) * Mathf.Pow(Mathf.Clamp01(1f - dy), 2.0f);
                    tex.SetPixel(x, y, new Color(1f, 0.92f, 0.72f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenVolumetricShaftTex(int w, int h)
        {
            // Pure smooth 2D Gaussian horizontal bell curve x vertical exponential fade (EXACT 0 at edges!)
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float botFade = Mathf.Pow(v, 1.55f);
                float tt = Mathf.Clamp01((1.0f - v) / 0.22f);
                float topFade = tt * tt * (3.0f - 2.0f * tt);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float dx = (u - 0.5f) * 2.0f; // -1 .. +1
                    float et = Mathf.Clamp01((1.0f - Mathf.Abs(dx)) / 0.35f);
                    float edgeWindow = et * et * (3.0f - 2.0f * et);
                    float gauss = Mathf.Exp(-dx * dx * 4.5f) * edgeWindow;
                    float a = Mathf.Clamp01(gauss * botFade * topFade);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenTitleScrimTex(int w, int h)
        {
            // Cinematic dark edge vignette + gentle top/bottom letterbox fade so center Hub & STORAGE doorway shine through!
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float dx = (nx - 0.5f) * 2f;
                    float dy = (ny - 0.52f) * 2f;
                    float radial = Mathf.Clamp01(Mathf.Sqrt(dx * dx * 0.85f + dy * dy * 1.15f));
                    float alpha = Mathf.Lerp(0.18f, 0.88f, Mathf.Pow(radial, 1.45f));
                    // Subtle darker band directly beneath title/buttons for crisp readability
                    float midBand = Mathf.Exp(-Mathf.Pow((ny - 0.54f) / 0.28f, 2f)) * Mathf.Exp(-Mathf.Pow((nx - 0.5f) / 0.36f, 2f));
                    alpha = Mathf.Clamp01(alpha + midBand * 0.24f);
                    tex.SetPixel(x, y, new Color(0.02f, 0.03f, 0.045f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------------------
        // IO & Material Helpers
        // ------------------------------------------------------------------

        private static void EnsureDir(string assetDir)
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetDir);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        private static Mesh SaveOrReplaceMesh(string name, Mesh mesh)
        {
            string path = $"{ModelsDir}/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Texture2D WriteTexture(string filename, Texture2D tex, bool sRgb, bool alphaTransparent)
        {
            string path = $"{TexturesDir}/{filename}";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = sRgb;
                imp.alphaIsTransparency = alphaTransparent;
                imp.wrapMode = alphaTransparent ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material CreateOrUpdateLit(Shader lit, string name, Color col, float met, float sm)
        {
            string path = $"{MatsDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            else m.shader = lit;
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Smoothness", sm);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateEmissive(Shader lit, string name, Color col, Color emission)
        {
            Material m = CreateOrUpdateLit(lit, name, col, 0.0f, 0.55f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateTexturedLit(Shader lit, string name, Texture2D tex, Color col, float met, float sm, Color emissive, Texture2D emTex = null)
        {
            Material m = CreateOrUpdateLit(lit, name, col, met, sm);
            m.SetTexture("_BaseMap", tex);
            if (emissive.maxColorComponent > 0.01f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissive);
                if (emTex != null) m.SetTexture("_EmissionMap", emTex);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateTransparentLit(Shader lit, string name, Color col, float met, float sm)
        {
            Material m = CreateOrUpdateLit(lit, name, col, met, sm);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateTransparentUnlit(Shader unlit, string name, Texture2D tex, Color col)
        {
            string path = $"{MatsDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(unlit); AssetDatabase.CreateAsset(m, path); }
            else m.shader = unlit;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateParticleMat(Shader pUnlit, string name, Texture2D tex, Color tint, bool additive)
        {
            string path = $"{MatsDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(pUnlit); AssetDatabase.CreateAsset(m, path); }
            else m.shader = pUnlit;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive) m.EnableKeyword("_ALPHABLEND_ON");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateShaftMat(Shader shaftShader, string name, Texture2D tex, Color tint)
        {
            string path = $"{MatsDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shaftShader); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shaftShader;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_FresnelPower")) m.SetFloat("_FresnelPower", 3.6f);
            if (m.HasProperty("_VerticalFade")) m.SetFloat("_VerticalFade", 1.85f);
            if (m.HasProperty("_TopFade")) m.SetFloat("_TopFade", 0.18f);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
