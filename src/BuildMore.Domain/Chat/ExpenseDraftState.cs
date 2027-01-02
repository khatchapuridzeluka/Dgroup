namespace BuildMore.Domain.Chat;

public enum ExpenseDraftState
{
    /// <summary>Waiting for its person to agree to it or throw it away.</summary>
    Open,

    /// <summary>Agreed to, so it is an expense now.</summary>
    Saved,

    Discarded,

    /// <summary>Saved and then taken back, which deleted the expense.</summary>
    Undone,

    /// <summary>Open for too long to be agreed to; worked out from its time, never stored.</summary>
    Expired,
}
