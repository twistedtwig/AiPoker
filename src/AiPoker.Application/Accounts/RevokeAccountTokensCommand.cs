using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Accounts;

/// <summary>Admin action: every token issued to the account (website and all its AI personas) stops working.</summary>
public sealed record RevokeAccountTokensCommand(ActorContext Actor, Guid AccountId) : ICommand;

public sealed class RevokeAccountTokensCommandHandler : ICommandHandler<RevokeAccountTokensCommand>
{
    private readonly ITokenRevocationService _tokenRevocationService;

    public RevokeAccountTokensCommandHandler(ITokenRevocationService tokenRevocationService)
    {
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<ICommandResult> ExecuteAsync(RevokeAccountTokensCommand command, CancellationToken cancellationToken)
    {
        var revoked = await _tokenRevocationService.RevokeForAccountAsync(command.AccountId, cancellationToken);
        return new CommandResultWithValue<int>(revoked);
    }
}

public sealed record RevokePersonaTokensCommand(ActorContext Actor, Guid PersonaId) : ICommand;

public sealed class RevokePersonaTokensCommandHandler : ICommandHandler<RevokePersonaTokensCommand>
{
    private readonly ITokenRevocationService _tokenRevocationService;

    public RevokePersonaTokensCommandHandler(ITokenRevocationService tokenRevocationService)
    {
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<ICommandResult> ExecuteAsync(RevokePersonaTokensCommand command, CancellationToken cancellationToken)
    {
        var revoked = await _tokenRevocationService.RevokeForPersonaAsync(command.PersonaId, cancellationToken);
        return new CommandResultWithValue<int>(revoked);
    }
}
