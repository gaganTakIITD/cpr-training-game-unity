using System;
using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Central game controller: modes, state, and session timing.
    /// </summary>
    public class CPRGameManager : MonoBehaviour
    {
        public static CPRGameManager Instance { get; private set; }

        [Header("Mode")]
        [SerializeField] private GameMode startMode = GameMode.Practice;

        [Header("Assessment")]
        [SerializeField] private float assessmentDurationSeconds = 120f;
        [SerializeField] private float passScorePercent = 70f;

        [Header("References")]
        [SerializeField] private CompressionController compressionController;
        [SerializeField] private CPRScoringSystem scoringSystem;
        [SerializeField] private CPRStepSequence stepSequence;
        [SerializeField] private CPRUIManager uiManager;

        public GameMode CurrentMode { get; private set; }
        public GameState CurrentState { get; private set; } = GameState.Idle;
        public float SessionTimeRemaining { get; private set; }
        public float PassScorePercent => passScorePercent;

        public event Action<GameMode> OnModeChanged;
        public event Action<GameState> OnStateChanged;
        public event Action OnSessionCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            SetMode(startMode);
        }

        private void Update()
        {
            if (CurrentState != GameState.InProgress || CurrentMode != GameMode.Assessment)
                return;

            SessionTimeRemaining -= Time.deltaTime;
            uiManager?.UpdateTimer(SessionTimeRemaining);

            if (SessionTimeRemaining <= 0f)
                EndSession();
        }

        public void SetMode(GameMode mode)
        {
            CurrentMode = mode;
            OnModeChanged?.Invoke(mode);
            uiManager?.ShowMode(mode);
            RestartSession();
        }

        public void StartSession()
        {
            if (CurrentState == GameState.InProgress)
                return;

            CurrentState = GameState.InProgress;
            compressionController?.SetEnabled(true);
            stepSequence?.Reset();

            if (CurrentMode == GameMode.Assessment)
                SessionTimeRemaining = assessmentDurationSeconds;

            OnStateChanged?.Invoke(CurrentState);
            uiManager?.ShowMessage("Begin CPR — maintain 100–120 compressions per minute.");
        }

        public void PauseSession()
        {
            if (CurrentState != GameState.InProgress)
                return;

            CurrentState = GameState.Paused;
            compressionController?.SetEnabled(false);
            OnStateChanged?.Invoke(CurrentState);
        }

        public void ResumeSession()
        {
            if (CurrentState != GameState.Paused)
                return;

            CurrentState = GameState.InProgress;
            compressionController?.SetEnabled(true);
            OnStateChanged?.Invoke(CurrentState);
        }

        public void EndSession()
        {
            compressionController?.SetEnabled(false);

            float score = scoringSystem != null ? scoringSystem.GetOverallScorePercent() : 0f;
            bool passed = score >= passScorePercent;

            CurrentState = passed ? GameState.Completed : GameState.Failed;
            OnStateChanged?.Invoke(CurrentState);
            OnSessionCompleted?.Invoke();

            uiManager?.ShowResults(score, passed);
        }

        public void RestartSession()
        {
            scoringSystem?.Reset();
            compressionController?.Reset();
            stepSequence?.Reset();

            CurrentState = GameState.Idle;
            SessionTimeRemaining = assessmentDurationSeconds;
            OnStateChanged?.Invoke(CurrentState);

            uiManager?.ResetUI();

            if (CurrentMode == GameMode.Tutorial)
                stepSequence?.BeginTutorial();
            else
                StartSession();
        }

        public void Configure(CompressionController compression, CPRScoringSystem scoring,
            CPRStepSequence steps, CPRUIManager ui)
        {
            compressionController = compression;
            scoringSystem = scoring;
            stepSequence = steps;
            uiManager = ui;
        }
    }
}
