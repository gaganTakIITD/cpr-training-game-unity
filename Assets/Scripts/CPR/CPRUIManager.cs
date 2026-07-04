using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CPRGame
{
    /// <summary>
    /// Binds CPR feedback to UI elements. Assign TMP/Text and Slider references in Inspector.
    /// </summary>
    public class CPRUIManager : MonoBehaviour
    {
        [Header("Text")]
        [SerializeField] private TextMeshProUGUI modeText;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private TextMeshProUGUI stepText;
        [SerializeField] private TextMeshProUGUI statsText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI resultsText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI liveBpmText;
        [SerializeField] private TextMeshProUGUI feedbackText;

        [Header("Feedback")]
        [SerializeField] private CompressionFeedback feedback;

        [Header("Meters (filled images)")]
        [SerializeField] private Image rhythmFill;
        [SerializeField] private Image depthFill;

        [Header("Colors")]
        [SerializeField] private Color goodColor = new Color(0.2f, 0.8f, 0.3f);
        [SerializeField] private Color badColor = new Color(0.9f, 0.25f, 0.2f);
        [SerializeField] private Color neutralColor = new Color(0.5f, 0.5f, 0.5f);

        [Header("References")]
        [SerializeField] private CompressionController compressionController;
        [SerializeField] private CPRRhythmMeter rhythmMeter;
        [SerializeField] private CPRScoringSystem scoringSystem;
        [SerializeField] private CPRStepSequence stepSequence;

        private float feedbackTimer;
        private int bestStreak;
        private int streak;

        private void OnEnable()
        {
            if (compressionController != null)
                compressionController.OnCompressionPerformed += HandleCompression;

            if (stepSequence != null)
                stepSequence.OnStepChanged += HandleStepChanged;

            if (feedback == null)
                feedback = CPRObjectFinder.FindFirst<CompressionFeedback>();
            if (feedback != null)
                feedback.OnRating += HandleRating;

            if (CPRGameManager.Instance != null)
            {
                CPRGameManager.Instance.OnModeChanged += ShowMode;
                CPRGameManager.Instance.OnSessionCompleted += RefreshStats;
            }
        }

        private void OnDisable()
        {
            if (compressionController != null)
                compressionController.OnCompressionPerformed -= HandleCompression;

            if (stepSequence != null)
                stepSequence.OnStepChanged -= HandleStepChanged;

            if (feedback != null)
                feedback.OnRating -= HandleRating;

            if (CPRGameManager.Instance != null)
            {
                CPRGameManager.Instance.OnModeChanged -= ShowMode;
                CPRGameManager.Instance.OnSessionCompleted -= RefreshStats;
            }
        }

        private void Update()
        {
            RefreshStats();

            if (rhythmMeter != null && rhythmFill != null)
            {
                rhythmFill.fillAmount = Mathf.Clamp01(rhythmMeter.AverageBPM / 140f);
                SetFillColor(rhythmFill, rhythmMeter.RhythmAccuracyPercent >= 70f);
            }

            UpdateLiveBpm();
            FadeFeedback();
        }

        private void UpdateLiveBpm()
        {
            if (liveBpmText == null || rhythmMeter == null)
                return;

            float bpm = rhythmMeter.AverageBPM;
            if (bpm <= 1f)
            {
                liveBpmText.text = "-- BPM";
                liveBpmText.color = neutralColor;
                return;
            }

            bool inRange = bpm >= 100f && bpm <= 120f;
            liveBpmText.text = $"{bpm:F0} BPM";
            liveBpmText.color = inRange ? goodColor : badColor;
        }

        private void FadeFeedback()
        {
            if (feedbackText == null)
                return;

            if (feedbackTimer > 0f)
            {
                feedbackTimer -= Time.deltaTime;
                var c = feedbackText.color;
                c.a = Mathf.Clamp01(feedbackTimer / 0.6f);
                feedbackText.color = c;
            }
        }

        private void HandleRating(string text, Color color)
        {
            if (text == "PERFECT")
            {
                streak++;
                bestStreak = Mathf.Max(bestStreak, streak);
            }
            else
            {
                streak = 0;
            }

            if (feedbackText != null)
            {
                string suffix = streak > 1 ? $"  x{streak}" : string.Empty;
                feedbackText.text = text + suffix;
                feedbackText.color = color;
                feedbackTimer = 0.6f;
            }
        }

        public void ShowMode(GameMode mode)
        {
            if (modeText != null)
                modeText.text = $"Mode: {mode}";
        }

        public void ShowMessage(string message)
        {
            if (messageText != null)
                messageText.text = message;
        }

        public void ShowResults(float scorePercent, bool passed)
        {
            if (resultsText != null)
            {
                string status = passed ? "PASSED" : "KEEP PRACTISING";
                resultsText.text = $"Score: {scorePercent:F0}%\nBest streak: {bestStreak}\n{status}";
                resultsText.color = passed ? goodColor : badColor;
            }

            RefreshStats();
        }

        public void UpdateTimer(float secondsRemaining)
        {
            if (timerText == null)
                return;

            int minutes = Mathf.FloorToInt(secondsRemaining / 60f);
            int seconds = Mathf.FloorToInt(secondsRemaining % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        public void ResetUI()
        {
            if (resultsText != null)
                resultsText.text = string.Empty;

            if (depthFill != null)
                depthFill.fillAmount = 0f;

            if (rhythmFill != null)
                rhythmFill.fillAmount = 0f;

            if (feedbackText != null)
                feedbackText.text = string.Empty;

            streak = 0;
            bestStreak = 0;

            ShowMessage(string.Empty);
            RefreshStats();
        }

        private void HandleCompression(CompressionResult result)
        {
            if (depthFill != null)
            {
                depthFill.fillAmount = Mathf.Clamp01(result.DepthCm / 6.5f);
                SetFillColor(depthFill, result.DepthValid);
            }

            RefreshStats();
        }

        private void HandleStepChanged(CPRStepSequence.Step step, int index)
        {
            if (stepText != null)
                stepText.text = $"Step {step.id}: {step.instruction}\n(Press E to continue)";
        }

        private void RefreshStats()
        {
            if (statsText == null || scoringSystem == null || compressionController == null)
                return;

            statsText.text =
                $"Compressions: {compressionController.CompressionCount}\n" +
                $"Rhythm: {scoringSystem.GetRhythmScorePercent():F0}%\n" +
                $"Depth: {scoringSystem.GetDepthScorePercent():F0}%\n" +
                $"Overall: {scoringSystem.GetOverallScorePercent():F0}%";
        }

        private void SetFillColor(Image fill, bool isGood)
        {
            if (fill != null)
                fill.color = isGood ? goodColor : badColor;
        }

        public void Configure(CompressionController compression, CPRRhythmMeter rhythm,
            CPRScoringSystem scoring, CPRStepSequence steps,
            TextMeshProUGUI mode, TextMeshProUGUI message, TextMeshProUGUI step,
            TextMeshProUGUI stats, TextMeshProUGUI timer, TextMeshProUGUI results,
            Image rhythmFillRef, Image depthFillRef)
        {
            compressionController = compression;
            rhythmMeter = rhythm;
            scoringSystem = scoring;
            stepSequence = steps;
            modeText = mode;
            messageText = message;
            stepText = step;
            statsText = stats;
            timerText = timer;
            resultsText = results;
            rhythmFill = rhythmFillRef;
            depthFill = depthFillRef;
        }

        public void ConfigureExtra(TextMeshProUGUI title, TextMeshProUGUI liveBpm,
            TextMeshProUGUI feedbackLabel, CompressionFeedback feedbackSource)
        {
            titleText = title;
            liveBpmText = liveBpm;
            feedbackText = feedbackLabel;
            feedback = feedbackSource;
        }

        // Hook these to UI buttons
        public void OnRestartClicked() => CPRGameManager.Instance?.RestartSession();
        public void OnPracticeModeClicked() => CPRGameManager.Instance?.SetMode(GameMode.Practice);
        public void OnAssessmentModeClicked() => CPRGameManager.Instance?.SetMode(GameMode.Assessment);
        public void OnTutorialModeClicked() => CPRGameManager.Instance?.SetMode(GameMode.Tutorial);
    }
}
