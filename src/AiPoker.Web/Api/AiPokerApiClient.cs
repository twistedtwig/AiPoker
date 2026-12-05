using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using AiPoker.Contracts;
using AiPoker.Contracts.Accounts;
using AiPoker.Contracts.Admin;
using AiPoker.Contracts.Progression;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;
using AiPoker.Web.Authentication;

namespace AiPoker.Web.Api;

/// <summary>
/// Typed client for the AI Poker REST API. Each request carries the signed-in user's bearer token, fetched (and
/// refreshed when needed) from <see cref="IAccessTokenProvider"/>, so it works inside interactive circuits.
/// </summary>
public sealed class AiPokerApiClient : IAiPokerApiClient
{
    private const string Prefix = ApiPaths.Prefix;

    private readonly HttpClient _httpClient;
    private readonly IAccessTokenProvider _accessTokenProvider;
    private readonly ILogger<AiPokerApiClient> _logger;

    public AiPokerApiClient(HttpClient httpClient, IAccessTokenProvider accessTokenProvider, ILogger<AiPokerApiClient> logger)
    {
        _httpClient = httpClient;
        _accessTokenProvider = accessTokenProvider;
        _logger = logger;
    }

    public Task<ApiResult<IReadOnlyList<GameTypeDto>>> FindGameTypesAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<IReadOnlyList<GameTypeDto>>(HttpMethod.Get, $"{Prefix}/game-types", null, authenticate: false, cancellationToken);
    }

    public Task<ApiResult<RankingListDto>> FindRankingsAsync(RankingQuery query, CancellationToken cancellationToken = default)
    {
        return SendAsync<RankingListDto>(HttpMethod.Get, ApiPaths.Rankings(query), null, authenticate: false, cancellationToken);
    }

    public Task<ApiResult<IReadOnlyList<AreaDto>>> FindAreasAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<IReadOnlyList<AreaDto>>(HttpMethod.Get, $"{Prefix}/areas", null, authenticate: false, cancellationToken);
    }

    public Task<ApiResult<PersonaProfileDto>> GetPersonaProfileAsync(Guid personaId, CancellationToken cancellationToken = default)
    {
        return SendAsync<PersonaProfileDto>(HttpMethod.Get, $"{Prefix}/personas/{personaId}/profile", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<IReadOnlyList<TableSummaryDto>>> FindOpenTablesAsync(Guid? gameTypeId = null, CancellationToken cancellationToken = default)
    {
        var path = gameTypeId is null ? $"{Prefix}/tables" : $"{Prefix}/tables?gameTypeId={gameTypeId}";
        return SendAsync<IReadOnlyList<TableSummaryDto>>(HttpMethod.Get, path, null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> RegisterAsync(RegisterAccountRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/accounts", request, authenticate: false, cancellationToken);
    }

    public Task<ApiResult<AccountDto>> GetAccountAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<AccountDto>(HttpMethod.Get, $"{Prefix}/accounts/me", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<CurrentActorDto>> GetCurrentActorAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<CurrentActorDto>(HttpMethod.Get, $"{Prefix}/accounts/me/actor", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/accounts/me/password", request, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<AiPersonaCredentialsDto>> CreateAiPersonaAsync(CreateAiPersonaRequest request, CancellationToken cancellationToken = default)
    {
        return SendAsync<AiPersonaCredentialsDto>(HttpMethod.Post, $"{Prefix}/accounts/me/personas", request, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<AiPersonaCredentialsDto>> RotateAiPersonaSecretAsync(Guid personaId, CancellationToken cancellationToken = default)
    {
        return SendAsync<AiPersonaCredentialsDto>(HttpMethod.Post, $"{Prefix}/accounts/me/personas/{personaId}/secret", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> DeactivateAiPersonaAsync(Guid personaId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Delete, $"{Prefix}/accounts/me/personas/{personaId}", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<TableDetailDto>> JoinTableAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        return SendAsync<TableDetailDto>(HttpMethod.Post, $"{Prefix}/tables/{tableId}/join", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<TableDetailDto>> GetTableAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        return SendAsync<TableDetailDto>(HttpMethod.Get, $"{Prefix}/tables/{tableId}", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> TakeSeatAsync(Guid tableId, int seatNumber, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/tables/{tableId}/seats", new TakeSeatRequest(seatNumber), authenticate: true, cancellationToken);
    }

    public Task<ApiResult> BuyInAsync(Guid tableId, long amount, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/tables/{tableId}/buy-in", new BuyInRequest(amount), authenticate: true, cancellationToken);
    }

    public Task<ApiResult> SitInAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/tables/{tableId}/sit-in", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> SitOutAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/tables/{tableId}/sit-out", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> StandUpAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/tables/{tableId}/stand-up", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> LeaveTableAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/tables/{tableId}/leave", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> ActAsync(Guid tableId, PlayerActionType actionType, long amount, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/tables/{tableId}/actions", new PlayerActionRequest(actionType, amount), authenticate: true, cancellationToken);
    }

    public Task<ApiResult<PagedResult<AccountAdminSummaryDto>>> FindAdminAccountsAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return SendAsync<PagedResult<AccountAdminSummaryDto>>(HttpMethod.Get, ApiPaths.AdminAccounts(search, page, pageSize), null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<AccountAdminDetailDto>> GetAdminAccountAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        return SendAsync<AccountAdminDetailDto>(HttpMethod.Get, $"{Prefix}/admin/accounts/{accountId}", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> DisableAccountAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/admin/accounts/{accountId}/disable", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> EnableAccountAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/admin/accounts/{accountId}/enable", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<BackgroundJobOverviewDto>> GetJobOverviewAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<BackgroundJobOverviewDto>(HttpMethod.Get, $"{Prefix}/admin/jobs/overview", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult<PagedResult<BackgroundJobDto>>> FindJobsAsync(string? status, string? jobType, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return SendAsync<PagedResult<BackgroundJobDto>>(HttpMethod.Get, ApiPaths.AdminJobs(status, jobType, page, pageSize), null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> RetryJobAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/admin/jobs/{jobId}/retry", null, authenticate: true, cancellationToken);
    }

    public Task<ApiResult> CancelJobAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        return SendAsync(HttpMethod.Post, $"{Prefix}/admin/jobs/{jobId}/cancel", null, authenticate: true, cancellationToken);
    }

    private async Task<ApiResult> SendAsync(HttpMethod method, string path, object? body, bool authenticate, CancellationToken cancellationToken)
    {
        var outcome = await ExchangeAsync(method, path, body, authenticate, cancellationToken);
        if (outcome.Failure is not null)
        {
            return ApiResult.Failed(outcome.StatusCode, outcome.Failure);
        }

        outcome.Response!.Dispose();
        return ApiResult.Succeeded(outcome.StatusCode);
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, object? body, bool authenticate, CancellationToken cancellationToken)
    {
        var outcome = await ExchangeAsync(method, path, body, authenticate, cancellationToken);
        if (outcome.Failure is not null)
        {
            return ApiResult<T>.Failed(outcome.StatusCode, outcome.Failure);
        }

        using var response = outcome.Response!;
        try
        {
            var value = await response.Content.ReadFromJsonAsync<T>(ApiJson.Options, cancellationToken);
            return value is null
                ? ApiResult<T>.Failed(response.StatusCode, ApiResult.CreateValidation("The server returned an empty response."))
                : ApiResult<T>.Succeeded(value, response.StatusCode);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "Could not read the response of {Method} {Path}", method, path);
            return ApiResult<T>.Failed(response.StatusCode, ApiResult.CreateValidation("The server returned a response that could not be read."));
        }
    }

    private async Task<ExchangeOutcome> ExchangeAsync(HttpMethod method, string path, object? body, bool authenticate, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: ApiJson.Options);
        }

        if (authenticate)
        {
            var accessToken = await _accessTokenProvider.GetAccessTokenAsync(cancellationToken);
            if (accessToken is null)
            {
                return new ExchangeOutcome(HttpStatusCode.Unauthorized, null, ApiResult.CreateValidation(MessageForStatus(HttpStatusCode.Unauthorized)));
            }

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Could not reach the API for {Method} {Path}", method, path);
            return new ExchangeOutcome(HttpStatusCode.ServiceUnavailable, null, ApiResult.CreateValidation("The AI Poker API could not be reached. Please try again shortly."));
        }

        if (response.IsSuccessStatusCode)
        {
            return new ExchangeOutcome(response.StatusCode, response, null);
        }

        using (response)
        {
            return new ExchangeOutcome(response.StatusCode, null, await ReadFailureAsync(response, cancellationToken));
        }
    }

    private async Task<ValidationResponse> ReadFailureAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var isJson = response.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
        if (response.StatusCode == HttpStatusCode.Unauthorized || !isJson)
        {
            return ApiResult.CreateValidation(MessageForStatus(response.StatusCode));
        }

        try
        {
            var validation = await response.Content.ReadFromJsonAsync<ValidationResponse>(ApiJson.Options, cancellationToken);
            return validation?.Errors is { Count: > 0 }
                ? validation with { Success = false }
                : ApiResult.CreateValidation(MessageForStatus(response.StatusCode));
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "Could not read the error response ({StatusCode}).", (int)response.StatusCode);
            return ApiResult.CreateValidation(MessageForStatus(response.StatusCode));
        }
    }

    private static string MessageForStatus(HttpStatusCode statusCode)
    {
        return statusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session has expired. Please sign in again.",
            HttpStatusCode.Forbidden => "You are not allowed to do that.",
            HttpStatusCode.NotFound => "That could not be found.",
            HttpStatusCode.Conflict => "That conflicts with the current state. Please try again.",
            _ => $"The request failed ({(int)statusCode}).",
        };
    }

    private sealed record ExchangeOutcome(HttpStatusCode StatusCode, HttpResponseMessage? Response, ValidationResponse? Failure);
}
