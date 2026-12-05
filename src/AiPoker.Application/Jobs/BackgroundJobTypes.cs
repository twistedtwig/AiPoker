namespace AiPoker.Application.Jobs;

/// <summary>The names jobs are stored under. Changing a name orphans jobs already stored with the old one.</summary>
public static class BackgroundJobTypes
{
    public const string CalculateHandStatistics = "CalculateHandStatistics";
    public const string RollUpPersonaStatistics = "RollUpPersonaStatistics";
    public const string ProcessTableSession = "ProcessTableSession";
    public const string RecalculateCurrentXp = "RecalculateCurrentXp";
    public const string RebuildPersonaStatistics = "RebuildPersonaStatistics";
    public const string PurgeCompletedJobs = "PurgeCompletedJobs";
}
