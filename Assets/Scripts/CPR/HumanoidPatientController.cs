using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Drives a real rigged (Mixamo / Humanoid) patient model: applies a visible chest compression
    /// on the actual chest bone and gentle idle breathing, on top of any playing animation.
    /// Works whether the model has a laying animation or is posed flat by the setup script.
    /// </summary>
    public class HumanoidPatientController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform chestBone;

        [Header("Compression")]
        [SerializeField] private float compressionDip = 0.045f; // metres the chest sinks at full depth
        [SerializeField] private float returnSpeed = 8f;

        [Header("Breathing")]
        [SerializeField] private float breathAmplitude = 0.007f;
        [SerializeField] private float breathSpeed = 1.3f;

        private CompressionController controller;
        private float dip;
        private Vector3 cachedBaseLocalPos;
        private bool hasChest;
        private bool animatorDrivesChest;

        public Transform ChestBone => chestBone;

        public void Bind(Animator anim, Transform chest)
        {
            animator = anim;
            chestBone = chest;
            CacheChest();
        }

        private void Start()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (chestBone == null)
                ResolveChestBone();

            CacheChest();

            controller = CPRObjectFinder.FindFirst<CompressionController>();
            if (controller != null)
                controller.OnCompressionPerformed += OnCompression;
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.OnCompressionPerformed -= OnCompression;
        }

        private void ResolveChestBone()
        {
            if (animator != null && animator.isHuman)
            {
                Transform t = animator.GetBoneTransform(HumanBodyBones.Chest);
                if (t == null) t = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                if (t == null) t = animator.GetBoneTransform(HumanBodyBones.Spine);
                chestBone = t;
            }
        }

        private void CacheChest()
        {
            hasChest = chestBone != null;
            if (hasChest)
                cachedBaseLocalPos = chestBone.localPosition;

            animatorDrivesChest = animator != null &&
                                  animator.runtimeAnimatorController != null &&
                                  animator.isHuman;
        }

        private void OnCompression(CompressionResult r)
        {
            float depth01 = Mathf.InverseLerp(3f, 6f, r.DepthCm);
            dip = Mathf.Lerp(compressionDip * 0.5f, compressionDip, depth01);
        }

        // LateUpdate runs after the Animator, so we can layer our offset on top of the pose.
        private void LateUpdate()
        {
            if (!hasChest)
                return;

            dip = Mathf.MoveTowards(dip, 0f, returnSpeed * Time.deltaTime);
            float breath = Mathf.Sin(Time.time * breathSpeed) * breathAmplitude;

            // If an animation is posing the bone every frame, start from that fresh pose to avoid drift.
            Vector3 basePos = animatorDrivesChest ? chestBone.localPosition : cachedBaseLocalPos;

            Vector3 worldOffset = Vector3.down * (dip - breath);
            Vector3 localOffset = chestBone.parent != null
                ? chestBone.parent.InverseTransformVector(worldOffset)
                : worldOffset;

            chestBone.localPosition = basePos + localOffset;
        }
    }
}
