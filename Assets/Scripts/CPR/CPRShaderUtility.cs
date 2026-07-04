using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// URP-only materials for Unity 6000.5 (Built-in Standard shader is deprecated).
    /// </summary>
    public static class CPRShaderUtility
    {
        public const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        public static Shader GetLitShader()
        {
            Shader s = Shader.Find(UrpLitShaderName);
            if (s == null)
                Debug.LogError("[CPR] URP Lit shader not found. In Unity menu: CPR Game → Setup URP Pipeline");
            return s;
        }

        public static Material CreateColorMaterial(Color color, float smoothness = 0.25f)
        {
            Shader shader = GetLitShader();
            if (shader == null)
                return new Material(Shader.Find("Sprites/Default"));

            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }
    }
}
