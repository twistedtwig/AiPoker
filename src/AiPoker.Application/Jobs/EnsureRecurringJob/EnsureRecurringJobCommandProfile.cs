using AutoValidator.Impl;

namespace AiPoker.Application.Jobs.EnsureRecurringJob;

public sealed class EnsureRecurringJobCommandProfile : ClassValidationProfile
{
    public EnsureRecurringJobCommandProfile()
    {
        CreateMap<EnsureRecurringJobCommand>()
            .ForMember(command => command.Name, (name, validator) => validator.LengthBetween(name, 3, 100, null))
            .ForMember(command => command.JobType, (jobType, validator) => validator.LengthBetween(jobType, 3, 100, null))
            .ForMember(command => command.CronExpression, expression => IsValidCron(expression), "Not a valid cron expression.");
    }

    private static bool IsValidCron(string expression)
    {
        try
        {
            Cronos.CronExpression.Parse(expression);
            return true;
        }
        catch (Cronos.CronFormatException)
        {
            return false;
        }
    }
}
