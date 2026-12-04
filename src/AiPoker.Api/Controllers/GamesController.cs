using AiPoker.Application.Common;
using AiPoker.Application.Tables;
using AiPoker.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiPoker.Api.Controllers;

[Route("api/v1")]
public sealed class GamesController : ApiControllerBase
{
    private readonly ICommandDispatcher _dispatcher;

    public GamesController(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpGet("game-types")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<GameTypeDto>>> FindGameTypesAsync(CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<FindGameTypesQuery, GameTypeList>(new FindGameTypesQuery(), cancellationToken);
        return result.Success ? Ok(result.Result.Items) : FromFailure(result);
    }

    [HttpGet("rankings")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<RankingDto>>> FindRankingsAsync(CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<FindRankingsQuery, RankingList>(new FindRankingsQuery(), cancellationToken);
        return result.Success ? Ok(result.Result.Items) : FromFailure(result);
    }
}
