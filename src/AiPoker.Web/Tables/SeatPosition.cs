namespace AiPoker.Web.Tables;

/// <param name="LeftPercent">Horizontal centre of the seat as a percentage of the table width.</param>
/// <param name="TopPercent">Vertical centre of the seat as a percentage of the table height.</param>
public sealed record SeatPosition(int SeatNumber, double LeftPercent, double TopPercent);
