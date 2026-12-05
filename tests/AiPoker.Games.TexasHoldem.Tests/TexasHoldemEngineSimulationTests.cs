using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem.Events;

namespace AiPoker.Games.TexasHoldem.Tests;

/// <summary>Plays many random legal hands and checks invariants that must hold whatever happens.</summary>
public class TexasHoldemEngineSimulationTests
{
    [TestCase(BettingStructureType.FixedLimit, 11)]
    [TestCase(BettingStructureType.FixedLimit, 29)]
    [TestCase(BettingStructureType.NoLimit, 11)]
    [TestCase(BettingStructureType.NoLimit, 29)]
    public void ApplyAction_GivenRandomLegalPlay_ConservesChipsAndAlwaysCompletes(BettingStructureType structure, int seed)
    {
        var random = new Random(seed);
        var settings = structure == BettingStructureType.FixedLimit ? TexasHoldemSettings.DefaultFixedLimit : TexasHoldemSettings.DefaultNoLimit;
        var engine = new TexasHoldemEngine(new CryptographicShuffler());

        for (var handNumber = 1; handNumber <= 300; handNumber++)
        {
            var seats = Enumerable.Range(1, random.Next(2, 7))
                .Select(seatNumber => new GameSeat(seatNumber * 2 - random.Next(0, 2), Guid.NewGuid(), random.Next(1, 120), random.Next(0, 5) == 0))
                .DistinctBy(seat => seat.SeatNumber)
                .ToList();
            if (seats.Count < 2)
            {
                continue;
            }

            var chipsBefore = seats.Sum(seat => seat.Stack);
            var result = engine.StartHand(settings, Guid.NewGuid(), handNumber, seats, random.Next(0, 3) == 0 ? null : random.Next(1, 13));
            result.Success.ShouldBeTrue(result.Error);
            var state = result.State!;
            var events = result.Events.ToList();

            var steps = 0;
            while (!state.IsComplete)
            {
                steps.ShouldBeLessThan(500, "the hand never finished");
                var options = engine.GetActionOptions(state).ShouldNotBeNull();
                var choice = options.Actions[random.Next(options.Actions.Count)];
                var amount = choice.MinimumAmount + (long)(random.NextDouble() * (choice.MaximumAmount - choice.MinimumAmount));
                var step = engine.ApplyAction(state, new PlayerAction(options.SeatNumber, choice.Type, choice.Type is PlayerActionType.Bet or PlayerActionType.Raise ? amount : 0));
                step.Success.ShouldBeTrue(step.Error);
                events.AddRange(step.Events);
                steps++;
            }

            state.Players.Sum(player => player.Stack).ShouldBe(chipsBefore + seats.Where(seat => seat.Stack == 0).Sum(seat => seat.Stack));
            state.Players.ShouldAllBe(player => player.Stack >= 0);
            events.OfType<PotAwardedEvent>().Sum(award => award.Winners.Sum(share => share.Amount))
                .ShouldBe(events.OfType<PotAwardedEvent>().Sum(award => award.Amount));
            events.OfType<HandCompletedEvent>().Count().ShouldBe(1);
            state.Players.SelectMany(player => player.HoleCards).Concat(state.CommunityCards).Concat(state.BurnedCards)
                .Distinct().Count().ShouldBe(state.DeckPosition);

            var statistics = Statistics.TexasHoldemStatisticsCalculator.Calculate(state);
            statistics.Values.Sum(counters => counters.NetChips).ShouldBe(0);
            statistics.Values.Sum(counters => counters.HandsWon).ShouldBeGreaterThanOrEqualTo(1);
            statistics.Values.ShouldAllBe(counters => counters.FoldedToRaisePreFlop <= counters.FacedRaisePreFlop
                && counters.ChasedRiver <= counters.CalledOnTurn
                && counters.SawRiver <= counters.SawTurn
                && counters.SawTurn <= counters.SawFlop);
        }
    }
}
