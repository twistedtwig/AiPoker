using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Logging;

namespace AiPoker.Application.Accounts.ChangePassword;

public sealed record ChangePasswordCommand(
    ActorContext Actor,
    [property: SensitiveData] string CurrentPassword,
    [property: SensitiveData] string NewPassword) : ICommand, IOwnAccountCommand;
