namespace AiPoker.Application.Common;

/// <summary>A command system administrators are allowed to run, e.g. disabling a user.</summary>
public interface ISystemAdminCommand;

/// <summary>A command that only changes the caller's own account (e.g. their password), so system administrators may run it.</summary>
public interface IOwnAccountCommand;
