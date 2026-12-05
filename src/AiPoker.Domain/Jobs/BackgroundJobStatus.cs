namespace AiPoker.Domain.Jobs;

public enum BackgroundJobStatus
{
    Scheduled = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4,
}
