namespace AiPoker.Web.Tables;

[Flags]
public enum SeatMarker
{
    None = 0,
    Dealer = 1,
    SmallBlind = 2,
    BigBlind = 4,
}
