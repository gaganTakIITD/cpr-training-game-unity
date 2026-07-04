namespace CPRGame
{
    public enum GameMode
    {
        Tutorial,
        Practice,
        Assessment
    }

    public enum GameState
    {
        Idle,
        InProgress,
        Paused,
        Completed,
        Failed
    }

    public enum CPRPhase
    {
        Compressions,
        RescueBreath,
        CheckPulse,
        UseAED
    }
}
