namespace magus.combat
{
    /// <summary>The phases of an intent. Idle means no intent is running.</summary>
    public enum IntentPhase
    {
        Idle = 0,
        Windup = 1,
        Active = 2,
        Recovery = 3,
    }
}
