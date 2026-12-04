namespace AiPoker.Web.Tables;

/// <param name="LeftPercent">Horizontal centre of the seat as a percentage of the table width.</param>
/// <param name="TopPercent">Vertical centre of the seat as a percentage of the table height.</param>
public sealed record SeatPosition(int SeatNumber, double LeftPercent, double TopPercent);

public static class SeatLayout
{
    private const double HorizontalRadius = 46;
    private const double VerticalRadius = 42;

    /// <summary>
    /// Places seats evenly around an ellipse, clockwise, with the viewer's seat (or seat 1) at the bottom centre.
    /// </summary>
    public static IReadOnlyList<SeatPosition> FindPositions(int maximumSeats, int? mySeatNumber = null)
    {
        if (maximumSeats <= 0)
        {
            return [];
        }

        var bottomSeat = mySeatNumber is { } seat && seat >= 1 && seat <= maximumSeats ? seat : 1;
        var positions = new List<SeatPosition>(maximumSeats);
        for (var seatNumber = 1; seatNumber <= maximumSeats; seatNumber++)
        {
            var offset = (seatNumber - bottomSeat + maximumSeats) % maximumSeats;
            var angle = Math.PI / 2 + 2 * Math.PI * offset / maximumSeats;
            var left = 50 + HorizontalRadius * Math.Cos(angle);
            var top = 50 + VerticalRadius * Math.Sin(angle);
            positions.Add(new SeatPosition(seatNumber, Math.Round(left, 2), Math.Round(top, 2)));
        }

        return positions;
    }
}
