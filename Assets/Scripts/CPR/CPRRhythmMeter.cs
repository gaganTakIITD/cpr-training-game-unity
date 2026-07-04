using System.Collections.Generic;
using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Tracks recent compression intervals and exposes rhythm accuracy for UI.
    /// </summary>
    public class CPRRhythmMeter : MonoBehaviour
    {
        [SerializeField] private int sampleWindow = 8;

        private readonly Queue<float> recentIntervals = new Queue<float>();

        public float AverageBPM { get; private set; }
        public float RhythmAccuracyPercent { get; private set; }

        public void RegisterBeat(float intervalSeconds, float minBPM, float maxBPM)
        {
            if (intervalSeconds <= 0f)
                return;

            recentIntervals.Enqueue(intervalSeconds);
            while (recentIntervals.Count > sampleWindow)
                recentIntervals.Dequeue();

            float sum = 0f;
            int validCount = 0;

            foreach (float interval in recentIntervals)
            {
                sum += interval;
                float bpm = 60f / interval;
                if (bpm >= minBPM && bpm <= maxBPM)
                    validCount++;
            }

            float avgInterval = sum / recentIntervals.Count;
            AverageBPM = 60f / avgInterval;
            RhythmAccuracyPercent = (validCount / (float)recentIntervals.Count) * 100f;
        }

        public void Reset()
        {
            recentIntervals.Clear();
            AverageBPM = 0f;
            RhythmAccuracyPercent = 0f;
        }
    }
}
