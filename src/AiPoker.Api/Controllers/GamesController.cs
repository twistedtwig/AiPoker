using AiPoker.Api.Auth;
using AiPoker.Application.Common;
using AiPoker.Application.Progression.FindRankings;
using AiPoker.Application.Progression.GetPersonaProfile;
using AiPoker.Application.Tables.FindAreas;
using AiPoker.Application.Tables.FindGameTypes;
using AiPoker.Contracts.Progression;
using AiPoker.Contracts.Tables;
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

    [HttpGet("areas")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<AreaDto>>> FindAreasAsync(CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<FindAreasQuery, AreaList>(new FindAreasQuery(), cancellationToken);
        return result.Success ? Ok(result.Result.Items) : FromFailure(result);
    }

    /// <summary>
    /// Leaderboards. <c>metric</c>: Xp, PercentHandsWon, LargestPot or MostWon. <c>period</c>: AllTime, Year, Month, Week or Day
    /// (the period containing <c>date</c>, today by default). Only hands in XP-earning areas count.
    /// </summary>
    [HttpGet("rankings")]
    [AllowAnonymous]
    public async Task<ActionResult<RankingListDto>> FindRankingsAsync(
        [FromQuery] string metric = RankingMetrics.MostWon,
        [FromQuery] string period = RankingPeriods.AllTime,
        [FromQuery] Guid? gameTypeId = null,
        [FromQuery] Guid? areaId = null,
        [FromQuery] int? minimumLevel = null,
        [FromQuery] int? maximumLevel = null,
        [FromQuery] int? minimumHands = null,
        [FromQuery] DateOnly? date = null,
        [FromQuery] int count = 100,
        CancellationToken cancellationToken = default)
    {
        var query = new FindRankingsQuery(metric, period, gameTypeId, areaId, minimumLevel, maximumLevel, minimumHands, date, count);
        return FromQuery(await _dispatcher.QueryAsync<FindRankingsQuery, RankingListDto>(query, cancellationToken));
    }

    /// <summary>A persona's public profile. XP progress and detailed statistics are included for your own personas only.</summary>
    [HttpGet("personas/{personaId:guid}/profile")]
    [Authorize]
    public async Task<ActionResult<PersonaProfileDto>> GetPersonaProfileAsync(Guid personaId, CancellationToken cancellationToken)
    {
        return FromQuery(await _dispatcher.QueryAsync<GetPersonaProfileQuery, PersonaProfileDto>(new GetPersonaProfileQuery(User.GetActor(), personaId), cancellationToken));
    }
}
