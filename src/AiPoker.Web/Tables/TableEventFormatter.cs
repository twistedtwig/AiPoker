using System.Globalization;
using System.Text.Json;
using AiPoker.Contracts.Realtime;

namespace AiPoker.Web.Tables;

/// <summary>Turns table events into friendly log lines. Returns null for events that need no line.</summary>
public static class TableEventFormatter
{
    public static string? Format(TableEventEnvelope envelope)
    {
        var payload = envelope.Payload;
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return envelope.EventType == TableEventTypes.HandCancelled ? "The hand was cancelled" : null;
        }

        return envelope.EventType switch
        {
            "HandStartedEvent" => $"Hand #{ReadLong(payload, "handNumber")} started. Dealer: seat {ReadLong(payload, "buttonSeatNumber")}, "
                + $"small blind: seat {ReadLong(payload, "smallBlindSeatNumber")}, big blind: seat {ReadLong(payload, "bigBlindSeatNumber")}",
            "BlindPostedEvent" => $"{Seat(payload)} posted {BlindName(ReadString(payload, "blindType"))} {ReadLong(payload, "amount")}{AllIn(payload)}",
            "HoleCardsDealtEvent" => $"Dealt {ReadLong(payload, "cardsPerPlayer")} cards to seats {string.Join(", ", ReadNumbers(payload, "seatNumbers"))}",
            "PrivateHoleCardsEvent" => $"Your cards: {Cards(payload, "cards")}",
            "PlayerToActEvent" => $"{Seat(payload)} to act",
            "PlayerActedEvent" => FormatPlayerActed(payload),
            "CommunityCardsDealtEvent" => $"{ReadString(payload, "street")}: {Cards(payload, "cards")}",
            "UncalledBetReturnedEvent" => $"Uncalled {ReadLong(payload, "amount")} returned to seat {ReadLong(payload, "seatNumber")}",
            "HandShownEvent" => $"{Seat(payload)} shows {Cards(payload, "cards")} ({ReadString(payload, "description")})",
            "HandMuckedEvent" => $"{Seat(payload)} mucks",
            "PotAwardedEvent" => FormatPotAwarded(payload),
            "HandCompletedEvent" => "Hand complete",
            TableEventTypes.SeatTaken => $"{ReadString(payload, "personaName")} sat down in seat {ReadLong(payload, "seatNumber")}",
            TableEventTypes.SeatVacated => $"{Seat(payload)} is now free",
            TableEventTypes.StackChanged => $"{Seat(payload)} now has {ReadLong(payload, "stack")} chips",
            TableEventTypes.SeatStatusChanged => $"{Seat(payload)} is {SeatStatusText.Describe(ReadString(payload, "status"))}",
            TableEventTypes.TurnTimerStarted => null,
            TableEventTypes.NextHandScheduled => FormatNextHand(payload, envelope.OccurredUtc),
            TableEventTypes.HandCancelled => "The hand was cancelled",
            _ => null,
        };
    }

    private static string FormatPlayerActed(JsonElement payload)
    {
        var action = ReadString(payload, "actionType") switch
        {
            "Fold" => "folded",
            "Check" => "checked",
            "Call" => $"called {ReadLong(payload, "amountAdded")}",
            "Bet" => $"bet {ReadLong(payload, "streetContribution")}",
            "Raise" => $"raised to {ReadLong(payload, "streetContribution")}",
            var other => $"acted ({other})",
        };
        var timeout = ReadBool(payload, "wasTimeout") ? " (timed out)" : string.Empty;
        return $"{Seat(payload)} {action}{AllIn(payload)}{timeout}";
    }

    private static string FormatPotAwarded(JsonElement payload)
    {
        var amount = ReadLong(payload, "amount");
        var potName = ReadLong(payload, "potIndex") > 0 ? $" from side pot {ReadLong(payload, "potIndex")}" : string.Empty;
        var description = ReadString(payload, "winningHandDescription");
        var withHand = string.IsNullOrWhiteSpace(description) ? string.Empty : $" with {description}";
        var winners = payload.TryGetProperty("winners", out var winnersElement) && winnersElement.ValueKind == JsonValueKind.Array
            ? winnersElement.EnumerateArray().Select(winner => ReadLong(winner, "seatNumber")).ToList()
            : [];

        return winners.Count switch
        {
            0 => $"Pot of {amount} awarded{potName}{withHand}",
            1 => $"Seat {winners[0]} wins {amount}{potName}{withHand}",
            _ => $"Seats {string.Join(", ", winners)} split {amount}{potName}{withHand}",
        };
    }

    private static string FormatNextHand(JsonElement payload, DateTimeOffset occurredUtc)
    {
        var startsText = ReadString(payload, "startsUtc");
        if (!DateTimeOffset.TryParse(startsText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var startsUtc))
        {
            return "Next hand starts soon";
        }

        var seconds = Countdown.GetSecondsRemaining(startsUtc, occurredUtc) ?? 0;
        return seconds <= 0 ? "Next hand starts now" : $"Next hand starts in {seconds} seconds";
    }

    private static string BlindName(string? blindType)
    {
        return blindType switch
        {
            "SmallBlind" => "small blind",
            "BigBlind" => "big blind",
            "EntryBlind" => "entry blind",
            _ => "blind",
        };
    }

    private static string Seat(JsonElement payload)
    {
        return $"Seat {ReadLong(payload, "seatNumber")}";
    }

    private static string AllIn(JsonElement payload)
    {
        return ReadBool(payload, "isAllIn") ? " (all-in)" : string.Empty;
    }

    private static string Cards(JsonElement payload, string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var cards) || cards.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        return string.Join(' ', cards.EnumerateArray().Select(card => card.GetString()));
    }

    private static IEnumerable<long> ReadNumbers(JsonElement payload, string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var numbers) || numbers.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return numbers.EnumerateArray().Where(number => number.ValueKind == JsonValueKind.Number).Select(number => number.GetInt64());
    }

    private static long ReadLong(JsonElement payload, string propertyName)
    {
        return payload.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt64() : 0;
    }

    private static bool ReadBool(JsonElement payload, string propertyName)
    {
        return payload.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.True;
    }

    private static string? ReadString(JsonElement payload, string propertyName)
    {
        return payload.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }
}
