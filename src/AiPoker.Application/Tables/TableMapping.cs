using AiPoker.Contracts.Realtime;
using AiPoker.Contracts.Tables;
using AiPoker.Domain;

namespace AiPoker.Application.Tables;

internal static class TableMapping
{
    public static SeatDto ToSeatDto(Seat seat)
    {
        return new SeatDto(
            seat.Id,
            seat.SeatNumber,
            seat.IsFree,
            seat.PersonaId,
            seat.Persona?.Name,
            seat.Persona?.Type == PersonaType.Ai,
            seat.Stack,
            seat.Status.ToString(),
            seat.Persona?.Level);
    }

    public static TableRequirementsDto ToRequirementsDto(Table table)
    {
        return new TableRequirementsDto(table.MinimumLevel, table.MaximumLevel, table.MinimumAccountCredits, table.AllowedPersonaTypes.ToString());
    }

    public static SeatChangedPayload ToSeatChangedPayload(Seat seat)
    {
        return new SeatChangedPayload(seat.SeatNumber, seat.PersonaId, seat.Persona?.Name, seat.Persona?.Type == PersonaType.Ai, seat.Stack, seat.Status.ToString());
    }
}
