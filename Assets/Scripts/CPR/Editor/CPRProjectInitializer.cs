#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CPRGame.Editor
{
    /// <summary>
    /// Unity 6000.5 — auto-builds the complete scene when you open the project (so it is NOT empty).
    /// </summary>
    [InitializeOnLoad]
    public static class CPRProjectInitializer
    {
        private const string ScenePath = "Assets/Scenes/CPRTraining.unity";
        private const string SetupDoneKey = "CPRGame_SetupDone_v3_URP";
        private const string ContentVersionKey = "CPRGame_ContentVersion";
        // Bump this whenever the generated scene content changes so the project rebuilds once.
        private const string ContentVersion = "3d-character-v1";

        static CPRProjectInitializer()
        {
            EditorApplication.delayCall += TryInitializeProject;
        }

        private static void TryInitializeProject()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryInitializeProject;
                return;
            }

            CPRUnity6Setup.ApplyProjectFixes();

            if (!CPRURPSetup.IsURPActive)
            {
                EditorApplication.delayCall += TryInitializeProject;
                return;
            }

            // Never clobber a user-imported (Mixamo/humanoid) patient with the procedural rebuild.
            if (CPRSceneFactory.HasHumanoidPatient)
                return;

            bool contentOutdated = EditorPrefs.GetString(ContentVersionKey, string.Empty) != ContentVersion;
            bool needsBuild = !CPRSceneFactory.SceneIsComplete || contentOutdated;

            if (needsBuild)
            {
                CPRSceneBuilder.BuildAndSaveScene(silent: EditorPrefs.GetBool(SetupDoneKey, false) && !contentOutdated);
                EditorPrefs.SetString(ContentVersionKey, ContentVersion);

                if (!EditorPrefs.GetBool(SetupDoneKey, false))
                {
                    EditorPrefs.SetBool(SetupDoneKey, true);
                    EditorUtility.DisplayDialog("CPR Game Ready (Unity 6000.5)",
                        "Your 3D CPR scene is fully built.\n\n" +
                        "Hierarchy shows: Patient, RescuerHands, GameManager, UI, room.\n\n" +
                        "Open Assets/Scenes/CPRTraining.unity and press Play.\n" +
                        "SPACE or Left-Click = chest compression.",
                        "OK");
                }
            }
        }

        [MenuItem("CPR Game/Rebuild Complete Scene")]
        public static void RebuildMenu()
        {
            EditorPrefs.DeleteKey(SetupDoneKey);
            EditorPrefs.SetString(ContentVersionKey, ContentVersion);
            CPRSceneBuilder.BuildAndSaveScene(silent: false);
        }
    }

    public static class CPRSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/CPRTraining.unity";

        public static void BuildAndSaveScene(bool silent)
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Materials");

            UnityEngine.SceneManagement.Scene scene;
            if (File.Exists(ScenePath))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else
                scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            CPRSceneFactory.BuildComplete();
            SaveMaterialsToAssets();
            WirePersistentMaterials();
            CPRURPSetup.UpgradeAllProjectMaterials();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!silent)
                Debug.Log("[CPR] Complete scene saved: " + ScenePath);
        }

        private static void SaveMaterialsToAssets()
        {
            SaveMat("Floor.mat", new Color(0.88f, 0.9f, 0.92f));
            SaveMat("Wall.mat", new Color(0.75f, 0.82f, 0.88f));
            SaveMat("Skin.mat", new Color(0.93f, 0.78f, 0.67f));
            SaveMat("Shirt.mat", new Color(0.25f, 0.45f, 0.72f));
            SaveMat("Pants.mat", new Color(0.22f, 0.28f, 0.38f));
            SaveMat("RescueMat.mat", new Color(0.85f, 0.15f, 0.15f));
        }

        private static void SaveMat(string fileName, Color color)
        {
            string path = "Assets/Materials/" + fileName;
            Material mat;

            if (File.Exists(path))
            {
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null)
                {
                    mat.shader = Shader.Find(CPRShaderUtility.UrpLitShaderName);
                    mat.SetColor("_BaseColor", color);
                    EditorUtility.SetDirty(mat);
                }
                return;
            }

            mat = CPRURPSetup.CreateURPMaterial(color);
            AssetDatabase.CreateAsset(mat, path);
        }

        private static void WirePersistentMaterials()
        {
            ApplyMatToRenderer("Floor", "Assets/Materials/Floor.mat");
            ApplyMatToRenderer("BackWall", "Assets/Materials/Wall.mat");
            ApplyMatToRenderer("PatientMat", "Assets/Materials/RescueMat.mat");

            var patient = GameObject.Find("Patient");
            if (patient == null)
                return;

            ApplyMatInHierarchy(patient.transform, "Torso", "Assets/Materials/Shirt.mat");
            ApplyMatInHierarchy(patient.transform, "Chest", "Assets/Materials/Skin.mat");
            ApplyMatInHierarchy(patient.transform, "HeadMesh", "Assets/Materials/Skin.mat");
            ApplyMatInHierarchy(patient.transform, "LeftLeg", "Assets/Materials/Pants.mat");
            ApplyMatInHierarchy(patient.transform, "RightLeg", "Assets/Materials/Pants.mat");
            ApplyMatInHierarchy(patient.transform, "ForeArmL", "Assets/Materials/Skin.mat");
            ApplyMatInHierarchy(patient.transform, "ForeArmR", "Assets/Materials/Skin.mat");
        }

        private static void ApplyMatToRenderer(string goName, string matPath)
        {
            var go = GameObject.Find(goName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (go == null || mat == null)
                return;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = mat;
        }

        private static void ApplyMatInHierarchy(Transform root, string partName, string matPath)
        {
            var t = root.Find(partName);
            if (t == null)
                t = FindDeep(root, partName);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (t == null || mat == null)
                return;

            var renderer = t.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = mat;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                    return child;
            }
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parts = path.Split('/');
            var current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
