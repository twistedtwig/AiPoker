using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Accounts.RevokeAccountTokens;

public sealed class RevokeAccountTokensCommandHandler : ICommandHandler<RevokeAccountTokensCommand>
{
    private readonly ITokenRevocationService _tokenRevocationService;

    public RevokeAccountTokensCommandHandler(ITokenRevocationService tokenRevocationService)
    {
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<ICommandResult> ExecuteAsync(RevokeAccountTokensCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin && !command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can revoke tokens.");
        }

        var revoked = await _tokenRevocationService.RevokeForAccountAsync(command.AccountId, cancellationToken);
        return new CommandResultWithValue<int>(revoked);
    }
}
