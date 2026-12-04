using AiPoker.Web.Api;

namespace AiPoker.Web.Tables;

[Flags]
public enum SeatMarker
{
    None = 0,
    Dealer = 1,
    SmallBlind = 2,
    BigBlind = 4,
}

public static class SeatMarkers
{
    public static SeatMarker GetMarkers(HandView? hand, int seatNumber)
    {
        if (hand is null)
        {
            return SeatMarker.None;
        }

        var markers = SeatMarker.None;
        if (hand.ButtonSeatNumber == seatNumber)
        {
            markers |= SeatMarker.Dealer;
        }

        if (hand.SmallBlindSeatNumber == seatNumber)
        {
            markers |= SeatMarker.SmallBlind;
        }

        if (hand.BigBlindSeatNumber == seatNumber)
        {
            markers |= SeatMarker.BigBlind;
        }

        return markers;
    }
}
