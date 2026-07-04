#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CPRGame.Editor
{
    /// <summary>
    /// Turns a downloaded Mixamo (or any rigged) character into the CPR patient with one click.
    /// Workflow: import FBX -> set Humanoid -> drag into scene -> select it -> run this.
    /// </summary>
    public static class MixamoPatientSetup
    {
        private const float TargetLength = 1.75f; // metres, head-to-toe
        private const float MatTopY = 0.06f;

        // ---- Step 1: mark the FBX as a Humanoid rig (select FBX in Project window) ----
        [MenuItem("CPR Game/Character/1. Prepare Selected FBX (Humanoid)")]
        public static void PrepareHumanoid()
        {
            int done = 0;
            foreach (var o in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(o);
                if (string.IsNullOrEmpty(path) || !path.ToLowerInvariant().EndsWith(".fbx"))
                    continue;

                if (AssetImporter.GetAtPath(path) is ModelImporter importer)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.SaveAndReimport();
                    done++;
                }
            }

            EditorUtility.DisplayDialog("CPR – Mixamo",
                done > 0
                    ? $"Set {done} FBX file(s) to Humanoid rig.\n\nNow drag the character into the scene, select it, and run '2. Use Selected Model As Patient'."
                    : "Select your character .fbx in the Project window first.",
                "OK");
        }

        // ---- Step 2: wire the in-scene model as the patient ----
        [MenuItem("CPR Game/Character/2. Use Selected Model As Patient")]
        public static void UseSelectedAsPatient()
        {
            var go = Selection.activeGameObject;
            if (go == null || !go.scene.IsValid())
            {
                EditorUtility.DisplayDialog("CPR – Mixamo",
                    "Drag your character from the Project window INTO the scene, select it in the Hierarchy, then run this.",
                    "OK");
                return;
            }

            WirePatient(go);
        }

        // ---- Optional: flip the patient 180° if the head ends up on the wrong side ----
        [MenuItem("CPR Game/Character/Flip Patient 180°")]
        public static void FlipPatient()
        {
            var model = GameObject.Find("PatientModel");
            if (model == null)
            {
                EditorUtility.DisplayDialog("CPR – Mixamo", "No 'PatientModel' found. Wire a patient first.", "OK");
                return;
            }

            model.transform.Rotate(Vector3.up, 180f, Space.World);
            DropOntoMat(model);
            MarkSceneDirty();
        }

        private static void WirePatient(GameObject model)
        {
            model.name = "PatientModel";

            var animator = model.GetComponent<Animator>();
            if (animator == null)
                animator = model.GetComponentInChildren<Animator>();

            Transform chest = ResolveChestBone(animator, model.transform);

            NormalizeAndLay(model);

            // Re-resolve chest after transform changes (world pos is what matters downstream).
            if (chest == null)
                chest = model.transform;

            // Attach the runtime driver that compresses the real chest bone + breathing.
            var driver = model.GetComponent<HumanoidPatientController>();
            if (driver == null)
                driver = model.AddComponent<HumanoidPatientController>();
            driver.Bind(animator, chest);

            RewireSystems(chest, model);
            HideProceduralPatient();

            Selection.activeGameObject = model;
            MarkSceneDirty();

            EditorUtility.DisplayDialog("CPR – Mixamo",
                "Your character is now the CPR patient.\n\n" +
                "- Chest compression + breathing are wired.\n" +
                "- Rescuer hands, camera, and feedback now target its chest.\n\n" +
                "Press Play and use SPACE to compress.\n" +
                "If the head is on the wrong side, run 'Flip Patient 180°'.",
                "OK");
        }

        private static Transform ResolveChestBone(Animator animator, Transform root)
        {
            if (animator != null && animator.isHuman)
            {
                Transform t = animator.GetBoneTransform(HumanBodyBones.Chest);
                if (t == null) t = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                if (t == null) t = animator.GetBoneTransform(HumanBodyBones.Spine);
                if (t != null) return t;
            }

            // Name-based fallback for non-humanoid rigs.
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("chest") || n.Contains("spine2") || n.Contains("spine1"))
                    return t;
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.ToLowerInvariant().Contains("spine"))
                    return t;
            }
            return null;
        }

        private static void NormalizeAndLay(GameObject model)
        {
            // 1. Scale to a realistic length based on current world bounds.
            if (TryGetBounds(model, out Bounds b))
            {
                float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (longest > 0.01f)
                    model.transform.localScale *= TargetLength / longest;
            }

            // 2. Lay the character on its back (face up). Mixamo characters import standing.
            model.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

            // 3. Centre over the mat and rest on top of it.
            DropOntoMat(model);
        }

        private static void DropOntoMat(GameObject model)
        {
            if (!TryGetBounds(model, out Bounds b))
                return;

            Vector3 pos = model.transform.position;
            pos.x += -b.center.x;
            pos.z += -b.center.z;
            pos.y += MatTopY - b.min.y;
            model.transform.position = pos;
        }

        private static bool TryGetBounds(GameObject model, out Bounds bounds)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                bounds = new Bounds(model.transform.position, Vector3.one);
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return true;
        }

        private static void RewireSystems(Transform chest, GameObject model)
        {
            Vector3 chestPos = chest != null ? chest.position : model.transform.position;

            // Compression: stop the scale-squash (that is only for the primitive patient).
            var compression = Object.FindAnyObjectByType<CompressionController>(FindObjectsInactive.Include);
            if (compression != null)
                compression.SetChestBone(null);

            // Rescuer hands + per-hit feedback must survive independently of the old patient.
            var hands = Object.FindAnyObjectByType<RescuerHandsController>(FindObjectsInactive.Include);
            if (hands != null)
            {
                hands.transform.SetParent(null, true);
                hands.Setup(chest);
            }

            var feedback = Object.FindAnyObjectByType<CompressionFeedback>(FindObjectsInactive.Include);
            if (feedback != null)
            {
                feedback.transform.SetParent(null, true);
                feedback.Setup(chest);
            }

            // Frame the camera nicely on the real chest.
            var cam = Camera.main;
            if (cam != null)
            {
                var camCtrl = cam.GetComponent<CPRCameraController>();
                if (camCtrl == null)
                    camCtrl = cam.gameObject.AddComponent<CPRCameraController>();

                Vector3 basePos = chestPos + new Vector3(1.6f, 1.25f, -1.35f);
                camCtrl.SetFraming(basePos, chestPos + new Vector3(0f, -0.02f, 0.05f));
            }
        }

        private static void HideProceduralPatient()
        {
            var procedural = GameObject.Find("Patient");
            if (procedural != null)
                procedural.SetActive(false);
        }

        private static void MarkSceneDirty()
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
    }
}
#endif
