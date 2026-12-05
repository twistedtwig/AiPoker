using AiPoker.Api.Auth;
using AiPoker.Application.Accounts.ChangePassword;
using AiPoker.Application.Accounts.CreateAiPersona;
using AiPoker.Application.Accounts.DeactivateAiPersona;
using AiPoker.Application.Accounts.GetAccount;
using AiPoker.Application.Accounts.RegisterAccount;
using AiPoker.Application.Accounts.RotateAiPersonaSecret;
using AiPoker.Application.Common;
using AiPoker.Contracts.Accounts;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiPoker.Api.Controllers;

[Route("api/v1/accounts")]
public sealed class AccountsController : ApiControllerBase
{
    private readonly ICommandDispatcher _dispatcher;

    public AccountsController(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>Register a new account. It starts with 2000 credits and one human persona named after the display name.</summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult> RegisterAsync(RegisterAccountRequest request, CancellationToken cancellationToken)
    {
        var command = new RegisterAccountCommand(Guid.NewGuid(), request.Email, request.DisplayName, request.Password);
        var result = await _dispatcher.ExecuteAsync(command, cancellationToken);
        return result.Success ? StatusCode(StatusCodes.Status201Created, new { accountId = command.AccountId }) : FromFailure(result);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AccountDto>> GetMeAsync(CancellationToken cancellationToken)
    {
        return FromQuery(await _dispatcher.QueryAsync<GetAccountQuery, AccountDto>(new GetAccountQuery(User.GetActor()), cancellationToken));
    }

    [HttpGet("me/actor")]
    [Authorize]
    public ActionResult<CurrentActorDto> GetActor()
    {
        var actor = User.GetActor();
        return Ok(new CurrentActorDto(actor.AccountId, actor.PersonaId, User.Identity?.Name ?? string.Empty, actor.ActorType.ToString(), actor.IsSystemAdmin));
    }

    [HttpPost("me/password")]
    [Authorize]
    public async Task<ActionResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new ChangePasswordCommand(User.GetActor(), request.CurrentPassword, request.NewPassword), cancellationToken));
    }

    /// <summary>Create an AI persona. The response holds its client secret, which is shown only once.</summary>
    [HttpPost("me/personas")]
    [Authorize]
    public async Task<ActionResult<AiPersonaCredentialsDto>> CreateAiPersonaAsync(CreateAiPersonaRequest request, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.ExecuteAsync(new CreateAiPersonaCommand(User.GetActor(), Guid.NewGuid(), request.Name), cancellationToken);
        return FromValueResult<AiPersonaCredentialsDto>(result);
    }

    [HttpPost("me/personas/{personaId:guid}/secret")]
    [Authorize]
    public async Task<ActionResult<AiPersonaCredentialsDto>> RotateAiPersonaSecretAsync(Guid personaId, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.ExecuteAsync(new RotateAiPersonaSecretCommand(User.GetActor(), personaId), cancellationToken);
        return FromValueResult<AiPersonaCredentialsDto>(result);
    }

    [HttpDelete("me/personas/{personaId:guid}")]
    [Authorize]
    public async Task<ActionResult> DeactivateAiPersonaAsync(Guid personaId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new DeactivateAiPersonaCommand(User.GetActor(), personaId), cancellationToken));
    }

    private ActionResult<T> FromValueResult<T>(ICommandResult result)
    {
        return result is CommandResultWithValue<T> valueResult ? Ok(valueResult.Value) : FromFailure(result);
    }
}
