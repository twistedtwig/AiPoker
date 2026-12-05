using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Accounts.RevokePersonaTokens;

public sealed class RevokePersonaTokensCommandHandler : ICommandHandler<RevokePersonaTokensCommand>
{
    private readonly ITokenRevocationService _tokenRevocationService;

    public RevokePersonaTokensCommandHandler(ITokenRevocationService tokenRevocationService)
    {
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<ICommandResult> ExecuteAsync(RevokePersonaTokensCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin && !command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can revoke tokens.");
        }

        var revoked = await _tokenRevocationService.RevokeForPersonaAsync(command.PersonaId, cancellationToken);
        return new CommandResultWithValue<int>(revoked);
    }
}
