#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CPRGame.Editor
{
    /// <summary>
    /// Configures Universal Render Pipeline (URP) for Unity 6000.5 — replaces deprecated Built-in pipeline.
    /// </summary>
    public static class CPRURPSetup
    {
        public const string PipelinePath = "Assets/Settings/CPR_URP_Pipeline.asset";
        public const string RendererPath = "Assets/Settings/CPR_URP_Renderer.asset";

        public static bool IsURPActive => GraphicsSettings.defaultRenderPipeline != null;

        [MenuItem("CPR Game/Setup URP Pipeline")]
        public static void SetupFromMenu()
        {
            EnsureURP(force: true);
            EditorUtility.DisplayDialog("URP Ready",
                "Universal Render Pipeline is now active.\n\n" +
                "Project Settings → Graphics should show CPR_URP_Pipeline.\n" +
                "Use CPR Game → Rebuild Complete Scene if materials look wrong.",
                "OK");
        }

        public static void EnsureURP(bool force = false)
        {
            if (!force && IsURPActive)
                return;

            EnsureFolder("Assets/Settings");

            UniversalRendererData renderer = GetOrCreateRenderer();
            UniversalRenderPipelineAsset pipeline = GetOrCreatePipeline(renderer);

            AssignPipelineToProject(pipeline);
            UpgradeAllProjectMaterials();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CPR] URP pipeline active: " + PipelinePath);
        }

        private static UniversalRendererData GetOrCreateRenderer()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer != null)
                return renderer;

            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);
            return renderer;
        }

        private static UniversalRenderPipelineAsset GetOrCreatePipeline(UniversalRendererData renderer)
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            var so = new SerializedObject(pipeline);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            list.ClearArray();
            list.InsertArrayElementAtIndex(0);
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            return pipeline;
        }

        private static void AssignPipelineToProject(UniversalRenderPipelineAsset pipeline)
        {
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;

            Object[] qualityAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (qualityAsset != null && qualityAsset.Length > 0)
            {
                var so = new SerializedObject(qualityAsset[0]);
                SerializedProperty levels = so.FindProperty("m_QualitySettings");
                for (int i = 0; i < levels.arraySize; i++)
                {
                    levels.GetArrayElementAtIndex(i)
                        .FindPropertyRelative("customRenderPipeline")
                        .objectReferenceValue = pipeline;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        public static void UpgradeAllProjectMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogWarning("[CPR] URP Lit shader not found yet.");
                return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == urpLit)
                    continue;

                Color baseColor = Color.white;
                if (mat.HasProperty("_BaseColor"))
                    baseColor = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    baseColor = mat.GetColor("_Color");

                float smoothness = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.25f;

                mat.shader = urpLit;
                mat.SetColor("_BaseColor", baseColor);
                mat.SetFloat("_Smoothness", smoothness);
                EditorUtility.SetDirty(mat);
            }
        }

        public static Material CreateURPMaterial(Color color, float smoothness = 0.25f)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                throw new System.InvalidOperationException("URP Lit shader missing. Run CPR Game → Setup URP Pipeline.");

            var mat = new Material(urpLit);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
