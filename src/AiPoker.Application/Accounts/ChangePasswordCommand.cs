using AiPoker.Application.Common;
using AiPoker.Domain;
using AutoValidator.Impl;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Accounts;

public sealed record ChangePasswordCommand(
    ActorContext Actor,
    [property: SensitiveData] string CurrentPassword,
    [property: SensitiveData] string NewPassword) : ICommand, IOwnAccountCommand;

public sealed class ChangePasswordCommandProfile : ClassValidationProfile
{
    public ChangePasswordCommandProfile()
    {
        CreateMap<ChangePasswordCommand>()
            .ForMember(command => command.CurrentPassword, (password, validator) => validator.NotNullOrEmpty(password, null))
            .ForMember(command => command.NewPassword, password => PasswordRules.IsStrong(password), PasswordRules.Description);
    }
}

public sealed class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand>
{
    private readonly IIdentityService _identityService;

    public ChangePasswordCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<ICommandResult> ExecuteAsync(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.ActorType != ActorType.Human)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the account holder can change the password.");
        }

        var errors = await _identityService.ChangePasswordAsync(command.Actor.AccountId, command.CurrentPassword, command.NewPassword, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.Failure(FailureKind.Invalid, string.Join(" ", errors), "password");
        }

        return Results.Success();
    }
}
