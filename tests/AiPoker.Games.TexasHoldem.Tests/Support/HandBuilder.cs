using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.State;

namespace AiPoker.Games.TexasHoldem.Tests.Support;

public sealed class HandBuilder
{
    private readonly List<GameSeat> _seats = [];
    private TexasHoldemSettings _settings = TexasHoldemSettings.DefaultFixedLimit;
    private IShuffler _shuffler = new CryptographicShuffler();
    private int? _previousButtonSeatNumber;

    public HandBuilder WithSeat(int seatNumber, long stack = 100, bool mustPostEntryBlind = false)
    {
        _seats.Add(new GameSeat(seatNumber, Guid.NewGuid(), stack, mustPostEntryBlind));
        return this;
    }

    public HandBuilder WithSettings(TexasHoldemSettings settings)
    {
        _settings = settings;
        return this;
    }

    public HandBuilder WithPreviousButton(int seatNumber)
    {
        _previousButtonSeatNumber = seatNumber;
        return this;
    }

    public HandBuilder WithShuffler(IShuffler shuffler)
    {
        _shuffler = shuffler;
        return this;
    }

    public HandBuilder WithCards(IReadOnlyList<int> dealingOrder, IReadOnlyDictionary<int, string> holeCardsBySeat, string board = "")
    {
        _shuffler = StackedShuffler.ForHand(dealingOrder, holeCardsBySeat, board);
        return this;
    }

    public (TexasHoldemEngine Engine, TexasHoldemHandState State, IReadOnlyList<GameEvent> Events) Start()
    {
        var engine = new TexasHoldemEngine(_shuffler);
        var result = engine.StartHand(_settings, Guid.NewGuid(), 1, _seats, _previousButtonSeatNumber);
        result.Success.ShouldBeTrue(result.Error);
        return (engine, result.State!, result.Events);
    }
}

public static class EngineTestExtensions
{
    public static TexasHoldemStepResult Act(this TexasHoldemEngine engine, TexasHoldemHandState state, int seatNumber, PlayerActionType type, long amount = 0)
    {
        var result = engine.ApplyAction(state, new PlayerAction(seatNumber, type, amount));
        result.Success.ShouldBeTrue(result.Error);
        return result;
    }

    public static long TotalChips(this TexasHoldemHandState state)
    {
        return state.Players.Sum(player => player.Stack) + state.Players.Sum(player => player.TotalContribution)
            - (state.IsComplete ? state.Players.Sum(player => player.TotalContribution) : 0);
    }
}
