using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Aggregates compression quality into an overall session score.
    /// </summary>
    public class CPRScoringSystem : MonoBehaviour
    {
        [Header("Weights")]
        [SerializeField] private float rhythmWeight = 0.5f;
        [SerializeField] private float depthWeight = 0.5f;

        private int totalCompressions;
        private int validRhythmCount;
        private int validDepthCount;

        public int TotalCompressions => totalCompressions;

        public void RegisterCompression(CompressionResult result)
        {
            totalCompressions++;

            if (result.RhythmValid)
                validRhythmCount++;

            if (result.DepthValid)
                validDepthCount++;
        }

        public float GetRhythmScorePercent()
        {
            if (totalCompressions <= 1)
                return 100f;

            int rhythmSamples = totalCompressions - 1;
            return (validRhythmCount / (float)rhythmSamples) * 100f;
        }

        public float GetDepthScorePercent()
        {
            if (totalCompressions == 0)
                return 0f;

            return (validDepthCount / (float)totalCompressions) * 100f;
        }

        public float GetOverallScorePercent()
        {
            float rhythm = GetRhythmScorePercent();
            float depth = GetDepthScorePercent();
            return rhythm * rhythmWeight + depth * depthWeight;
        }

        public void Reset()
        {
            totalCompressions = 0;
            validRhythmCount = 0;
            validDepthCount = 0;
        }
    }
}
