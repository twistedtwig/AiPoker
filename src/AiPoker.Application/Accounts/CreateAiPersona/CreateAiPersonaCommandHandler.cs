using AiPoker.Application.Common;
using AiPoker.Contracts.Accounts;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Accounts.CreateAiPersona;

public sealed class CreateAiPersonaCommandHandler : ICommandHandler<CreateAiPersonaCommand>
{
    public const int MaximumAiPersonasPerAccount = 10;

    private readonly IAppDbContext _dbContext;
    private readonly IAiClientRegistry _clientRegistry;
    private readonly TimeProvider _timeProvider;

    public CreateAiPersonaCommandHandler(IAppDbContext dbContext, IAiClientRegistry clientRegistry, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _clientRegistry = clientRegistry;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(CreateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        if (command.Actor.ActorType != ActorType.Human)
        {
            return Results.Failure(FailureKind.Forbidden, "AI personas can only be created by the account holder.");
        }

        var name = command.Name.Trim();
        if (await _dbContext.Personas.AnyAsync(persona => persona.Name == name, cancellationToken))
        {
            return Results.Failure(FailureKind.Conflict, "That name is already taken.", "name");
        }

        var aiCount = await _dbContext.Personas.CountAsync(
            persona => persona.AccountId == command.Actor.AccountId && persona.Type == PersonaType.Ai && persona.IsActive,
            cancellationToken);
        if (aiCount >= MaximumAiPersonasPerAccount)
        {
            return Results.Failure(FailureKind.Conflict, $"An account can have at most {MaximumAiPersonasPerAccount} active AI personas.");
        }

        _dbContext.Personas.Add(new Persona
        {
            Id = command.PersonaId,
            AccountId = command.Actor.AccountId,
            Name = name,
            Type = PersonaType.Ai,
            CreatedUtc = _timeProvider.GetUtcNow(),
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        var secret = await _clientRegistry.CreateClientAsync(command.PersonaId, name, cancellationToken);
        return new CommandResultWithValue<AiPersonaCredentialsDto>(
            new AiPersonaCredentialsDto(command.PersonaId, name, command.PersonaId.ToString(), secret));
    }
}
