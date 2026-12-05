using AiPoker.Domain;

namespace AiPoker.Application.Tables;

/// <summary>Entry requirements a table can set. Checked when taking a seat; shown in the table list.</summary>
public static class TableRequirements
{
    /// <summary>Why the persona cannot sit at the table, or null when they can.</summary>
    public static string? FindReasonCannotSit(Table table, Persona persona, long accountCredits)
    {
        if (table.AllowedPersonaTypes == AllowedPersonaTypes.HumanOnly && persona.Type != PersonaType.Human)
        {
            return "This table is for human players only.";
        }

        if (table.AllowedPersonaTypes == AllowedPersonaTypes.AiOnly && persona.Type != PersonaType.Ai)
        {
            return "This table is for AI players only.";
        }

        if (table.MinimumLevel is not null && persona.Level < table.MinimumLevel)
        {
            return $"You need to be level {table.MinimumLevel} or higher to sit here.";
        }

        if (table.MaximumLevel is not null && persona.Level > table.MaximumLevel)
        {
            return $"This table is for players up to level {table.MaximumLevel}.";
        }

        if (table.MinimumAccountCredits is not null && accountCredits < table.MinimumAccountCredits)
        {
            return $"You need at least {table.MinimumAccountCredits} credits in your account to sit here.";
        }

        return null;
    }
}
