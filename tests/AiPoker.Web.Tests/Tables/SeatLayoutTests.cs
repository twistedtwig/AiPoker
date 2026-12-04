using AiPoker.Web.Tables;

namespace AiPoker.Web.Tests.Tables;

public class SeatLayoutTests
{
    [TestCase(2)]
    [TestCase(6)]
    [TestCase(9)]
    public void FindPositions_GivenSeatCount_ReturnsOnePositionPerSeatInOrder(int maximumSeats)
    {
        var positions = SeatLayout.FindPositions(maximumSeats);

        positions.Select(position => position.SeatNumber).ShouldBe(Enumerable.Range(1, maximumSeats));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void FindPositions_GivenNoSeats_ReturnsEmpty(int maximumSeats)
    {
        SeatLayout.FindPositions(maximumSeats).ShouldBeEmpty();
    }

    [TestCase(null, 1)]
    [TestCase(4, 4)]
    [TestCase(9, 1)]
    public void FindPositions_GivenMySeat_PutsThatSeatAtBottomCentre(int? mySeatNumber, int expectedBottomSeat)
    {
        var positions = SeatLayout.FindPositions(6, mySeatNumber);

        var bottom = positions.MaxBy(position => position.TopPercent)!;
        bottom.SeatNumber.ShouldBe(expectedBottomSeat);
        bottom.LeftPercent.ShouldBe(50, 0.01);
    }

    [Test]
    public void FindPositions_GivenSixSeats_KeepsEverySeatInsideTheTableAndDistinct()
    {
        var positions = SeatLayout.FindPositions(6);

        positions.ShouldAllBe(position => position.LeftPercent >= 0 && position.LeftPercent <= 100 && position.TopPercent >= 0 && position.TopPercent <= 100);
        positions.Select(position => (position.LeftPercent, position.TopPercent)).Distinct().Count().ShouldBe(6);
    }

    [Test]
    public void FindPositions_GivenSixSeats_GoesClockwiseFromTheBottom()
    {
        var positions = SeatLayout.FindPositions(6, 1);

        positions.Single(position => position.SeatNumber == 2).LeftPercent.ShouldBeLessThan(50);
        positions.Single(position => position.SeatNumber == 4).TopPercent.ShouldBeLessThan(50);
    }
}
