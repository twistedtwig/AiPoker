using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiPoker.Contracts;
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
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _actionLock = new(1, 1);
    private HubConnection? _hub;
    private Guid _tableId;
    private int _mySeatNumber;

    public PokerBot(BotOptions options)
    {
        _options = options;
        _httpClient = new HttpClient { BaseAddress = new Uri(options.ApiBaseUrl) };
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken);
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var actor = await _httpClient.GetFromJsonAsync<CurrentActorDto>("api/v1/accounts/me/actor", JsonOptions, cancellationToken);
        Console.WriteLine($"Signed in as {actor!.PersonaName} ({actor.ActorType}).");

        _tableId = _options.TableId ?? await FindTableWithFreeSeatAsync(cancellationToken);
        var detail = await PostForDetailAsync($"api/v1/tables/{_tableId}/join", cancellationToken);
        Console.WriteLine($"Joined {detail.Name}.");

        _hub = new HubConnectionBuilder()
            .WithUrl(new Uri(_httpClient.BaseAddress!, GameHubContract.HubPath), options => options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken))
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .WithAutomaticReconnect()
            .Build();
        _hub.On<TableEventEnvelope>(GameHubContract.TableEvent, envelope => _ = OnTableEventAsync(envelope, cancellationToken));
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
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        var response = await _httpClient.PostAsync("connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["scope"] = "aipoker_api",
        }), cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Could not get a token: {body}");
        }

        return JsonDocument.Parse(body).RootElement.GetProperty("access_token").GetString()!;
    }

    private async Task<Guid> FindTableWithFreeSeatAsync(CancellationToken cancellationToken)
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

        await _actionLock.WaitAsync(cancellationToken);
        try
        {
            var detail = await _httpClient.GetFromJsonAsync<JsonElement>($"api/v1/tables/{_tableId}", JsonOptions, cancellationToken);
            var hand = detail.GetProperty("hand");
            var options = hand.GetProperty("myActionOptions");
            if (options.ValueKind == JsonValueKind.Null)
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
