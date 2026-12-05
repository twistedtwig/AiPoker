using AiPoker.Application.Common;
using AiPoker.Domain;
using AutoValidator.Impl;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Accounts;

public sealed record RegisterAccountCommand(
    Guid AccountId,
    string Email,
    string DisplayName,
    [property: SensitiveData] string Password) : ICommand;

public sealed class RegisterAccountCommandProfile : ClassValidationProfile
{
    public RegisterAccountCommandProfile()
    {
        CreateMap<RegisterAccountCommand>()
            .ForMember(command => command.AccountId, (accountId, validator) => validator.IsNotEmpty(accountId, null))
            .ForMember(command => command.Email, (email, validator) => validator.IsEmailAddress(email, null))
            .ForMember(command => command.DisplayName, (name, validator) => validator.LengthBetween(name, 3, 30, null))
            .ForMember(command => command.Password, password => PasswordRules.IsStrong(password), PasswordRules.Description);
    }
}

public sealed class RegisterAccountCommandHandler : ICommandHandler<RegisterAccountCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IIdentityService _identityService;
    private readonly TimeProvider _timeProvider;

    public RegisterAccountCommandHandler(IAppDbContext dbContext, IIdentityService identityService, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _identityService = identityService;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RegisterAccountCommand command, CancellationToken cancellationToken)
    {
        if (await _identityService.EmailExistsAsync(command.Email, cancellationToken))
        {
            return Results.Failure(FailureKind.Conflict, "An account with this email already exists.", "email");
        }

        var displayName = command.DisplayName.Trim();
        if (await _dbContext.Personas.AnyAsync(persona => persona.Name == displayName, cancellationToken))
        {
            return Results.Failure(FailureKind.Conflict, "That name is already taken.", "displayName");
        }

        var now = _timeProvider.GetUtcNow();
        var account = new Account { Id = command.AccountId, DisplayName = displayName, CreatedUtc = now };
        var humanPersona = new Persona
        {
            Id = Guid.NewGuid(),
            AccountId = account.Id,
            Name = displayName,
            Type = PersonaType.Human,
            CreatedUtc = now,
        };
        var grant = account.GrantCredits(Guid.NewGuid(), Account.RegistrationCredits, CreditTransactionType.Registration, now);

        _dbContext.Accounts.Add(account);
        _dbContext.Personas.Add(humanPersona);
        _dbContext.CreditTransactions.Add(grant);

        var errors = await _identityService.CreateUserAsync(account.Id, command.Email, command.Password, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.Invalid(BuildValidation("password", errors));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new CommandResultWithGuidId(true, account.Id);
    }

    private static AutoValidator.Models.ValidationResult BuildValidation(string property, IReadOnlyList<string> errors)
    {
        var validation = new AutoValidator.Models.ValidationResult();
        foreach (var error in errors)
        {
            validation.AddError(property, error);
        }

        return validation;
    }
}
