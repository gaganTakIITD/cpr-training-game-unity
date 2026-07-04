using System;
using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Per-compression juice: an emissive flash ring on the chest plus a floating rating popup,
    /// and a public event other systems (HUD) can subscribe to for the rating text/colour.
    /// </summary>
    public class CompressionFeedback : MonoBehaviour
    {
        [SerializeField] private Transform chest;

        private CompressionController controller;
        private Renderer flashRenderer;
        private Material flashMaterial;
        private float flashTimer;
        private Color flashColor = Color.green;

        private static readonly Color Good = new Color(0.25f, 0.9f, 0.35f);
        private static readonly Color Ok = new Color(0.95f, 0.82f, 0.25f);
        private static readonly Color Bad = new Color(0.95f, 0.3f, 0.25f);

        public event Action<string, Color> OnRating;

        public void Setup(Transform chestBone)
        {
            chest = chestBone;
            BuildFlashIfNeeded();
        }

        private void Start()
        {
            if (chest == null)
            {
                var patient = GameObject.Find("Patient");
                if (patient != null)
                {
                    var found = patient.transform.Find("Chest");
                    if (found != null) chest = found;
                }
            }

            BuildFlashIfNeeded();

            controller = CPRObjectFinder.FindFirst<CompressionController>();
            if (controller != null)
                controller.OnCompressionPerformed += HandleCompression;
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.OnCompressionPerformed -= HandleCompression;
        }

        private void Update()
        {
            if (flashRenderer == null || chest == null)
                return;

            flashRenderer.transform.position = chest.position + Vector3.up * 0.09f;

            flashTimer = Mathf.MoveTowards(flashTimer, 0f, Time.deltaTime * 3.5f);
            float a = flashTimer;
            flashRenderer.enabled = a > 0.01f;

            if (flashMaterial != null)
            {
                Color c = flashColor * a;
                if (flashMaterial.HasProperty("_BaseColor"))
                    flashMaterial.SetColor("_BaseColor", new Color(flashColor.r, flashColor.g, flashColor.b, a));
                if (flashMaterial.HasProperty("_EmissionColor"))
                    flashMaterial.SetColor("_EmissionColor", c * 2f);
            }

            float s = Mathf.Lerp(0.55f, 0.28f, a);
            flashRenderer.transform.localScale = new Vector3(s, 0.01f, s);
        }

        private void HandleCompression(CompressionResult result)
        {
            string text;
            Color color;
            Rate(result, out text, out color);

            flashColor = color;
            flashTimer = 1f;

            if (chest != null)
                FloatingPopup.Spawn(chest.position + Vector3.up * 0.25f, text, color);

            OnRating?.Invoke(text, color);
        }

        private void Rate(CompressionResult r, out string text, out Color color)
        {
            if (r.DepthCm < 5f)
            {
                text = "PUSH HARDER"; color = Bad; return;
            }
            if (r.DepthCm > 6f)
            {
                text = "TOO DEEP"; color = Bad; return;
            }

            if (r.IntervalSeconds > 0f)
            {
                float bpm = 60f / r.IntervalSeconds;
                if (bpm < 100f) { text = "FASTER"; color = Ok; return; }
                if (bpm > 120f) { text = "SLOWER"; color = Ok; return; }
            }

            text = "PERFECT";
            color = Good;
        }

        private void BuildFlashIfNeeded()
        {
            if (flashRenderer != null)
                return;

            var existing = transform.Find("ChestFlash");
            GameObject disc;
            if (existing != null)
            {
                disc = existing.gameObject;
            }
            else
            {
                disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = "ChestFlash";
                disc.transform.SetParent(transform, false);
                disc.transform.localScale = new Vector3(0.4f, 0.01f, 0.4f);
                var col = disc.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
                }
            }

            flashRenderer = disc.GetComponent<Renderer>();
            flashMaterial = CPRShaderUtility.CreateColorMaterial(flashColor);
            if (flashMaterial.HasProperty("_EmissionColor"))
            {
                flashMaterial.EnableKeyword("_EMISSION");
                flashMaterial.SetColor("_EmissionColor", flashColor * 2f);
            }
            flashRenderer.sharedMaterial = flashMaterial;
            flashRenderer.enabled = false;
        }
    }
}
