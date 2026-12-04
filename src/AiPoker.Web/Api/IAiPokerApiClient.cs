using AiPoker.Contracts;
using AiPoker.Games.Abstractions;

namespace AiPoker.Web.Api;

public interface IAiPokerApiClient
{
    Task<ApiResult<IReadOnlyList<GameTypeDto>>> FindGameTypesAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<IReadOnlyList<RankingDto>>> FindRankingsAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<IReadOnlyList<TableSummaryDto>>> FindOpenTablesAsync(Guid? gameTypeId = null, CancellationToken cancellationToken = default);

    Task<ApiResult> RegisterAsync(RegisterAccountRequest request, CancellationToken cancellationToken = default);

    Task<ApiResult<AccountDto>> GetAccountAsync(CancellationToken cancellationToken = default);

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
}
