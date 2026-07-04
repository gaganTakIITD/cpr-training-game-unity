using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// A short-lived world-space text label that floats upward and fades out.
    /// Used for per-compression rating feedback ("PERFECT", "PUSH HARDER", ...).
    /// </summary>
    public class FloatingPopup : MonoBehaviour
    {
        private TextMesh label;
        private float life;
        private float maxLife = 0.9f;
        private Color color = Color.white;
        private Camera cam;

        public static void Spawn(Vector3 worldPos, string text, Color color)
        {
            var go = new GameObject("Popup");
            go.transform.position = worldPos;
            var popup = go.AddComponent<FloatingPopup>();
            popup.Init(text, color);
        }

        private void Init(string text, Color c)
        {
            color = c;
            cam = Camera.main;

            label = gameObject.AddComponent<TextMesh>();
            label.text = text;
            label.characterSize = 0.035f;
            label.fontSize = 90;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            label.fontStyle = FontStyle.Bold;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font != null)
            {
                label.font = font;
                var mr = GetComponent<MeshRenderer>();
                if (mr != null)
                    mr.sharedMaterial = font.material;
            }

            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            life += Time.deltaTime;
            float t = life / maxLife;

            transform.position += Vector3.up * (0.35f * Time.deltaTime);

            if (cam != null)
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);

            if (label != null)
            {
                var c = color;
                c.a = Mathf.Clamp01(1f - t);
                label.color = c;
                float s = 1f + t * 0.4f;
                transform.localScale = new Vector3(s, s, s);
            }

            if (life >= maxLife)
                Destroy(gameObject);
        }
    }
}
