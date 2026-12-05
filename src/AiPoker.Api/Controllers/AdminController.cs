using AiPoker.Api.Auth;
using AiPoker.Application.Accounts.RevokeAccountTokens;
using AiPoker.Application.Accounts.RevokePersonaTokens;
using AiPoker.Application.Admin.DisableAccount;
using AiPoker.Application.Admin.EnableAccount;
using AiPoker.Application.Admin.FindAccounts;
using AiPoker.Application.Admin.GetAccountAdminDetail;
using AiPoker.Application.Common;
using AiPoker.Application.Jobs.CancelBackgroundJob;
using AiPoker.Application.Jobs.FindBackgroundJobs;
using AiPoker.Application.Jobs.GetBackgroundJobOverview;
using AiPoker.Application.Jobs.RetryBackgroundJob;
using AiPoker.Contracts.Admin;
using AiPoker.Domain.Jobs;
using AiPoker.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiPoker.Api.Controllers;

/// <summary>The system administration area. Only system administrators can call these endpoints.</summary>
[Route("api/v1/admin")]
[Authorize(Roles = AiPokerClaims.SystemAdminRole)]
public sealed class AdminController : ApiControllerBase
{
    private readonly ICommandDispatcher _dispatcher;

    public AdminController(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpGet("accounts")]
    public async Task<ActionResult<PagedResult<AccountAdminSummaryDto>>> FindAccountsAsync(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = new FindAccountsQuery(User.GetActor(), search, page, pageSize);
        return FromQuery(await _dispatcher.QueryAsync<FindAccountsQuery, PagedResult<AccountAdminSummaryDto>>(query, cancellationToken));
    }

    [HttpGet("accounts/{accountId:guid}")]
    public async Task<ActionResult<AccountAdminDetailDto>> GetAccountAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var query = new GetAccountAdminDetailQuery(User.GetActor(), accountId);
        return FromQuery(await _dispatcher.QueryAsync<GetAccountAdminDetailQuery, AccountAdminDetailDto>(query, cancellationToken));
    }

    /// <summary>Disable an account: it cannot sign in, its tokens are revoked and its personas leave their tables.</summary>
    [HttpPost("accounts/{accountId:guid}/disable")]
    public async Task<ActionResult> DisableAccountAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new DisableAccountCommand(User.GetActor(), accountId), cancellationToken));
    }

    [HttpPost("accounts/{accountId:guid}/enable")]
    public async Task<ActionResult> EnableAccountAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new EnableAccountCommand(User.GetActor(), accountId), cancellationToken));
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

    [HttpGet("jobs/overview")]
    public async Task<ActionResult<BackgroundJobOverviewDto>> GetJobOverviewAsync(CancellationToken cancellationToken)
    {
        return FromQuery(await _dispatcher.QueryAsync<GetBackgroundJobOverviewQuery, BackgroundJobOverviewDto>(new GetBackgroundJobOverviewQuery(User.GetActor()), cancellationToken));
    }

    /// <summary>Jobs, optionally filtered by status (Scheduled, Running, Succeeded, Failed, Cancelled) and job type.</summary>
    [HttpGet("jobs")]
    public async Task<ActionResult<PagedResult<BackgroundJobDto>>> FindJobsAsync(
        [FromQuery] BackgroundJobStatus? status = null,
        [FromQuery] string? jobType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = new FindBackgroundJobsQuery(User.GetActor(), status, jobType, page, pageSize);
        return FromQuery(await _dispatcher.QueryAsync<FindBackgroundJobsQuery, PagedResult<BackgroundJobDto>>(query, cancellationToken));
    }

    [HttpPost("jobs/{jobId:guid}/retry")]
    public async Task<ActionResult> RetryJobAsync(Guid jobId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new RetryBackgroundJobCommand(User.GetActor(), jobId), cancellationToken));
    }

    [HttpPost("jobs/{jobId:guid}/cancel")]
    public async Task<ActionResult> CancelJobAsync(Guid jobId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new CancelBackgroundJobCommand(User.GetActor(), jobId), cancellationToken));
    }
}
