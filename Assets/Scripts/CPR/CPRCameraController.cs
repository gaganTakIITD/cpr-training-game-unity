using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Cinematic camera: frames the patient's chest, gently sways, and gets a small "kick" on
    /// each compression for punchy feedback. Attach to the Main Camera.
    /// </summary>
    public class CPRCameraController : MonoBehaviour
    {
        [SerializeField] private Vector3 basePosition = new Vector3(1.9f, 1.55f, -1.5f);
        [SerializeField] private Vector3 lookTarget = new Vector3(0f, 0.28f, 0.05f);
        [SerializeField] private float swayAmplitude = 0.04f;
        [SerializeField] private float swaySpeed = 0.6f;
        [SerializeField] private float kickAmount = 0.05f;
        [SerializeField] private float kickRecover = 6f;

        private CompressionController controller;
        private float kick;
        private float seed;

        /// <summary>Retarget the camera to frame a new point (e.g. an imported model's chest).</summary>
        public void SetFraming(Vector3 newBasePosition, Vector3 newLookTarget)
        {
            basePosition = newBasePosition;
            lookTarget = newLookTarget;
            transform.position = basePosition;
            transform.LookAt(lookTarget);
        }

        private void Start()
        {
            seed = Random.value * 10f;
            transform.position = basePosition;
            transform.LookAt(lookTarget);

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
            float t = Time.time * swaySpeed + seed;
            Vector3 sway = new Vector3(
                Mathf.Sin(t) * swayAmplitude,
                Mathf.Cos(t * 0.8f) * swayAmplitude * 0.5f,
                Mathf.Sin(t * 0.6f) * swayAmplitude * 0.4f);

            kick = Mathf.MoveTowards(kick, 0f, kickRecover * Time.deltaTime);
            Vector3 toTarget = (lookTarget - basePosition).normalized;

            transform.position = basePosition + sway + toTarget * kick;
            transform.LookAt(lookTarget);
        }

        private void HandleCompression(CompressionResult result)
        {
            kick = kickAmount;
        }
    }
}
