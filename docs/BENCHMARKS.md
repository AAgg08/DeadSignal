# Dead Signal v2.0 — Measured Performance & Automated QA Benchmarks

All figures below were measured **directly in live Unity `6000.0.85f2` Editor Play Mode** (`DeadSignal_Main.unity`, `1920×1080` Game View target, URP Forward+ / SSAO / HDR ReflectionProbes / 4 custom HLSL shaders) on **Apple M4** (`Metal`), using `P18SoakFull.Run()` (`71` automated checks + `180`-frame sampling window).

## 1. Automated Verification Summary
- **Result:** **`71 / 71 PASS`** (`0` failures, `0` console script errors, `0` missing scripts)
- **Scene Hygiene:** `0` active colliders on decorative roots (`Level_Dressing`, `Level_Phase10_Props`, `Level_Phase13_Story`, `Level_Phase9_HeroProps`, `Level_Atmosphere`), `0` decorative objects on Layer `8` (`Environment`), `17/17` interactables on Layer `11` (`Interactable`).
- **Audio & Camera Invariants:** `1` active `AudioListener`, `1` enabled runtime `Camera` (`PlayerCamera`), `2` manually-rendered `9 Hz` CRT CCTV feeds (`320×180`, no `AudioListener`, no HDR/MSAA), `InputSystemUIInputModule` only.
- **NavMesh & Stealth Geometry:** `10/10` Accessible patrol waypoints `PathComplete`, `6/6` East Lab waypoints valid on NavMesh, `CrowbarVent` excluded (`NotWalkable`), overhead `SphereCast` blocks uncrouch inside vent.
- **AI & Gameplay Systems:** Difficulty preset ordering (`STORY 1.70 < STANDARD 2.20 < NIGHTMARE 2.60 m/s`, cooldowns `42 > 28 > 16 s`), wall-occluded LPF active (`946 Hz` sampled), `FacilityShiftController` (`0→1→2→3→reset`), `Dead Air` silence beat, `12`-angle intercept NaN-free, `LockerCheck` queuing, `4/4` footstep surfaces & banks, `7/7` blueprint sectors, `Forearm_R` skeletal deformation verified (`Chase_Sprint` delta `0.134 m`, `Caught_Lunge` delta `0.241 m`).

## 2. Live Frame-Time & GC Metrics (180-Frame Editor Play Mode Window)

| Metric | Measured Value | Target / Budget |
| :--- | :---: | :---: |
| GPU / Engine | **Apple M4 (`Unity 6000.0.85f2`)** | Metal / URP |
| Average Frame Time | **`2.45 ms`** (`408.8 FPS` unthrottled) | `< 16.67 ms` (`60 FPS`) |
| Median (`p50`) | **`2.22 ms`** | `< 12 ms` |
| `p95` Frame Time | **`4.18 ms`** | `< 16.67 ms` |
| `p99` Frame Time | **`5.70 ms`** | `< 20 ms` |
| Managed GC Delta (180 frames) | **`0.27 MB`** (`~1.5 KB/frame`) | `< 25 MB` |
| Active Lights / Shadow-Casting Lights | **`26` / `3`** (`11.5%` shadow ratio) | `≤ 4` shadow lights |
| Rendered Triangles (`UnityStats.triangles`) | **`631,344`** | Frustum-culled & GPU-instanced |
| Rendered Vertices (`UnityStats.vertices`) | **`508,690`** | — |
| Batches / Draw Calls / SetPass Calls | **`495` / `526` / `47`** | Low shader switches |
| `Subject-04` Skinned Mesh (`16` bones) | **`36,000` tris** | Decimated from `800k` |
| Total Edit-Mode Scene `MeshFilter` Tris | **`1,420,939`** | `51` CC0 Poly Haven props |

> **Honesty Note:** Frame times reflect **Apple M4 Editor Play Mode** (unthrottled `vsync` off, excluding macOS window compositor Overhead). Standalone Universal build performance will vary by display resolution, `Quality` preset (`LOW 0.78×`, `BALANCED 0.92×`, `HIGH 1.0×`), and GPU tier.
