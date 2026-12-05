using AiPoker.Contracts.Accounts;
using AiPoker.Contracts.Admin;
using AiPoker.Contracts.Progression;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;

namespace AiPoker.Web.Api;

public interface IAiPokerApiClient
{
    Task<ApiResult<IReadOnlyList<GameTypeDto>>> FindGameTypesAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<RankingListDto>> FindRankingsAsync(RankingQuery query, CancellationToken cancellationToken = default);

    Task<ApiResult<IReadOnlyList<AreaDto>>> FindAreasAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<PersonaProfileDto>> GetPersonaProfileAsync(Guid personaId, CancellationToken cancellationToken = default);

    Task<ApiResult<IReadOnlyList<TableSummaryDto>>> FindOpenTablesAsync(Guid? gameTypeId = null, CancellationToken cancellationToken = default);

    Task<ApiResult> RegisterAsync(RegisterAccountRequest request, CancellationToken cancellationToken = default);

    Task<ApiResult<AccountDto>> GetAccountAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<CurrentActorDto>> GetCurrentActorAsync(CancellationToken cancellationToken = default);

    Task<ApiResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);

    Task<ApiResult<AiPersonaCredentialsDto>> CreateAiPersonaAsync(CreateAiPersonaRequest request, CancellationToken cancellationToken = default);

    Task<ApiResult<AiPersonaCredentialsDto>> RotateAiPersonaSecretAsync(Guid personaId, CancellationToken cancellationToken = default);

    Task<ApiResult> DeactivateAiPersonaAsync(Guid personaId, CancellationToken cancellationToken = default);

    Task<ApiResult<TableDetailDto>> JoinTableAsync(Guid tableId, CancellationToken cancellationToken = default);

    Task<ApiResult<TableDetailDto>> GetTableAsync(Guid tableId, CancellationToken cancellationToken = default);

    Task<ApiResult> TakeSeatAsync(Guid tableId, int seatNumber, CancellationToken cancellationToken = default);

    Task<ApiResult> BuyInAsync(Guid tableId, long amount, CancellationToken cancellationToken = default);

    Task<ApiResult> SitInAsync(Guid tableId, CancellationToken cancellationToken = default);

    Task<ApiResult> SitOutAsync(Guid tableId, CancellationToken cancellationToken = default);

    Task<ApiResult> StandUpAsync(Guid tableId, CancellationToken cancellationToken = default);

    Task<ApiResult> LeaveTableAsync(Guid tableId, CancellationToken cancellationToken = default);

    Task<ApiResult> ActAsync(Guid tableId, PlayerActionType actionType, long amount, CancellationToken cancellationToken = default);

    Task<ApiResult<PagedResult<AccountAdminSummaryDto>>> FindAdminAccountsAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ApiResult<AccountAdminDetailDto>> GetAdminAccountAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task<ApiResult> DisableAccountAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task<ApiResult> EnableAccountAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task<ApiResult<BackgroundJobOverviewDto>> GetJobOverviewAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<PagedResult<BackgroundJobDto>>> FindJobsAsync(string? status, string? jobType, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<ApiResult> RetryJobAsync(Guid jobId, CancellationToken cancellationToken = default);

    Task<ApiResult> CancelJobAsync(Guid jobId, CancellationToken cancellationToken = default);
}
