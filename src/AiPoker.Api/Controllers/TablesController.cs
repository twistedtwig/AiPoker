using AiPoker.Api.Auth;
using AiPoker.Api.Realtime;
using AiPoker.Application.Common;
using AiPoker.Application.Tables.BuyIn;
using AiPoker.Application.Tables.FindOpenTables;
using AiPoker.Application.Tables.GetTableDetail;
using AiPoker.Application.Tables.JoinTable;
using AiPoker.Application.Tables.LeaveTable;
using AiPoker.Application.Tables.MakePlayerAction;
using AiPoker.Application.Tables.SitIn;
using AiPoker.Application.Tables.SitOut;
using AiPoker.Application.Tables.StandUp;
using AiPoker.Application.Tables.TakeSeat;
using AiPoker.Contracts.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiPoker.Api.Controllers;

[Route("api/v1/tables")]
[Authorize]
public sealed class TablesController : ApiControllerBase
{
    private readonly ICommandDispatcher _dispatcher;
    private readonly TableSubscriptions _subscriptions;

    public TablesController(ICommandDispatcher dispatcher, TableSubscriptions subscriptions)
    {
        _dispatcher = dispatcher;
        _subscriptions = subscriptions;
    }

    /// <summary>Open public tables with lobby-level information only.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TableSummaryDto>>> FindOpenTablesAsync([FromQuery] Guid? gameTypeId, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<FindOpenTablesQuery, TableSummaryList>(new FindOpenTablesQuery(gameTypeId, User.GetActor()), cancellationToken);
        return result.Success ? Ok(result.Result.Items) : FromFailure(result);
    }

    /// <summary>Join (observe) a table. Returns the seats and the current hand as you are allowed to see it.</summary>
    [HttpPost("{tableId:guid}/join")]
    public async Task<ActionResult<TableDetailDto>> JoinAsync(Guid tableId, CancellationToken cancellationToken)
    {
        var result = await _dispatcher.ExecuteAsync(new JoinTableCommand(User.GetActor(), tableId), cancellationToken);
        return result.Success ? await GetDetailAsync(tableId, cancellationToken) : FromFailure(result);
    }

    [HttpGet("{tableId:guid}")]
    public async Task<ActionResult<TableDetailDto>> GetDetailAsync(Guid tableId, CancellationToken cancellationToken)
    {
        return FromQuery(await _dispatcher.QueryAsync<GetTableDetailQuery, TableDetailDto>(new GetTableDetailQuery(User.GetActor(), tableId), cancellationToken));
    }

    [HttpPost("{tableId:guid}/seats")]
    public async Task<ActionResult> TakeSeatAsync(Guid tableId, TakeSeatRequest request, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new TakeSeatCommand(User.GetActor(), tableId, request.SeatNumber), cancellationToken));
    }

    [HttpPost("{tableId:guid}/buy-in")]
    public async Task<ActionResult> BuyInAsync(Guid tableId, BuyInRequest request, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new BuyInCommand(User.GetActor(), tableId, request.Amount), cancellationToken));
    }

    /// <summary>Be dealt into hands from the next one.</summary>
    [HttpPost("{tableId:guid}/sit-in")]
    public async Task<ActionResult> SitInAsync(Guid tableId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new SitInCommand(User.GetActor(), tableId), cancellationToken));
    }

    /// <summary>Stop being dealt into the following hands but keep the seat.</summary>
    [HttpPost("{tableId:guid}/sit-out")]
    public async Task<ActionResult> SitOutAsync(Guid tableId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new SitOutCommand(User.GetActor(), tableId), cancellationToken));
    }

    [HttpPost("{tableId:guid}/stand-up")]
    public async Task<ActionResult> StandUpAsync(Guid tableId, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new StandUpCommand(User.GetActor(), tableId), cancellationToken));
    }

    [HttpPost("{tableId:guid}/leave")]
    public async Task<ActionResult> LeaveAsync(Guid tableId, CancellationToken cancellationToken)
    {
        var actor = User.GetActor();
        var result = await _dispatcher.ExecuteAsync(new LeaveTableCommand(actor, tableId), cancellationToken);
        if (result.Success)
        {
            await _subscriptions.RemovePersonaFromTableAsync(actor.PersonaId, tableId, cancellationToken);
        }

        return FromCommand(result);
    }

    /// <summary>Fold, check, call, bet or raise. Amount is the total to bet/raise to (ignored for fixed limit).</summary>
    [HttpPost("{tableId:guid}/actions")]
    public async Task<ActionResult> ActAsync(Guid tableId, PlayerActionRequest request, CancellationToken cancellationToken)
    {
        return FromCommand(await _dispatcher.ExecuteAsync(new MakePlayerActionCommand(User.GetActor(), tableId, request.ActionType, request.Amount), cancellationToken));
    }
}
