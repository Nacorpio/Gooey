namespace Gooey.Ai;

/// <summary>Which requests share one <see cref="AiBudget"/>.</summary>
public enum AiBudgetScope
{
    /// <summary>The requests of one session. The budget starts empty with the session and is used up for good.</summary>
    Session,

    /// <summary>The requests of one Agent. An app gives each Agent its own budget.</summary>
    Agent,

    /// <summary>The requests of one UTC day. The budget starts empty again when the day changes.</summary>
    Day,
}
