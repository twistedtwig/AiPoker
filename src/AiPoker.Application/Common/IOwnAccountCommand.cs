namespace AiPoker.Application.Common;

/// <summary>A command that only changes the caller's own account (e.g. their password), so system administrators may run it.</summary>
public interface IOwnAccountCommand;
