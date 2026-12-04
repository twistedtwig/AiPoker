using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain;
using AutoValidator.Impl;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Accounts;

public sealed record CreateAiPersonaCommand(ActorContext Actor, Guid PersonaId, string Name) : ICommand;

public sealed class CreateAiPersonaCommandProfile : ClassValidationProfile
{
    public CreateAiPersonaCommandProfile()
    {
        CreateMap<CreateAiPersonaCommand>()
            .ForMember(command => command.PersonaId, (personaId, validator) => validator.IsNotEmpty(personaId, null))
            .ForMember(command => command.Name, (name, validator) => validator.LengthBetween(name, 3, 30, null));
    }
}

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

public sealed record RotateAiPersonaSecretCommand(ActorContext Actor, Guid PersonaId) : ICommand;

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

public sealed record DeactivateAiPersonaCommand(ActorContext Actor, Guid PersonaId) : ICommand;

public sealed class DeactivateAiPersonaCommandHandler : ICommandHandler<DeactivateAiPersonaCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IAiClientRegistry _clientRegistry;
    private readonly ITokenRevocationService _tokenRevocationService;

    public DeactivateAiPersonaCommandHandler(IAppDbContext dbContext, IAiClientRegistry clientRegistry, ITokenRevocationService tokenRevocationService)
    {
        _dbContext = dbContext;
        _clientRegistry = clientRegistry;
        _tokenRevocationService = tokenRevocationService;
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
        return Results.Success();
    }
}

internal static class AiPersonaOwnership
{
    public static async Task<Persona?> GetOwnedActiveAiPersonaAsync(IAppDbContext dbContext, ActorContext actor, Guid personaId, CancellationToken cancellationToken)
    {
        if (actor.ActorType != ActorType.Human)
        {
            return null;
        }

        return await dbContext.Personas.SingleOrDefaultAsync(
            persona => persona.Id == personaId && persona.AccountId == actor.AccountId && persona.Type == PersonaType.Ai && persona.IsActive,
            cancellationToken);
    }
}
