# DEAD SIGNAL v2.0 — Director's Cut Marathon Log

**Start Time:** 2026-12-27 13:27 CST  
**Baseline:** `v1.1-capcom-portfolio` (`6b52525` on `origin/main`)  
**Budget:** `$0.00` strict (CC0 / Apache-2.0 / MIT / BSD / SIL OFL / local Blender 5.3.1, FFmpeg, Kokoro-ONNX v1.0)

| Phase | Goal | Commit | Tag | Status | Notes / Fallbacks |
| :---: | :--- | :---: | :---: | :---: | :--- |
| 12 | Psychological Dread, Dead Air, Wrongness & Audio Occlusion | `c4b1529` | `phase-12` | done | `deadAir=True`, `shift=0->1->2->3->0`, `occHz` LPF active |
| 13 | Environmental Storytelling, Live CCTV Feeds & Verticality | `3ca9a02` | `phase-13` | done | `placed=14`, `cctv=2`, `fans=4`, `cols=0`, `floating=0`, `static 0.39->0.62`, `listeners=1` |
| 14 | FP Viewmodel, Blender Creature Animations & CaughtSequence | `726fce8` | `phase-14` | done | `states=7/7`, `vmActive=True`, Blender `FP_FlashlightViewmodel.fbx` + `Subject04_Animated.fbx` (`170` curves/clip), `1.8s` strobe CaughtSequence, `[R]` restart |
| 15 | Voiced PA/Barks, Surface Footsteps & 5-Stem Adaptive Mixer | `8f358bc` | `phase-15` | done | `steps=12/12`, `stems=5/5`, `pa=4/4`, `barks=4/4`, `subtitle=True`, `surf=(WetConcrete,SteelGrate,LabTile,VentDuct)`, `listeners=1`, `0` runtime errors/warnings |
| 16 | In-Engine Cutscenes, Blueprint Map, RE Rank & Settings UI | `3805c35` | `phase-16` | done | `bp=True`, `settingsOpen=True`, `qSaved=1`, `introActive=True` (no pillar block, 3-point Hub glide), `endingActive=True`, `rank=S+` |
| 17 | Custom URP HLSL Shaders, Lighting & GPU Instancing | `2e37330` | `phase-17` | done | 3 Metal-safe URP HLSL shaders (`WetFloorRipples`, `ContainmentGlass`, `HorrorStaticVignette`), `ripples=6`, `glass=1`, `instanced=108`, `Settings_Card alpha=1.0`, idle vignette tint removed |
| 18 | AI Stress-Test, Soak Test & Performance Profiling | `4bcd3f1` | `phase-18` | done | **`71/71 PASS`**, `avgMs=2.45` (`p95=4.18`, `p99=5.70`), `gcMB=0.27`, `statsTris=631,344`, `setPass=47`, `shadowLights=3/26`, `Forearm_R` delta `0.134/0.241 m` |
| 19 | 16-Shot `1920×1080` Pixel Audit & Critique Loop | `75ba33e` | `phase-19` | done | `16` JPEGs (`0.52 MB` total, blowout `≤ 0.44%`), 2 critique-and-fix passes (`HorrorStaticVignette` edge-only, `chaseVignette` radial sprite, `Settings_Card` opaque `1.0`, East Lab double-scare fixed, `Subtitle_Banner` cleared on `Won`) |
| 20 | Automated Showcase Video/GIF, Architecture Docs & `v2.0` Release | committing | `v2.0-capcom-director-cut` | done | `DeadSignal.app` (`310.5 MB`, Universal `x86_64+arm64`), zip `164 MB` (`unzip -t OK`, SHA-256 `5671fd04…`), trailer `4.7 MB` (SHA-256 `e5a66e40…`), preview GIF `3.21 MB`, `ARCHITECTURE.md`, `ENGINEERING_HIGHLIGHTS.md`, `README.md`, `DEAD_SIGNAL_MEMORY.md` |

---
## Phase Notes

| 21 | Technical Debt Hygiene: 0 Unweighted Verts, 4096 Shadow Atlas & Zero-GC Audit | committing | `phase-21` | done | `Subject04_Body` `48->0` unweighted verts + 7 clean NLA clips (`Forearm_R` `0.123/0.256 m`), `PC_RPAsset` `4096²` shadow atlas, pooled 3D audio + cached Animator hashes + `_waypointWeights` buffer, `avgMs=2.30` (`p95=3.62`), `gcMB=0.20` (`-26%`), `71/71 PASS`, `WEIGHT_OR_ATLAS_WARNS=[]` |
