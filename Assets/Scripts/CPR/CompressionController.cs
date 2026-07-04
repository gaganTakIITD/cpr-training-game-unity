using System;
using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Handles player compression input, depth from hold duration, and rhythm tracking.
    /// </summary>
    public class CompressionController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private KeyCode compressionKey = KeyCode.Space;

        [Header("Rhythm (AHA: 100–120 BPM)")]
        [SerializeField] private float minBPM = 100f;
        [SerializeField] private float maxBPM = 120f;

        [Header("Depth (simulated cm from hold time)")]
        [SerializeField] private float minDepthCm = 5f;
        [SerializeField] private float maxDepthCm = 6f;
        [SerializeField] private float holdTimeForMinDepth = 0.08f;
        [SerializeField] private float holdTimeForMaxDepth = 0.35f;

        [Header("References")]
        [SerializeField] private CPRRhythmMeter rhythmMeter;
        [SerializeField] private CPRScoringSystem scoringSystem;
        [SerializeField] private Transform chestBone;

        [Header("Visual")]
        [SerializeField] private float chestDepressionScale = 0.92f;

        private bool enabledInput = true;
        private bool isHolding;
        private float holdStartTime;
        private float lastCompressionTime = -999f;
        private Vector3 chestRestScale;
        private int compressionCount;

        public int CompressionCount => compressionCount;
        public float LastIntervalSeconds { get; private set; }
        public float LastDepthCm { get; private set; }
        public bool LastRhythmValid { get; private set; }
        public bool LastDepthValid { get; private set; }

        public event Action<CompressionResult> OnCompressionPerformed;

        private void Start()
        {
            if (chestBone != null)
                chestRestScale = chestBone.localScale;
        }

        private void Update()
        {
            if (!enabledInput)
                return;

            if (Input.GetKeyDown(compressionKey) || Input.GetMouseButtonDown(0))
                BeginCompression();

            if (isHolding && (Input.GetKeyUp(compressionKey) || Input.GetMouseButtonUp(0)))
                EndCompression();
        }

        public void Configure(CPRRhythmMeter rhythm, CPRScoringSystem scoring, Transform chest)
        {
            rhythmMeter = rhythm;
            scoringSystem = scoring;
            chestBone = chest;
            if (chestBone != null)
                chestRestScale = chestBone.localScale;
        }

        public void SetEnabled(bool value) => enabledInput = value;

        /// <summary>
        /// Retarget which transform (if any) receives the scale-based compression squash.
        /// Pass null for rigged/humanoid patients that animate their own chest bone.
        /// </summary>
        public void SetChestBone(Transform chest)
        {
            chestBone = chest;
            if (chestBone != null)
                chestRestScale = chestBone.localScale;
        }

        public void Reset()
        {
            compressionCount = 0;
            lastCompressionTime = -999f;
            isHolding = false;
            RestoreChestVisual();
        }

        private void BeginCompression()
        {
            isHolding = true;
            holdStartTime = Time.time;
        }

        private void EndCompression()
        {
            if (!isHolding)
                return;

            isHolding = false;
            float now = Time.time;
            float holdDuration = now - holdStartTime;

            LastDepthCm = MapHoldToDepth(holdDuration);
            LastDepthValid = LastDepthCm >= minDepthCm && LastDepthCm <= maxDepthCm;

            if (lastCompressionTime > 0f)
            {
                LastIntervalSeconds = now - lastCompressionTime;
                float bpm = 60f / LastIntervalSeconds;
                LastRhythmValid = bpm >= minBPM && bpm <= maxBPM;
                rhythmMeter?.RegisterBeat(LastIntervalSeconds, minBPM, maxBPM);
            }
            else
            {
                LastIntervalSeconds = 0f;
                LastRhythmValid = true;
            }

            lastCompressionTime = now;
            compressionCount++;

            var result = new CompressionResult
            {
                Index = compressionCount,
                DepthCm = LastDepthCm,
                IntervalSeconds = LastIntervalSeconds,
                RhythmValid = LastRhythmValid,
                DepthValid = LastDepthValid
            };

            scoringSystem?.RegisterCompression(result);
            OnCompressionPerformed?.Invoke(result);
            ApplyChestVisual(LastDepthCm);
        }

        private float MapHoldToDepth(float holdDuration)
        {
            float t = Mathf.InverseLerp(holdTimeForMinDepth, holdTimeForMaxDepth, holdDuration);
            return Mathf.Lerp(minDepthCm * 0.5f, maxDepthCm, t);
        }

        private void ApplyChestVisual(float depthCm)
        {
            if (chestBone == null)
                return;

            float t = Mathf.InverseLerp(minDepthCm, maxDepthCm, depthCm);
            float scaleY = Mathf.Lerp(1f, chestDepressionScale, t);
            chestBone.localScale = new Vector3(chestRestScale.x, chestRestScale.y * scaleY, chestRestScale.z);
        }

        private void RestoreChestVisual()
        {
            if (chestBone != null)
                chestBone.localScale = chestRestScale;
        }
    }

    public struct CompressionResult
    {
        public int Index;
        public float DepthCm;
        public float IntervalSeconds;
        public bool RhythmValid;
        public bool DepthValid;
    }
}
