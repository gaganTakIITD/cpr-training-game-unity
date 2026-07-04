using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Interlocked rescuer hands that rest on the patient's chest and plunge down with each
    /// compression, then recoil. Built procedurally; no animation clips needed.
    /// </summary>
    public class RescuerHandsController : MonoBehaviour
    {
        [SerializeField] private Transform chest;
        [SerializeField] private float hoverHeight = 0.04f;
        [SerializeField] private float maxPush = 0.09f;
        [SerializeField] private float returnSpeed = 7f;
        [SerializeField] private float followSpeed = 20f;

        private CompressionController controller;
        private float push;
        private Vector3 anchorBase;

        private static readonly Color HandColor = new Color(0.93f, 0.77f, 0.66f);
        private static readonly Color SleeveColor = new Color(0.20f, 0.55f, 0.55f);

        public void Setup(Transform chestBone)
        {
            chest = chestBone;
            BuildHandsIfNeeded();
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

            BuildHandsIfNeeded();

            controller = CPRObjectFinder.FindFirst<CompressionController>();
            if (controller != null)
                controller.OnCompressionPerformed += HandleCompression;

            if (chest != null)
                transform.position = chest.position + Vector3.up * hoverHeight;
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.OnCompressionPerformed -= HandleCompression;
        }

        private void Update()
        {
            if (chest == null)
                return;

            anchorBase = chest.position + Vector3.up * hoverHeight;
            push = Mathf.MoveTowards(push, 0f, returnSpeed * Time.deltaTime);

            Vector3 target = anchorBase - Vector3.up * push;
            transform.position = Vector3.Lerp(transform.position, target, followSpeed * Time.deltaTime);
        }

        private void HandleCompression(CompressionResult result)
        {
            float depth01 = Mathf.InverseLerp(3f, 6f, result.DepthCm);
            push = Mathf.Lerp(maxPush * 0.45f, maxPush, depth01);
        }

        private void BuildHandsIfNeeded()
        {
            if (transform.childCount > 0)
                return;

            // Lower palm (heel of the hand rests on the sternum)
            var lower = MakePart("PalmLower", PrimitiveType.Cube, new Vector3(0f, 0f, 0f),
                new Vector3(0.15f, 0.045f, 0.19f), HandColor, Quaternion.identity);

            // Fingers of lower hand
            for (int i = 0; i < 4; i++)
            {
                float fx = -0.052f + i * 0.035f;
                MakePart("FingerL" + i, PrimitiveType.Capsule, new Vector3(fx, 0.005f, 0.14f),
                    new Vector3(0.03f, 0.05f, 0.03f), HandColor, Quaternion.Euler(90f, 0f, 0f), lower.transform);
            }

            // Upper hand stacked on top, slightly rotated (interlocked)
            var upper = MakePart("PalmUpper", PrimitiveType.Cube, new Vector3(0f, 0.05f, -0.01f),
                new Vector3(0.155f, 0.045f, 0.18f), new Color(0.9f, 0.73f, 0.62f), Quaternion.Euler(0f, 8f, 0f));

            // Wrists / forearms angling up toward the rescuer (camera side +X, up +Y, toward feet -Z)
            MakePart("ForeArmA", PrimitiveType.Capsule, new Vector3(0.14f, 0.22f, -0.18f),
                new Vector3(0.11f, 0.26f, 0.11f), SleeveColor, Quaternion.Euler(48f, 0f, -34f));
            MakePart("ForeArmB", PrimitiveType.Capsule, new Vector3(0.19f, 0.24f, -0.12f),
                new Vector3(0.11f, 0.26f, 0.11f), SleeveColor, Quaternion.Euler(40f, 0f, -40f));
        }

        private GameObject MakePart(string name, PrimitiveType type, Vector3 localPos, Vector3 scale,
            Color color, Quaternion rot, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = CPRMaterialLibrary.GetColor(color);

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            return go;
        }
    }
}
