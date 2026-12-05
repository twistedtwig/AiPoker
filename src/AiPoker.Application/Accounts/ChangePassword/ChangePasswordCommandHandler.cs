using AiPoker.Application.Common;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Accounts.ChangePassword;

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
