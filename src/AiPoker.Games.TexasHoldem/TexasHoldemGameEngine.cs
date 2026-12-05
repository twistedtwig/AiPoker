using System.Text.Json;
using System.Text.Json.Serialization;
using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.State;

namespace AiPoker.Games.TexasHoldem;

/// <summary>Adapts <see cref="TexasHoldemEngine"/> to the JSON-in, JSON-out <see cref="ICardGameEngine"/> contract.</summary>
public sealed class TexasHoldemGameEngine : ICardGameEngine
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly TexasHoldemEngine _engine;
    private readonly TexasHoldemSettings _defaultSettings;

    public TexasHoldemGameEngine(GameTypeDefinition definition, TexasHoldemSettings defaultSettings, IShuffler shuffler)
    {
        Definition = definition;
        _defaultSettings = defaultSettings;
        _engine = new TexasHoldemEngine(shuffler);
    }

    public GameTypeDefinition Definition { get; }

    public static TexasHoldemGameEngine CreateFixedLimit(IShuffler shuffler)
    {
        return new TexasHoldemGameEngine(TexasHoldemGameTypes.FixedLimit, TexasHoldemSettings.DefaultFixedLimit, shuffler);
    }

    public static TexasHoldemGameEngine CreateNoLimit(IShuffler shuffler)
    {
        return new TexasHoldemGameEngine(TexasHoldemGameTypes.NoLimit, TexasHoldemSettings.DefaultNoLimit, shuffler);
    }

    public string CreateDefaultSettingsJson()
    {
        return JsonSerializer.Serialize(_defaultSettings, JsonOptions);
    }

    public IReadOnlyList<string> ValidateSettings(string settingsJson)
    {
        TexasHoldemSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize<TexasHoldemSettings>(settingsJson, JsonOptions);
        }
        catch (JsonException exception)
        {
            return [$"Settings are not valid JSON: {exception.Message}"];
        }

        if (settings is null)
        {
            return ["Settings are required."];
        }

        var errors = settings.Validate().ToList();
        if (settings.BettingStructure != _defaultSettings.BettingStructure)
        {
            errors.Add($"{Definition.Name} tables must use the {_defaultSettings.BettingStructure} betting structure.");
        }

        return errors;
    }

    public GameSettingsSummary GetSettingsSummary(string settingsJson)
    {
        var settings = DeserializeSettings(settingsJson);
        var isFixedLimit = settings.BettingStructure == BettingStructureType.FixedLimit;
        return new GameSettingsSummary(
            settings.BettingStructure.ToString(),
            settings.SmallBlind,
            settings.BigBlind,
            isFixedLimit ? settings.SmallBet : settings.BigBlind,
            isFixedLimit ? settings.BigBet : null,
            settings.MinimumBuyIn,
            settings.MaximumBuyIn,
            settings.ActionTimeoutSeconds,
            settings.DelayBetweenHandsSeconds);
    }

    public GameStartResult StartHand(GameStartRequest request)
    {
        var settings = DeserializeSettings(request.SettingsJson);
        var result = _engine.StartHand(settings, request.HandId, request.HandNumber, request.Seats, request.PreviousButtonSeatNumber);
        if (!result.Success || result.State is null)
        {
            return GameStartResult.Failure(result.Error ?? "The hand could not be started.");
        }

        return new GameStartResult(true, null, SerializeState(result.State), result.Events);
    }

    public GameStepResult ApplyAction(string stateJson, PlayerAction action)
    {
        var state = DeserializeState(stateJson);
        var result = _engine.ApplyAction(state, action);
        return ToStepResult(result, state, stateJson);
    }

    public GameStepResult ApplyTimeout(string stateJson)
    {
        var state = DeserializeState(stateJson);
        var result = _engine.ApplyTimeout(state);
        return ToStepResult(result, state, stateJson);
    }

    public GameSnapshot GetSnapshot(string stateJson)
    {
        var state = DeserializeState(stateJson);
        return new GameSnapshot(
            state.IsComplete,
            state.ButtonSeatNumber,
            state.SeatToActNumber,
            _engine.GetActionOptions(state),
            state.Players
                .Select(player => new GameSeatSnapshot(
                    player.SeatNumber,
                    player.PersonaId,
                    player.StartingStack,
                    player.Stack,
                    player.HasFolded,
                    player.IsAllIn))
                .ToList());
    }

    public object GetView(string stateJson, int? viewerSeatNumber)
    {
        return _engine.GetView(DeserializeState(stateJson), viewerSeatNumber);
    }

    public GameHandSummary SummariseHand(string stateJson)
    {
        var state = DeserializeState(stateJson);
        if (!state.IsComplete)
        {
            throw new InvalidOperationException("Only a finished hand can be summarised.");
        }

        return new GameHandSummary(
            state.PotTotal,
            state.Players.Count,
            state.Players.Count(player => !player.HasFolded),
            state.Players
                .OrderBy(player => player.SeatNumber)
                .Select(player => new GameHandSeatSummary(
                    player.SeatNumber,
                    player.PersonaId,
                    player.StartingStack,
                    player.Stack,
                    player.Winnings,
                    !player.HasFolded))
                .ToList());
    }

    public static TexasHoldemHandState DeserializeState(string stateJson)
    {
        return JsonSerializer.Deserialize<TexasHoldemHandState>(stateJson, JsonOptions)
            ?? throw new InvalidOperationException("Hand state could not be read.");
    }

    public static string SerializeState(TexasHoldemHandState state)
    {
        return JsonSerializer.Serialize(state, JsonOptions);
    }

    private static TexasHoldemSettings DeserializeSettings(string settingsJson)
    {
        return JsonSerializer.Deserialize<TexasHoldemSettings>(settingsJson, JsonOptions)
            ?? throw new InvalidOperationException("Table settings could not be read.");
    }

    private static GameStepResult ToStepResult(TexasHoldemStepResult result, TexasHoldemHandState state, string originalStateJson)
    {
        if (!result.Success)
        {
            return GameStepResult.Failure(result.Error ?? "The action was rejected.", originalStateJson);
        }

        return new GameStepResult(true, null, SerializeState(state), result.Events, result.AppliedAction);
    }
}
