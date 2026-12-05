using AiPoker.Application.Common;
using AiPoker.Application.Tables;
using AiPoker.Application.Tables.StandUp;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Accounts.DeactivateAiPersona;

/// <summary>
/// Deactivates the persona, deletes its client and revokes its tokens, then stands it up from every table (after the
/// current hand when it is dealt in) so its chips return to the account.
/// </summary>
public sealed class DeactivateAiPersonaCommandHandler : ICommandHandler<DeactivateAiPersonaCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IAiClientRegistry _clientRegistry;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public DeactivateAiPersonaCommandHandler(
        IAppDbContext dbContext,
        IAiClientRegistry clientRegistry,
        ITokenRevocationService tokenRevocationService,
        TableWorkflow workflow,
        ITableLockProvider lockProvider)
    {
        _dbContext = dbContext;
        _clientRegistry = clientRegistry;
        _tokenRevocationService = tokenRevocationService;
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(DeactivateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var persona = await AiPersonaOwnership.GetOwnedActiveAiPersonaAsync(_dbContext, command.Actor, command.PersonaId, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.NotFound, "AI persona not found.");
        }

        persona.IsActive = false;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _clientRegistry.DeleteClientAsync(persona.Id, cancellationToken);
        await _tokenRevocationService.RevokeForPersonaAsync(persona.Id, cancellationToken);

        var personaId = persona.Id;
        await StandUpCommandHandler.StandUpEverywhereAsync(_dbContext, _workflow, _lockProvider, seat => seat.PersonaId == personaId, cancellationToken);
        return Results.Success();
    }
}
