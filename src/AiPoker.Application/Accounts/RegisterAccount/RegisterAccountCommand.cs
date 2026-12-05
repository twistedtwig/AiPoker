using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Logging;

namespace AiPoker.Application.Accounts.RegisterAccount;

public sealed record RegisterAccountCommand(
    Guid AccountId,
    string Email,
    string DisplayName,
    [property: SensitiveData] string Password) : ICommand;
