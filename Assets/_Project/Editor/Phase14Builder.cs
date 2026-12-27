using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using DeadSignal.AI;
using DeadSignal.Player;

namespace DeadSignal.EditorTools
{
    /// <summary>
    /// Phase 14 Builder:
    /// - Imports FP_FlashlightViewmodel.fbx, mounts under PlayerCamera (nearClip=0.03m), wires ViewmodelController
    /// - Imports Subject04_Animated.fbx with all 7 skeletal clips, builds Subject04_Animator.controller
    /// - Upgrades Stalker_AI scene instance & prefab keeping 2K wet necrotic PBR, sunken optics, chest ember, rim light
    /// </summary>
    public static class Phase14Builder
    {
        private const string VmFbx = "Assets/_Project/Imports/Viewmodel/FP_FlashlightViewmodel.fbx";
        private const string S04AnimFbx = "Assets/_Project/Imports/Subject04_Hero/Subject04_Animated.fbx";
        private const string MatDir = "Assets/_Project/Materials/Phase14";
        private const string AnimDir = "Assets/_Project/Animations";

        [MenuItem("DeadSignal/Phase 14 - Viewmodel & Subject-04 Animations")]
        public static string BuildAll()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(AnimDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string vmLog = BuildViewmodel();
            string animLog = BuildSubject04AnimatorAndRig();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            return $"PHASE14_OK vm=[{vmLog}] anim=[{animLog}]";
        }

        private static string BuildViewmodel()
        {
            ModelImporter imp = AssetImporter.GetAtPath(VmFbx) as ModelImporter;
            if (imp != null)
            {
                imp.importCameras = false;
                imp.importLights = false;
                imp.animationType = ModelImporterAnimationType.None;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
            GameObject vmAsset = AssetDatabase.LoadAssetAtPath<GameObject>(VmFbx);
            if (vmAsset == null) return "MISSING_FBX";

            GameObject player = GameObject.Find("Player_Rig");
            Camera cam = player != null ? player.GetComponentInChildren<Camera>(true) : Camera.main;
            if (cam == null) return "NO_CAM";
            cam.nearClipPlane = 0.03f;

            Transform old = cam.transform.Find("Viewmodel_FlashlightRig");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject rig = new GameObject("Viewmodel_FlashlightRig");
            rig.transform.SetParent(cam.transform, false);
            rig.layer = 9;

            GameObject inst = Object.Instantiate(vmAsset, rig.transform);
            inst.name = "FP_Flashlight_Mesh";
            inst.transform.localPosition = Vector3.zero;
            // Blender +Y forward exported -Z forward -> flip 180Y so lens points down +Z camera aim
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            inst.transform.localScale = Vector3.one;

            Material mBody = MakeLitMat("Mat_VM_Body", new Color(0.11f, 0.12f, 0.14f), 0.85f, 0.48f);
            Material mGrip = MakeLitMat("Mat_VM_Grip", new Color(0.05f, 0.05f, 0.06f), 0.25f, 0.22f);
            Material mBezel = MakeLitMat("Mat_VM_Bezel", new Color(0.28f, 0.30f, 0.33f), 0.92f, 0.62f);
            Material mGlove = MakeLitMat("Mat_VM_Glove", new Color(0.07f, 0.08f, 0.09f), 0.15f, 0.34f);
            Material mSleeve = MakeLitMat("Mat_VM_Sleeve", new Color(0.11f, 0.14f, 0.17f), 0.05f, 0.18f);
            Material mSwitch = MakeLitMat("Mat_VM_Switch", new Color(0.62f, 0.14f, 0.10f), 0.20f, 0.45f);
            Material mLens = MakeLitMat("Mat_VM_Lens", new Color(1.0f, 0.92f, 0.72f), 0.0f, 0.95f, emissive: new Color(1.0f, 0.92f, 0.72f) * 3.4f);

            Renderer lensRend = null;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 9;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                Material pick = mBody;
                if (n.Contains("Rib")) pick = mGrip;
                else if (n.Contains("Bezel") || n.Contains("TailCap")) pick = mBezel;
                else if (n.Contains("Lens")) { pick = mLens; lensRend = r; }
                else if (n.Contains("Switch")) pick = mSwitch;
                else if (n.Contains("Sleeve")) pick = mSleeve;
                else if (n.Contains("Hand") || n.Contains("Finger") || n.Contains("Thumb") || n.Contains("Wrist")) pick = mGlove;
                r.sharedMaterial = pick;
                r.shadowCastingMode = ShadowCastingMode.Off; // avoids self-shadow artifacts on camera face
                r.receiveShadows = true;
            }

            // Ensure lens points +Z away from camera
            Vector3 lensCheck = lensRend != null ? cam.transform.InverseTransformPoint(lensRend.bounds.center) : Vector3.zero;
            if (lensCheck.z < 0f) inst.transform.localRotation = Quaternion.identity;

            ViewmodelController vmc = rig.AddComponent<ViewmodelController>();
            SerializedObject so = new SerializedObject(vmc);
            so.FindProperty("playerController").objectReferenceValue = player.GetComponent<FirstPersonController>();
            so.FindProperty("flashlight").objectReferenceValue = player.GetComponentInChildren<FlashlightController>(true);
            so.FindProperty("stealthState").objectReferenceValue = player.GetComponent<PlayerStealthState>();
            so.FindProperty("lensRenderer").objectReferenceValue = lensRend;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(vmc);

            return $"ok_parts={inst.GetComponentsInChildren<Renderer>(true).Length}";
        }

        private static string BuildSubject04AnimatorAndRig()
        {
            ModelImporter imp = AssetImporter.GetAtPath(S04AnimFbx) as ModelImporter;
            if (imp == null) return "MISSING_ANIM_FBX";

            imp.importCameras = false;
            imp.importLights = false;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = true;
            imp.SaveAndReimport();

            // Set loopTime flags cleanly across all imported clips
            var defs = imp.defaultClipAnimations;
            if (defs != null && defs.Length > 0)
            {
                for (int i = 0; i < defs.Length; i++)
                {
                    bool loop = !defs[i].name.Contains("Caught");
                    defs[i].loopTime = loop;
                    defs[i].loopPose = loop;
                }
                imp.clipAnimations = defs;
                imp.SaveAndReimport();
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(S04AnimFbx);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object o in subAssets)
            {
                if (o is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                {
                    string key = ac.name.Contains("|") ? ac.name.Split('|').Last() : ac.name;
                    clips[key] = ac;
                }
            }

            // Build AnimatorController
            string ctrlPath = $"{AnimDir}/Subject04_Animator.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsCheckingLocker", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsPeeking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Caught", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            AnimatorState AddSt(string clipKey, string stateName, bool def = false)
            {
                var st = sm.AddState(stateName);
                if (clips.TryGetValue(clipKey, out var c)) st.motion = c;
                else
                {
                    var match = clips.FirstOrDefault(kv => kv.Key.ToLowerInvariant().Contains(clipKey.ToLowerInvariant()));
                    if (match.Value != null) st.motion = match.Value;
                }
                if (def) sm.defaultState = st;
                return st;
            }

            var stIdle = AddSt("Idle_Breathe", "Idle_Breathe", true);
            var stPatrol = AddSt("Patrol_Stalk", "Patrol_Stalk");
            var stInv = AddSt("Investigate_Scan", "Investigate_Scan");
            var stSniff = AddSt("Locker_Sniff", "Locker_Sniff");
            var stChase = AddSt("Chase_Sprint", "Chase_Sprint");
            var stPeek = AddSt("Corner_Peek", "Corner_Peek");
            var stCaught = AddSt("Caught_Lunge", "Caught_Lunge");

            void AnyTrans(AnimatorState dst, AnimatorConditionMode mode, float threshold, string param, float dur = 0.14f)
            {
                var t = sm.AddAnyStateTransition(dst);
                t.hasExitTime = false;
                t.duration = dur;
                t.canTransitionToSelf = false;
                t.AddCondition(mode, threshold, param);
            }
            AnyTrans(stCaught, AnimatorConditionMode.If, 0f, "Caught", 0.06f);
            AnyTrans(stSniff, AnimatorConditionMode.If, 0f, "IsCheckingLocker", 0.18f);
            AnyTrans(stPeek, AnimatorConditionMode.If, 0f, "IsPeeking", 0.12f);

            void StateTrans(AnimatorState src, AnimatorState dst, AnimatorConditionMode mode, float threshold, string param)
            {
                var t = src.AddTransition(dst);
                t.hasExitTime = false; t.duration = 0.16f;
                t.AddCondition(mode, threshold, param);
            }
            StateTrans(stIdle, stPatrol, AnimatorConditionMode.Greater, 0.25f, "Speed");
            StateTrans(stPatrol, stIdle, AnimatorConditionMode.Less, 0.15f, "Speed");
            StateTrans(stIdle, stInv, AnimatorConditionMode.Equals, 1f, "State");
            StateTrans(stPatrol, stInv, AnimatorConditionMode.Equals, 1f, "State");
            StateTrans(stIdle, stChase, AnimatorConditionMode.Equals, 2f, "State");
            StateTrans(stPatrol, stChase, AnimatorConditionMode.Equals, 2f, "State");
            StateTrans(stInv, stChase, AnimatorConditionMode.Equals, 2f, "State");
            StateTrans(stInv, stPatrol, AnimatorConditionMode.Equals, 0f, "State");
            StateTrans(stChase, stInv, AnimatorConditionMode.Equals, 3f, "State");
            StateTrans(stChase, stPatrol, AnimatorConditionMode.Equals, 0f, "State");
            StateTrans(stSniff, stPatrol, AnimatorConditionMode.IfNot, 0f, "IsCheckingLocker");
            StateTrans(stPeek, stInv, AnimatorConditionMode.IfNot, 0f, "IsPeeking");
            StateTrans(stPeek, stChase, AnimatorConditionMode.Equals, 2f, "State");

            // Swap Stalker_AI/Visual_Root child with Subject04_Animated.fbx preserving exact Phase 10 look
            GameObject stalker = GameObject.Find("Stalker_AI");
            if (stalker == null) return $"clips={clips.Count}_NO_STALKER";
            Transform vr = stalker.transform.Find("Visual_Root");
            for (int i = vr.childCount - 1; i >= 0; i--) Object.DestroyImmediate(vr.GetChild(i).gameObject);

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(S04AnimFbx);
            GameObject inst = Object.Instantiate(model, vr);
            inst.name = "Subject04_MeshRig";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 10;

            Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Phase10_CC0/Mat_Subject04_Necrotic.mat");
            Material eyeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Phase10_CC0/Mat_Subject04_OpticPin.mat");
            Material emberMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Phase10_CC0/Mat_Subject04_ChestEmber.mat");

            SkinnedMeshRenderer smr = null;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (bodyMat != null) r.sharedMaterials = Enumerable.Repeat(bodyMat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer s) smr = s;
            }
            if (smr != null)
            {
                smr.updateWhenOffscreen = true;
                Bounds b = smr.bounds;
                if (b.size.y > 0.1f) inst.transform.localScale *= (2.12f / b.size.y);
                b = smr.bounds;
                inst.transform.position += Vector3.up * (stalker.transform.position.y - b.min.y);
            }

            Transform FindB(string n) => inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
            Transform head = FindB("Head");
            Transform chest = FindB("Chest");
            if (head != null && eyeMat != null)
            {
                foreach (float sx in new[] { -0.036f, 0.036f })
                {
                    GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    eye.name = sx < 0 ? "Optic_L" : "Optic_R";
                    Object.DestroyImmediate(eye.GetComponent<Collider>());
                    eye.layer = 10;
                    eye.transform.SetParent(head, true);
                    eye.transform.position = stalker.transform.TransformPoint(new Vector3(sx, 1.982f, 0.105f));
                    eye.transform.localScale = Vector3.one * 0.015f;
                    eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
                }
            }
            Renderer embRend = null;
            if (chest != null)
            {
                GameObject emb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                emb.name = "Chest_EmberCore";
                Object.DestroyImmediate(emb.GetComponent<Collider>());
                emb.layer = 10;
                emb.transform.SetParent(chest, true);
                emb.transform.position = stalker.transform.TransformPoint(new Vector3(0f, 1.44f, 0.055f));
                emb.transform.localScale = new Vector3(0.03f, 0.08f, 0.025f);
                embRend = emb.GetComponent<Renderer>();
                if (emberMat != null) embRend.sharedMaterial = emberMat;
                embRend.shadowCastingMode = ShadowCastingMode.Off;

                GameObject rl = new GameObject("Subject04_SubtleRimLight");
                rl.transform.SetParent(chest, true);
                rl.transform.position = stalker.transform.TransformPoint(new Vector3(0.22f, 1.72f, 0.42f));
                Light l = rl.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1.0f, 0.24f, 0.14f);
                l.intensity = 1.05f; l.range = 3.0f; l.shadows = LightShadows.None;
            }

            Animator anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;

            StalkerAI ai = stalker.GetComponent<StalkerAI>();
            if (ai != null)
            {
                SerializedObject so = new SerializedObject(ai);
                so.FindProperty("subjectAnimator").objectReferenceValue = anim;
                so.FindProperty("headPivot").objectReferenceValue = head;
                so.FindProperty("chestPivot").objectReferenceValue = chest;
                so.FindProperty("chestEmberRenderer").objectReferenceValue = embRend;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ai);
            }
            PrefabUtility.SaveAsPrefabAssetAndConnect(stalker, "Assets/_Project/Prefabs/Stalker_AI.prefab", InteractionMode.AutomatedAction);

            return $"clips={clips.Count}";
        }

        private static Material MakeLitMat(string name, Color col, float met, float sm, Color? emissive = null)
        {
            string p = $"{MatDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Smoothness", sm);
            if (emissive.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emissive.Value); }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
