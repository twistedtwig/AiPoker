using AiPoker.Api.Auth;
using AiPoker.Application.Accounts;
using AiPoker.Application.Common;
using AiPoker.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiPoker.Api.Controllers;

[Route("api/v1/admin")]
[Authorize(Roles = AiPokerClaims.AdminRole)]
public sealed class AdminController : ApiControllerBase
{
    private readonly ICommandDispatcher _dispatcher;

    public AdminController(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>Revoke every token issued to an account and its personas.</summary>
    [HttpPost("accounts/{accountId:guid}/revoke-tokens")]
    public async Task<ActionResult> RevokeAccountTokensAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.ExecuteAsync(new RevokeAccountTokensCommand(User.GetActor(), accountId), cancellationToken);
        return result is CommandResultWithValue<int> revoked ? Ok(new { revoked = revoked.Value }) : FromFailure(result);
    }

    [HttpPost("personas/{personaId:guid}/revoke-tokens")]
    public async Task<ActionResult> RevokePersonaTokensAsync(Guid personaId, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.ExecuteAsync(new RevokePersonaTokensCommand(User.GetActor(), personaId), cancellationToken);
        return result is CommandResultWithValue<int> revoked ? Ok(new { revoked = revoked.Value }) : FromFailure(result);
    }
}
