using System.Text.Json;
using AiPoker.Contracts.Realtime;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;
using AiPoker.Web.Api;

namespace AiPoker.Web.Tests.Support;

public static class TestTables
{
    public static readonly Guid TableId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0001");

    public static readonly GameSettingsSummary FixedLimitInfo = new("FixedLimit", 1, 2, 2, 4, 40, 200, 30, 5);

    public static SeatDto FreeSeat(int seatNumber)
    {
        return new SeatDto(Guid.NewGuid(), seatNumber, true, null, null, false, 0, "Empty");
    }

    public static SeatDto TakenSeat(int seatNumber, string personaName, bool isAi = false, long stack = 100, string status = "Playing")
    {
        return new SeatDto(Guid.NewGuid(), seatNumber, false, Guid.NewGuid(), personaName, isAi, stack, status);
    }

    public static TableDetailDto Detail(IReadOnlyList<SeatDto> seats, int? mySeatNumber = null, object? hand = null, DateTimeOffset? actionDeadlineUtc = null)
    {
        return new TableDetailDto(
            TableId,
            "Texas holdem Limited",
            Guid.NewGuid(),
            "Texas hold'em fixed limit",
            2,
            6,
            true,
            true,
            FixedLimitInfo,
            seats,
            mySeatNumber,
            hand,
            actionDeadlineUtc,
            null);
    }

    /// <summary>Six seats: Alice (human, seat 1), RoboBot (AI, seat 4), the rest free.</summary>
    public static IReadOnlyList<SeatDto> SixSeatsWithTwoPlayers()
    {
        return
        [
            TakenSeat(1, "Alice"),
            FreeSeat(2),
            FreeSeat(3),
            TakenSeat(4, "RoboBot", isAi: true),
            FreeSeat(5),
            FreeSeat(6),
        ];
    }

    public static HandView Hand(int? seatToActNumber, ActionOptions? myActionOptions, IReadOnlyList<string>? aliceCards, IReadOnlyList<string>? robotCards = null, IReadOnlyList<string>? board = null)
    {
        return new HandView(
            Guid.NewGuid(),
            3,
            "PreFlop",
            1,
            1,
            4,
            board ?? [],
            3,
            2,
            seatToActNumber,
            myActionOptions,
            [
                new HandPlayerView(1, Guid.NewGuid(), 99, 1, 1, false, false, 2, aliceCards, 0),
                new HandPlayerView(4, Guid.NewGuid(), 98, 2, 2, false, false, 2, robotCards, 0),
            ],
            [new HandPotView(3, [1, 4])],
            false);
    }

    public static ActionOptions Options(int seatNumber, params AvailableAction[] actions)
    {
        return new ActionOptions(seatNumber, actions);
    }

    public static TableEventEnvelope Envelope(string eventType, object payload, DateTimeOffset? occurredUtc = null)
    {
        return new TableEventEnvelope(TableId, Guid.NewGuid(), eventType, JsonSerializer.SerializeToElement(payload, ApiJson.Options), occurredUtc ?? DateTimeOffset.UtcNow);
    }
}
