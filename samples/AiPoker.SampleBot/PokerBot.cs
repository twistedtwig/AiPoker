using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiPoker.Contracts.Accounts;
using AiPoker.Contracts.Realtime;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.SampleBot;

/// <summary>
/// The whole AI flow: get a token with client credentials, find and join a table, take a seat, buy in, sit in, then
/// react to pushed events. The bot never polls; it acts when told it is its turn.
/// </summary>
public sealed class PokerBot : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly BotOptions _options;
    private readonly HttpClient _tokenClient;
    private readonly BotTokenProvider _tokenProvider;
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _actionLock = new(1, 1);
    private HubConnection? _hub;
    private Guid _tableId;
    private int _mySeatNumber;

    public PokerBot(BotOptions options)
    {
        _options = options;
        var baseAddress = new Uri(options.ApiBaseUrl);
        _tokenClient = new HttpClient { BaseAddress = baseAddress };
        _tokenProvider = new BotTokenProvider(_tokenClient, options, TimeProvider.System);
        _httpClient = new HttpClient(new BearerTokenHandler(_tokenProvider, new HttpClientHandler())) { BaseAddress = baseAddress };
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var actor = await _httpClient.GetFromJsonAsync<CurrentActorDto>("api/v1/accounts/me/actor", JsonOptions, cancellationToken);
        Console.WriteLine($"Signed in as {actor!.PersonaName} ({actor.ActorType}).");

        _tableId = _options.TableId ?? await GetTableWithFreeSeatAsync(cancellationToken);
        var detail = await PostForDetailAsync($"api/v1/tables/{_tableId}/join", cancellationToken);
        Console.WriteLine($"Joined {detail.Name}.");

        _hub = new HubConnectionBuilder()
            .WithUrl(
                new Uri(_httpClient.BaseAddress!, GameHubContract.HubPath),
                options => options.AccessTokenProvider = async () => await _tokenProvider.GetAccessTokenAsync(CancellationToken.None))
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .WithAutomaticReconnect()
            .Build();
        _hub.On<TableEventEnvelope>(GameHubContract.TableEvent, envelope => _ = RunSafelyAsync(() => OnTableEventAsync(envelope, cancellationToken)));
        _hub.Reconnected += _ => RunSafelyAsync(() => OnReconnectedAsync(cancellationToken));
        await _hub.StartAsync(cancellationToken);
        await _hub.InvokeAsync(GameHubContract.SubscribeToTable, _tableId, cancellationToken);

        _mySeatNumber = detail.MySeatNumber ?? await TakeFreeSeatAsync(detail, cancellationToken);
        await EnsureSuccessAsync(await _httpClient.PostAsJsonAsync($"api/v1/tables/{_tableId}/buy-in", new BuyInRequest(_options.BuyIn), JsonOptions, cancellationToken));
        await EnsureSuccessAsync(await _httpClient.PostAsync($"api/v1/tables/{_tableId}/sit-in", null, cancellationToken));
        Console.WriteLine($"Sitting in seat {_mySeatNumber} with {_options.BuyIn} credits. Press Ctrl+C to stand up and leave.");

        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            await _httpClient.PostAsync($"api/v1/tables/{_tableId}/leave", null, CancellationToken.None);
            Console.WriteLine("Left the table.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_hub is not null)
        {
            await _hub.DisposeAsync();
        }

        _httpClient.Dispose();
        _tokenClient.Dispose();
    }

    /// <summary>Event handlers run fire-and-forget, so their errors are written out instead of being lost.</summary>
    private static async Task RunSafelyAsync(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Console.Error.WriteLine($"  Error: {exception.Message}");
        }
    }

    /// <summary>
    /// Group membership belongs to the old connection, so subscribe again. Turns may have timed out while disconnected:
    /// sit back in, then act if it is our turn now, since that event was missed.
    /// </summary>
    private async Task OnReconnectedAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Reconnected; subscribing to the table again.");
        await _hub!.InvokeAsync(GameHubContract.SubscribeToTable, _tableId, cancellationToken);
        var sitIn = await _httpClient.PostAsync($"api/v1/tables/{_tableId}/sit-in", null, cancellationToken);
        if (!sitIn.IsSuccessStatusCode)
        {
            Console.WriteLine($"  Sit in: {(int)sitIn.StatusCode} {await sitIn.Content.ReadAsStringAsync(cancellationToken)}");
        }

        await ActIfMyTurnAsync(cancellationToken);
    }

    private async Task<Guid> GetTableWithFreeSeatAsync(CancellationToken cancellationToken)
    {
        var tables = await _httpClient.GetFromJsonAsync<List<TableSummaryDto>>("api/v1/tables", JsonOptions, cancellationToken) ?? [];
        var table = tables.FirstOrDefault(candidate => candidate.SeatsTaken < candidate.MaximumSeats)
            ?? throw new InvalidOperationException("No open table has a free seat.");
        return table.TableId;
    }

    private async Task<int> TakeFreeSeatAsync(TableDetailDto detail, CancellationToken cancellationToken)
    {
        foreach (var seat in detail.Seats.Where(candidate => candidate.IsFree))
        {
            var response = await _httpClient.PostAsJsonAsync($"api/v1/tables/{_tableId}/seats", new TakeSeatRequest(seat.SeatNumber), JsonOptions, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return seat.SeatNumber;
            }
        }

        throw new InvalidOperationException("Every seat was taken.");
    }

    private async Task OnTableEventAsync(TableEventEnvelope envelope, CancellationToken cancellationToken)
    {
        Console.WriteLine($"  {envelope.EventType}");
        var isMyTurn = envelope.EventType == "PlayerToActEvent"
            && envelope.Payload.GetProperty("seatNumber").GetInt32() == _mySeatNumber;
        if (!isMyTurn)
        {
            return;
        }

        await ActIfMyTurnAsync(cancellationToken);
    }

    private async Task ActIfMyTurnAsync(CancellationToken cancellationToken)
    {
        await _actionLock.WaitAsync(cancellationToken);
        try
        {
            var detail = await _httpClient.GetFromJsonAsync<JsonElement>($"api/v1/tables/{_tableId}", JsonOptions, cancellationToken);
            if (!detail.TryGetProperty("hand", out var hand) || hand.ValueKind == JsonValueKind.Null)
            {
                return;
            }

            if (!hand.TryGetProperty("myActionOptions", out var options) || options.ValueKind == JsonValueKind.Null)
            {
                return;
            }

            var me = hand.GetProperty("players").EnumerateArray().Single(player => player.GetProperty("seatNumber").GetInt32() == _mySeatNumber);
            var holeCards = me.GetProperty("cards").EnumerateArray().Select(card => card.GetString()!).ToList();
            var board = hand.GetProperty("communityCards").EnumerateArray().Select(card => card.GetString()!).ToList();
            var allowed = options.GetProperty("actions").EnumerateArray()
                .Select(action => Enum.Parse<PlayerActionType>(action.GetProperty("type").GetString()!))
                .ToList();

            var choice = SimpleStrategy.ChooseAction(holeCards, board, allowed);
            Console.WriteLine($"My cards {string.Join(' ', holeCards)}, board {string.Join(' ', board)} → {choice}");
            await EnsureSuccessAsync(await _httpClient.PostAsJsonAsync($"api/v1/tables/{_tableId}/actions", new PlayerActionRequest(choice), JsonOptions, cancellationToken));
        }
        finally
        {
            _actionLock.Release();
        }
    }

    private async Task<TableDetailDto> PostForDetailAsync(string url, CancellationToken cancellationToken)
    {
        var response = await _httpClient.PostAsync(url, null, cancellationToken);
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<TableDetailDto>(JsonOptions, cancellationToken))!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        }
    }
}
