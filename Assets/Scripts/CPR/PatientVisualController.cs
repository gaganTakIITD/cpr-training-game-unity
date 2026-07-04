using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Procedural patient visuals — no imported animation required.
    /// Chest rises/falls on compression; subtle idle breathing when idle.
    /// </summary>
    public class PatientVisualController : MonoBehaviour
    {
        [Header("Bones")]
        [SerializeField] private Transform chestBone;
        [SerializeField] private Transform headBone;

        [Header("Compression Visual")]
        [SerializeField] private float maxDepression = 0.08f;
        [SerializeField] private float releaseSpeed = 8f;

        [Header("Idle Breathing")]
        [SerializeField] private bool idleBreathing = true;
        [SerializeField] private float breathAmplitude = 0.008f;
        [SerializeField] private float breathSpeed = 1.2f;

        private Vector3 chestRestLocalPos;
        private float targetDepression;
        private CompressionController compressionController;

        private void Awake()
        {
            if (chestBone != null)
                chestRestLocalPos = chestBone.localPosition;
        }

        private void Start()
        {
            if (compressionController == null)
                compressionController = CPRObjectFinder.FindFirst<CompressionController>();

            if (compressionController != null)
                compressionController.OnCompressionPerformed += OnCompression;
        }

        private void OnDisable()
        {
            if (compressionController != null)
                compressionController.OnCompressionPerformed -= OnCompression;
        }

        private void Update()
        {
            if (chestBone == null)
                return;

            targetDepression = Mathf.MoveTowards(targetDepression, 0f, releaseSpeed * Time.deltaTime);

            float breath = 0f;
            if (idleBreathing && targetDepression <= 0.001f)
                breath = Mathf.Sin(Time.time * breathSpeed) * breathAmplitude;

            Vector3 offset = chestBone.up * (-targetDepression + breath);
            chestBone.localPosition = chestRestLocalPos + offset;
        }

        private void OnCompression(CompressionResult result)
        {
            float t = Mathf.InverseLerp(3f, 6f, result.DepthCm);
            targetDepression = Mathf.Lerp(maxDepression * 0.4f, maxDepression, t);
        }

        public void SetChestBone(Transform chest)
        {
            chestBone = chest;
            if (chestBone != null)
                chestRestLocalPos = chestBone.localPosition;
        }
        public void SetHeadBone(Transform head) => headBone = head;
    }
}
