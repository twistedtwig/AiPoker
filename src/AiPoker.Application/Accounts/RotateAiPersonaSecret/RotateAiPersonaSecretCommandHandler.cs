using AiPoker.Application.Common;
using AiPoker.Contracts.Accounts;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Accounts.RotateAiPersonaSecret;

public sealed class RotateAiPersonaSecretCommandHandler : ICommandHandler<RotateAiPersonaSecretCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IAiClientRegistry _clientRegistry;
    private readonly ITokenRevocationService _tokenRevocationService;

    public RotateAiPersonaSecretCommandHandler(IAppDbContext dbContext, IAiClientRegistry clientRegistry, ITokenRevocationService tokenRevocationService)
    {
        _dbContext = dbContext;
        _clientRegistry = clientRegistry;
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<ICommandResult> ExecuteAsync(RotateAiPersonaSecretCommand command, CancellationToken cancellationToken)
    {
        var persona = await AiPersonaOwnership.GetOwnedActiveAiPersonaAsync(_dbContext, command.Actor, command.PersonaId, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.NotFound, "AI persona not found.");
        }

        var secret = await _clientRegistry.RotateSecretAsync(persona.Id, cancellationToken);
        await _tokenRevocationService.RevokeForPersonaAsync(persona.Id, cancellationToken);
        return new CommandResultWithValue<AiPersonaCredentialsDto>(
            new AiPersonaCredentialsDto(persona.Id, persona.Name, persona.Id.ToString(), secret));
    }
}
